using System.IO;
using UnityEngine;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    void TestPlatforms(mainScript main, publisherScript npc, string folder)
    {
        var g = main.gameObject.AddComponent<gameScript>();
        g.mS_ = main;
        g.maingenre = 3;
        g.typ_standard = true;
        g.gamePlatform = new int[4];
        g.gamePlatformScript = new platformScript[4];
        g.developerID = g.ownerID = g.publisherID = npc.myID;
        g.devS_ = g.pS_ = npc;
        g.verkaufspreis = new int[4];
        g.reviewTotal = 95;
        g.gameSize = 4;
        g.hype = 90;
        g.gameTyp = 0;
        var catalog = main.genres_;
        var unlocked = catalog.genres_UNLOCK;
        var pop = catalog.genres_BELIEBTHEIT;
        var market = catalog.genres_MARKT;
        var old = npc.unlock_;
        var year = main.year;
        var mobile = npc.onlyMobile;
        var publisher = npc.publisher;
        var speed = npc.developmentSpeed;
        var stars = npc.stars;
        var method = typeof(publisherScript).GetMethod("SetPlatformTyp", Flags);
        var mods = Plugin.Mods;
        try
        {
            catalog.genres_UNLOCK = new[] { false, false, false, true };
            catalog.genres_BELIEBTHEIT = new[] { 0f, 0f, 0f, 80f };
            catalog.genres_MARKT = new[] { 0, 0, 0, 1 };
            npc.unlock_ = main.gameObject.AddComponent<unlockScript>();
            npc.unlock_.unlock = new bool[66];
            npc.onlyMobile = false;
            npc.publisher = true;
            npc.developmentSpeed = 2;
            npc.stars = 4;
            main.year = 2017;
            npc.unlock_.unlock[65] = true;
            var trace = mods.RecordPolicy("examples.vector", "platforms");
            int Run(int seed, bool forced = false)
            {
                Random.InitState(seed);
                g.exklusiv = g.arcade = g.handy = g.retro = g.herstellerExklusiv = false;
                return (int)method.Invoke(npc, new object[] { g, forced });
            }
            main.multiplayer = true;
            int seed = 0;
            while (seed < 100 && Run(seed) != 1) seed++;
            Check(seed < 100 && trace.Count == 0, "platform multiplayer retains native exclusive");
            main.multiplayer = false;
            Check(Run(seed, true) == 1 && g.exklusiv && trace.Count == 0, "platform forced exclusive");
            npc.ownerID = main.myID;
            Run(seed);
            Check(trace.Count == 0, "platform subsidiary bypass");
            npc.ownerID = -1;
            g.sonderIP = true;
            Run(seed);
            Check(trace.Count == 0, "platform special IP bypass");
            g.sonderIP = false;
            g.gamePlatform[0] = 17;
            Run(seed);
            Check(trace.Count == 0, "platform assigned console bypass");
            g.gamePlatform[0] = 0;
            npc.onlyMobile = true;
            Check(Run(seed) == 5 && trace.Count == 0, "platform mobile studio bypass");
            npc.onlyMobile = false;
            Check(Run(seed) == 5 && g.handy && !g.exklusiv && !g.retro && !g.arcade,
                "platform trained mobile replaces native exclusive");
            g.SetVerkaufspreisNPC();
            Check(g.verkaufspreis[0] == 4, "platform mobile selects Tariff mobile column");
            npc.unlock_.unlock[65] = false;
            npc.stars = 3;
            Check(Run(seed) == 0 && !g.handy && !g.exklusiv && !g.retro && !g.arcade,
                "platform mobile locked");
            g.SetVerkaufspreisNPC();
            Check(g.verkaufspreis[0] == 49, "platform standard selects Tariff standard column");
            npc.stars = 1;
            main.year = 1990;
            Check(Run(seed) == 4 && g.arcade && !g.handy && !g.exklusiv, "platform arcade");
            g.SetVerkaufspreisNPC();
            Check(g.verkaufspreis[0] == 1000, "platform arcade selects Tariff arcade column");
            npc.stars = 3;
            npc.developmentSpeed = 0;
            main.year = 2013;
            npc.unlock_.unlock[65] = true;
            Check(Run(seed) == 3 && g.retro && !g.arcade && !g.exklusiv, "platform retro");
            npc.stars = 5;
            npc.developmentSpeed = 1;
            main.year = 2012;
            Check(Run(seed) == 1 && g.exklusiv && !g.retro && !g.handy, "platform exclusive");
            Run(seed);
            Check(trace.Count == 5 && mods.Errors == 0, "platform recording deduplicated");
            trace.Export(Path.Combine(folder, "platforms-record.csv"));
        }
        finally
        {
            mods.StopRecording();
            main.multiplayer = false;
            npc.ownerID = -1;
            catalog.genres_UNLOCK = unlocked;
            catalog.genres_BELIEBTHEIT = pop;
            catalog.genres_MARKT = market;
            npc.unlock_ = old;
            npc.onlyMobile = mobile;
            npc.publisher = publisher;
            npc.developmentSpeed = speed;
            npc.stars = stars;
            main.year = year;
        }
    }
}
