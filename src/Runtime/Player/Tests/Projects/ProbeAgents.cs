using System.IO;
using Mgs.ModApi;
using UnityEngine;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    void TestAgents(mainScript main)
    {
        var previous = Plugin.Mods;
        int year = main.year, level = main.difficulty;
        var catalog = main.genres_;
        var unlocked = catalog.genres_UNLOCK;
        var pop = catalog.genres_BELIEBTHEIT;
        var market = catalog.genres_MARKT;
        var go = main.gameObject;
        using var mods = new Runtime(Write);
        try
        {
            Plugin.Mods = mods;
            mods.Company = new Company(main);
            var folder = Path.Combine(Plugin.Root, "agents");
            mods.LoadFolder(folder);
            mods.Start();
            var league = mods.Agents;
            Check(mods.Count == 1 && league != null && league.Count == 0, "agents active");
            main.year = 2024;
            main.difficulty = 0;
            catalog.genres_UNLOCK = new[] { false, true, true, true };
            catalog.genres_BELIEBTHEIT = new[] { 0f, 55f, 80f, 65f };
            catalog.genres_MARKT = new[] { 0, 3, 1, 2 };
            var npc = go.AddComponent<publisherScript>();
            npc.mS_ = main;
            npc.ownerID = -1;
            npc.developer = npc.publisher = npc.isUnlocked = true;
            npc.fanGenre = 1;
            npc.stars = 4;
            npc.developmentSpeed = 1;
            npc.genres_ = catalog;
            npc.themes_ = go.AddComponent<themes>();
            npc.themes_.themes_LEVEL = new int[4];
            npc.themes_.themes_FITGENRE = new bool[4,4];
            for (int i = 1; i < 4; i++) npc.themes_.themes_FITGENRE[i,i] = true;
            npc.gF_ = go.AddComponent<gameplayFeatures>();
            npc.gF_.gameplayFeatures_UNLOCK = new bool[24];
            npc.gF_.gameplayFeatures_UNLOCK[23] = true;
            npc.unlock_ = go.AddComponent<unlockScript>();
            npc.unlock_.unlock = new bool[66];
            npc.unlock_.unlock[65] = npc.unlock_.unlock[22] = true;
            npc.menuDevGame_ = go.AddComponent<Menu_DevGame>();
            npc.menuDevGame_.costs_gameSize = new[] {0,10000,50000,200000,800000,2400000};
            npc.menuDevGame_.maxFeatures_gameSize = new[] {1,2,3,4,5,6};
            gameScript Roll(int id)
            {
                npc.myID = id;
                var g = go.AddComponent<gameScript>();
                g.mS_ = main;
                g.myID = 5000 + id;
                g.ownerID = g.developerID = g.publisherID = id;
                g.devS_ = g.pS_ = npc;
                g.gamePlatform = new int[4];
                g.gamePlatformScript = new platformScript[4];
                g.verkaufspreis = new int[4];
                g.inAppPurchase = new bool[6];
                g.typ_standard = true;
                g.gameTyp = 0;
                g.reviewTotal = 90;
                g.hype = 3;
                g.costs_marketing = 22500;
                object Call(string method, params object[] args) =>
                    typeof(publisherScript).GetMethod(method, Flags).Invoke(npc, args);
                npc.SetNewGameInWeeks(0);
                Call("SetGenre", g);
                Call("SetTheme", g);
                var mode = (int)Call("SetPlatformTyp", g, false);
                Call("SetGameSize", g);
                Call("SetMMOorF2P", g, mode);
                g.SetVerkaufspreisNPC();
                TestAgentDetails(main, npc, g);
                Check(g.gameMainTheme == g.maingenre && g.gameSubTheme != g.gameMainTheme,
                    $"agent {id} genre={g.maingenre} theme={g.gameMainTheme} mode={mode} size={g.gameSize} " +
                    $"weeks={npc.newGameInWeeks} price={g.verkaufspreis[0]} type={g.gameTyp}");
                return g;
            }
            var a = Roll(3);
            int fast = npc.newGameInWeeks;
            var b = Roll(4);
            Check(a.maingenre == 1 && b.maingenre == 2 && a.arcade && b.exklusiv &&
                a.gameSize < b.gameSize && fast < npc.newGameInWeeks && b.gameTyp == 1 &&
                a.verkaufspreis[0] >= 500 && b.verkaufspreis[0] < 100, "agents distinct native plans");
            Check(league.Count == 2, "agents per company");
            npc.myID = 3;
            a.isOnMarket = true;
            Plugin.Release(a);
            Plugin.Release(a);
            a.weeksOnMarket = 12;
            a.umsatzTotal = a.costs_marketing + a.costs_entwicklung + a.costs_mitarbeiter + 500000;
            Plugin.AgentSales(a);
            Check(league.History(3).Length == 1 && league.History(3)[0].Profit == 500000 &&
                league.History(4).Length == 0, "agent native profit and isolated history");
            float predicted = league.Forecast(3, a.maingenre, a.gameMainTheme);
            Check(predicted > 0 && league.Forecast(4, a.maingenre, a.gameMainTheme) == 0,
                $"agent learned independently forecast={predicted:F4}");
            var save = Path.Combine(Plugin.Root, "agent-probe.sav");
            File.WriteAllText(save, "fixture");
            mods.Save(save, 0);
            mods.Start();
            Check(league.History(3).Length == 0, "agent new game clears memory");
            mods.Load(save, 0);
            Check(league.History(3).Length == 1 && league.History(3)[0].Profit == 500000,
                "agent memory restored after reload");
            Check(league.Forecast(3, a.maingenre, a.gameMainTheme) == predicted,
                "agent learned weights reproduced after reload");
            a.typ_contractGame = true;
            Check(Plugin.AgentBusiness(npc, 17, a) == 17, "agent contract bypass");
            a.typ_contractGame = false;
            main.multiplayer = true;
            Check(Plugin.AgentProject(npc, 5, false) == 5, "agent multiplayer bypass");
            main.multiplayer = false;
            npc.ownerID = main.myID;
            Check(Plugin.AgentProject(npc, 5, false) == 5, "agent subsidiary bypass");
            npc.ownerID = -1;
            Check(Plugin.AgentProject(npc, 5, true) == 5 && league.Attempts(3) == 0, "agent forced bypass");
            TestProjectDispatch(main, npc, league);
            Check(Plugin.AgentProject(npc, 5, false) == 6 && mods.Errors == 0, "agent retry original IP");
        }
        finally
        {
            Plugin.Mods = previous;
            main.multiplayer = false;
            main.year = year;
            main.difficulty = level;
            catalog.genres_UNLOCK = unlocked;
            catalog.genres_BELIEBTHEIT = pop;
            catalog.genres_MARKT = market;
        }
    }

    void TestProjectDispatch(mainScript main, publisherScript npc, AgentLeague league)
    {
        var db = main.gameObject.AddComponent<games>();
        db.arrayGamesScripts = new gameScript[0];
        db.arrayMyIpScripts = new System.Collections.Generic.List<gameScript>();
        db.prefabGame = new GameObject("Agent test project");
        db.prefabGame.SetActive(false);
        db.prefabGame.AddComponent<gameScript>();
        var text = main.gameObject.AddComponent<textScript>();
        text.fanLetter_GE = new string[0];
        typeof(games).GetField("tS_", Flags).SetValue(db, text);
        typeof(games).GetField("mS_", Flags).SetValue(db, main);
        typeof(games).GetField("gF_", Flags).SetValue(db, npc.gF_);
        npc.games_ = db;
        npc.newGameInWeeks = 1;
        try
        {
            var result = typeof(publisherScript).GetMethod("CreateNewGame2", Flags)
                .Invoke(npc, new object[] { false, true });
            Check(result == null && league.Attempts(3) == 1 && npc.newGameInWeeks == 1,
                "agent CreateNewGame2 rejected sequel without eligible IP");
        }
        finally { Object.Destroy(db.prefabGame); }
    }
}
