using System.IO;
using UnityEngine;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    void TestProduction(mainScript main, publisherScript npc, string folder)
    {
        var g = main.gameObject.AddComponent<gameScript>();
        g.mS_ = main;
        g.maingenre = 3;
        g.typ_standard = true;
        g.gameTyp = 0;
        g.developerID = g.ownerID = npc.myID;
        g.gamePlatform = new[] { -1, -1, -1, -1 };
        g.gamePlatformScript = new platformScript[4];
        var old = npc.menuDevGame_;
        var prior = npc.gF_;
        var year = main.year;
        var difficulty = main.difficulty;
        var speed = npc.developmentSpeed;
        var stars = npc.stars;
        var cash = main.money;
        var size = typeof(publisherScript).GetMethod("SetGameSize", Flags);
        var charge = typeof(publisherScript).GetMethod("SetGameplayFeatures", Flags);
        var mods = Plugin.Mods;
        try
        {
            npc.menuDevGame_ = main.gameObject.AddComponent<Menu_DevGame>();
            var menu = npc.menuDevGame_;
            menu.costs_gameSize = new[] { 0, 10000, 50000, 200000, 800000, 2400000 };
            menu.maxFeatures_gameSize = new[] { 1, 2, 3, 4, 5, 6 };
            menu.costs_gameTyp = new[] { 0, 0, 0 };
            npc.gF_ = main.gameObject.AddComponent<gameplayFeatures>();
            npc.gF_.gameplayFeatures_LEVEL = new int[0];
            npc.stars = 5;
            npc.developmentSpeed = 2;
            main.year = 2024;
            var trace = mods.RecordPolicy("examples.slate", "production");
            void Run(int level, int marketing = 22500)
            {
                main.difficulty = level;
                g.gameSize = 0;
                g.hype = 3f;
                g.costs_marketing = marketing;
                g.costs_entwicklung = 0;
                size.Invoke(npc, new object[] { g });
            }
            main.multiplayer = true;
            Run(0);
            Check(g.hype == 3 && trace.Count == 0, "production multiplayer bypass");
            main.multiplayer = false;
            npc.ownerID = main.myID;
            Run(0);
            Check(g.costs_marketing == 22500 && trace.Count == 0, "production subsidiary bypass");
            npc.ownerID = -1;
            g.sonderIP = true;
            Run(0);
            Check(g.gameSize == 5 && trace.Count == 0, "production special IP bypass");
            g.sonderIP = false;
            Run(0, 99999);
            Check(g.costs_marketing == 99999 && trace.Count == 0, "production external campaign preserved");
            void Verify(int level, int expected, int marketing, int cost)
            {
                Run(level);
                charge.Invoke(npc, new object[] { g });
                Check(g.gameSize == expected && g.costs_marketing == marketing &&
                    g.hype == marketing / 7500f && g.costs_entwicklung == cost,
                    $"production native size={g.gameSize} ads={g.costs_marketing} cost={g.costs_entwicklung}");
            }
            Verify(0, 5, 90000, 2400000);
            Verify(1, 4, 45000, 1600000);
            Verify(3, 2, 15000, 200000);
            g.retro = true;
            Verify(0, 2, 15000, 50000);
            g.retro = false;
            g.handy = true;
            Verify(0, 4, 45000, 800000);
            g.handy = false;
            g.arcade = true;
            Verify(0, 4, 45000, 800000);
            g.arcade = false;
            main.year = 1978;
            Verify(0, 0, 0, 0);
            menu.costs_gameSize[0] = 3000001;
            Run(0);
            Check(g.hype == 3 && g.costs_marketing == 22500, "production no eligible plan fallback");
            Check(main.money == cash && mods.Errors == 0, "production player cash unchanged");
            trace.Export(Path.Combine(folder, "production-record.csv"));
            Check(trace.Count == 7, "production distinct budget masks");
            mods.StopRecording();
            TestRival(main, npc, g, menu.costs_gameSize, folder);
        }
        finally
        {
            mods.StopRecording();
            main.multiplayer = false;
            npc.ownerID = -1;
            npc.menuDevGame_ = old;
            npc.gF_ = prior;
            main.year = year;
            main.difficulty = difficulty;
            npc.stars = stars;
            npc.developmentSpeed = speed;
        }
    }
}
