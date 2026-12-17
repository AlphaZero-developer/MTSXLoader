using System;
using System.IO;
using Mgs.ModApi;
using Mgs.ModApi.AI;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    void TestTraining(mainScript main, publisherScript npc, string path)
    {
        string folder = Path.Combine(Plugin.Root, "training");
        foreach (var sample in new[] { "Pilot", "Coach", "Scout", "Tariff", "Vector", "Slate" })
        {
            var report = PolicyTrainer.Evaluate(Path.Combine(folder, sample + ".mgs.xml"),
                sample switch { "Pilot" => "3", "Scout" => "market", "Tariff" => "pricing", "Vector" => "platforms", "Slate" => "production", _ => "coach" }, Path.Combine(folder, sample + ".csv"));
            Check(report.Errors.Count == 0 && report.TestCount == 6, "trained " + sample + " " + report);
        }

        var previous = Plugin.Mods;
        var random = UnityEngine.Random.state;
        using var mods = new Runtime(Write);
        try
        {
            Plugin.Mods = mods;
            main.year = 2000;
            npc.fanGenre = 3;
            npc.onlyMobile = true;
            npc.developmentSpeed = 2;
            npc.stars = 4;
            npc.SetNewGameInWeeks(0);
            int before = npc.newGameInWeeks;
            mods.Company = new Company(main);
            mods.LoadFolder(folder);
            mods.Start();
            mods.Tick();
            var trace = mods.RecordPolicy("examples.pilot", "3");
            UnityEngine.Random.state = random;
            npc.SetNewGameInWeeks(0);
            var csv = Path.Combine(folder, "recorded.csv");
            trace.Export(csv);
            Check(trace.Count == 1 && File.ReadAllLines(csv)[1].EndsWith(",-3"),
                "native strategy training record");
            trace = mods.RecordPolicy("examples.coach", "coach");
            Check(before > 3 && npc.newGameInWeeks == before - 3 &&
                npc.newGameInWeeksORG == before - 3, "trained strategy in native schedule");
            var first = main.arrayCharactersScripts[0];
            var second = main.arrayCharactersScripts[1];
            first.s_motivation = 10;
            second.s_motivation = 30;
            main.money = 50000;
            Array.Clear(main.finanzenMonat, 0, main.finanzenMonat.Length);
            main.finanzenMonat[4] = 1500;
            main.week++;
            mods.Tick();
            Check(main.money == 50000 && first.s_motivation == 10, "trained coach skips loss");
            main.finanzenMonat[50] = 3000;
            for (int i = 0; i < 4; i++) { main.week++; mods.Tick(); }
            Check(first.s_motivation == 22 && second.s_motivation == 42 &&
                main.money == 49500 && main.finanzenMonat[4] == 2000, "trained coach pays from profit");
            trace.Export(Path.Combine(folder, "bonuses.csv"));
            Check(trace.Count == 2, "native coach training records");
            mods.Save(path, 0);
            mods.Load(path, 0);
            mods.Tick();
            main.week++;
            mods.Tick();
            Check(mods.Count == 6 && mods.Errors == 0 && main.money == 49500,
                "trained coach cooldown after reload");
            TestMarket(main, npc, folder);
            TestPricing(main, npc, folder);
            TestPlatforms(main, npc, folder);
            TestProduction(main, npc, folder);
            TestAgents(main);
        }
        finally
        {
            Plugin.Mods = previous;
            UnityEngine.Random.state = random;
        }
    }
}
