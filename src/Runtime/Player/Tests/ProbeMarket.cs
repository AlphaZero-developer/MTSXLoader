using System.IO;
using Mgs.ModApi;
using UnityEngine;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    void TestMarket(mainScript main, publisherScript npc, string folder)
    {
        var g = main.genres_;
        var prior = npc.genres_;
        var text = main.tS_;
        var games = text.npcGames;
        var flags = text.npcGameNameInUse;
        var unlocked = g.genres_UNLOCK;
        var popularity = g.genres_BELIEBTHEIT;
        var saturation = g.genres_MARKT;
        var game = main.gameObject.AddComponent<gameScript>();
        game.mS_ = main;
        npc.genres_ = g;
        npc.fanGenre = 1;
        var select = typeof(publisherScript).GetMethod("SetGenre", Flags);
        void Roll() => select.Invoke(npc, new object[] { game });
        try
        {
            g.genres_UNLOCK = new[] { false, true, true, false };
            g.genres_BELIEBTHEIT = new[] { 0f, 45f, 78f, 99f };
            g.genres_MARKT = new[] { 0, 9, 1, 0 };
            var mods = Plugin.Mods;
            var trace = mods.RecordPolicy("examples.scout", "market");
            main.multiplayer = true;
            int seed = 0;
            for (; seed < 100; seed++)
            {
                Random.InitState(seed);
                Roll();
                if (game.maingenre == 1 && game.subgenre == 2) break;
            }
            Check(seed < 100 && trace.Count == 0, "market multiplayer keeps native genre");
            void Repeat() { Random.InitState(seed); Roll(); }
            main.multiplayer = false;
            npc.isPlayer = true;
            Repeat();
            Check(game.maingenre == 1 && trace.Count == 0, "player genre bypass");
            npc.isPlayer = false;
            npc.ownerID = main.myID;
            npc.tf_gameGenre = 2;
            Repeat();
            Check(game.maingenre == 1 && trace.Count == 0, "subsidiary genre bypass");
            npc.ownerID = -1;
            Repeat();
            Check(game.maingenre == 2 && game.subgenre == 1 && trace.Count == 2,
                "trained market replaces native genre and resolves subgenre collision");
            Check(!g.genres_UNLOCK[3] && g.genres_MARKT[2] == 1, "market data unchanged");
            text.npcGames = new[] { "Native <1>", "Skyline <2>" };
            text.npcGameNameInUse = new bool[2];
            text.GetRandomNpcGame(game.maingenre, game);
            Check(game.myName == "Skyline", "native game title follows selected genre");
            g.genres_MARKT[2] = 10;
            Repeat();
            Check(game.maingenre == 1 && game.subgenre == 2, "saturated market keeps original");
            g.genres_BELIEBTHEIT = null;
            Repeat();
            Check(game.maingenre == 1 && mods.Errors == 0, "missing market fallback");
            mods.StopRecording();
            trace.Export(Path.Combine(folder, "market-record.csv"));
            Check(trace.Count == 3, "market records only distinct available candidates");
        }
        finally
        {
            main.multiplayer = false;
            npc.isPlayer = false;
            npc.ownerID = -1;
            npc.tf_gameGenre = 0;
            npc.genres_ = prior;
            npc.fanGenre = 3;
            text.npcGames = games;
            text.npcGameNameInUse = flags;
            g.genres_UNLOCK = unlocked;
            g.genres_BELIEBTHEIT = popularity;
            g.genres_MARKT = saturation;
        }
    }
}
