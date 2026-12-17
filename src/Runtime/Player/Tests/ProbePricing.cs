using System.IO;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    void TestPricing(mainScript main, publisherScript npc, string folder)
    {
        var g = main.gameObject.AddComponent<gameScript>();
        g.mS_ = main;
        g.myID = 750;
        g.developerID = g.ownerID = npc.myID;
        g.devS_ = npc;
        g.verkaufspreis = new int[4];
        g.maingenre = 3;
        g.reviewTotal = 95;
        g.gameSize = 4;
        g.hype = 90;
        g.gameTyp = 0;
        g.typ_standard = true;
        var catalog = main.genres_;
        var unlocked = catalog.genres_UNLOCK;
        var pop = catalog.genres_BELIEBTHEIT;
        var market = catalog.genres_MARKT;
        var publisher = npc.publisher;
        var flag = typeof(publisherScript).GetField("SETTING_SUBVENTION", Flags);
        var prior = flag.GetValue(npc);
        var mods = Plugin.Mods;
        try
        {
            catalog.genres_UNLOCK = new[] { false, false, false, true };
            catalog.genres_BELIEBTHEIT = new[] { 0f, 0f, 0f, 80f };
            catalog.genres_MARKT = new[] { 0, 0, 0, 1 };
            npc.publisher = true;
            flag.SetValue(npc, true);
            var trace = mods.RecordPolicy("examples.tariff", "pricing");
            npc.ReleaseTheGame(g, false, false);
            var price = g.verkaufspreis;
            Check(price[0] == 49 && price[1] == 49 && price[2] == 49 && price[3] == 49 &&
                g.GetPreisAbzug(0) == .25f, "price native release and sales factor");
            g.handy = true;
            g.SetVerkaufspreisNPC();
            Check(price[0] == 4 && price[1] == 29 && g.GetPreisAbzug(0) == .4f, "price mobile");
            g.handy = false;
            g.arcade = true;
            g.SetVerkaufspreisNPC();
            Check(price[0] == 1000 && price[1] == 29 && g.arcadeCase == 4, "price arcade");
            g.arcade = false;
            void Bypass(string label)
            {
                g.SetVerkaufspreisNPC();
                Check(price[0] == 29, "price bypass " + label);
            }
            g.gameTyp = 2;
            Bypass("free to play");
            g.gameTyp = 0;
            main.multiplayer = true;
            Bypass("multiplayer");
            main.multiplayer = false;
            npc.ownerID = main.myID;
            Bypass("subsidiary");
            npc.ownerID = -1;
            g.publisherID = main.myID;
            Bypass("player publisher");
            g.publisherID = npc.myID;
            g.freeware = true;
            Bypass("freeware");
            g.freeware = false;
            catalog.genres_UNLOCK[3] = false;
            Bypass("locked genre");
            catalog.genres_UNLOCK[3] = true;
            g.reviewTotal = 45;
            g.gameSize = 1;
            g.hype = 15;
            catalog.genres_BELIEBTHEIT[3] = 45;
            catalog.genres_MARKT[3] = 8;
            g.SetVerkaufspreisNPC();
            Check(price[0] == 15 && trace.Count == 2 && mods.Errors == 0, "price discount and records");
            trace.Export(Path.Combine(folder, "price-record.csv"));
        }
        finally
        {
            mods.StopRecording();
            main.multiplayer = false;
            npc.ownerID = -1;
            npc.publisher = publisher;
            flag.SetValue(npc, prior);
            catalog.genres_UNLOCK = unlocked;
            catalog.genres_BELIEBTHEIT = pop;
            catalog.genres_MARKT = market;
        }
    }
}
