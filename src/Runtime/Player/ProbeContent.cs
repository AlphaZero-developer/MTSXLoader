using Mgs.ModApi;
using UnityEngine;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    void TestContent(GameObject go, mainScript main)
    {
        var text = main.tS_ = go.AddComponent<textScript>();
        var catalog = main.genres_ = go.AddComponent<genres>();
        catalog.genres_LEVEL = new int[20];
        typeof(textScript).GetField("mS_", Flags).SetValue(text, main);
        typeof(textScript).GetField("genres_", Flags).SetValue(text, catalog);
        text.npcGames = new[] { "Used <1>", "Available <1>" };
        text.npcGameNameInUse = new[] { true, false };
        main.multiplayer = true;
        Plugin.ApplyContent(main);
        Check(text.npcGames.Length == 2, "pack multiplayer bypass");
        main.multiplayer = false;
        Plugin.ApplyContent(main);
        var game = go.AddComponent<gameScript>();
        game.mS_ = main;
        text.GetRandomNpcGame(1, game);
        Check(game.myName == "Орбита тишины" && text.npcGameNameInUse[0], "native NPC game from pack");
        Plugin.ApplyContent(main);
        Check(text.npcGames.Length == 3 && text.npcGameNameInUse[1]
            && !text.npcGameNameInUse[2], "pack deduplication and usage flags");
        text.GetRandomNpcGame(1, game);
        Check(game.myName == "Available", "native NPC fallback");
        var mods = Plugin.Mods;
        var rival = new Rival(8, -1, 1, 1, 20, 1, 3, 40, 100, true, true, false);
        Check(mods.Plan(rival) == 21, "pack pace");
        Check(mods.Convert("examples.orbit:lab", 81, 1, price => price == 4200)
            && mods.Convert("examples.orbit:station", 82, 0, price => price == 900)
            && System.Math.Abs(mods.Speed(new Work(2, 81, 82, 80), 1) - 1.2096f) < .001,
            "pack room and desk");
    }
}
