using System;
using System.IO;
using System.Reflection;
using Mgs.ModApi;
using UnityEngine;

namespace Mgs.Host;

internal sealed partial class PlayerProbe : MonoBehaviour
{
    const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    void Write(string line) => File.AppendAllText(Path.Combine(Plugin.Root, "probe.txt"), line + "\n");
    void Check(bool success, string message)
    {
        if (!success) throw new Exception(message);
        Write("PASS " + message);
    }
    int quit;
    bool? generated;
    float deadline;
    void Update()
    {
        if (deadline > 0 && ((generated.HasValue && Plugin.Mods.Pending == 0) || Time.realtimeSinceStartup > deadline))
        {
            deadline = 0;
            try
            {
                VerifyStrategy();
                Check(generated == true, "loopback HTTP and AI catalog insertion");
                var game = testObject.AddComponent<gameScript>();
                game.mS_ = testObject.GetComponent<mainScript>();
                game.mS_.tS_.GetRandomNpcGame(2, game);
                Check(game.myName == "Silent Meridian", "native NPC game from AI");
                Write("COMPLETE");
            }
            catch (Exception ex) { Write("FAIL " + ex); }
            UnityEngine.Object.Destroy(testObject);
            quit = 3;
        }
        if (quit > 0 && --quit == 0) Application.Quit();
    }
    GameObject testObject;

    void Start()
    {
        try
        {
            Write("Unity " + Application.unityVersion + " x" + (8 * IntPtr.Size));
            if (File.Exists(Path.Combine(Plugin.Root, "menu.flag")))
            {
                StartCoroutine(LoadCountries());
                return;
            }
            bool safe = File.Exists(Path.Combine(Plugin.Root, "MgsMods", "safe-mode.flag"));
            bool custom = File.Exists(Path.Combine(Plugin.Root, "custom.flag"));
            int count = Plugin.Mods.Count;
            int expected = File.Exists(Path.Combine(Plugin.Root, "eras.flag")) ? 11 : 10;
            Check(safe ? count == 0 : custom ? count > 0 : count == expected, "mods=" + count);
            RenderModel();
            if (custom && !safe)
            {
                var mods = Plugin.Mods;
                mods.Start();
                float speed = mods.Speed(new Work(10, 1, 2, 95), .5f);
                int weeks = mods.Schedule(10, 20);
                Check(mods.Errors == 0 && speed > 0 && weeks > 0, $"speed={speed} weeks={weeks}");
                Write("COMPLETE");
            }
            else if (!safe)
            {
                if (File.Exists(Path.Combine(Plugin.Root, "countries.flag")))
                {
                    deadline = float.MaxValue;
                    StartCoroutine(LoadCountries());
                    return;
                }
                Exercise(Plugin.Mods);
                deadline = Time.realtimeSinceStartup + 10;
                var bridge = new TestGenerator();
                Plugin.Mods.Register(bridge);
                BeginStrategy(bridge);
                Check(bridge.Api.GenerateNpcGame(bridge, 2, "test", ok => generated = ok), "AI queued");
            }
            else Write("COMPLETE");
        }
        catch (Exception ex) { Write("FAIL " + ex); }
        finally { if (deadline == 0) quit = 3; }
    }
    void Exercise(Runtime mods)
    {
        var go = new GameObject("MGS test");
        go.SetActive(false);
        var main = go.AddComponent<mainScript>();
        var worker = go.AddComponent<characterScript>();
        var npc = go.AddComponent<publisherScript>();
        main.multiplayer = false;
        main.settings_sandbox = false;
        main.settings_arbeitsgeschwindigkeitAnpassen = false;
        main.personal_druck = 0;
        var bonuses = typeof(mainScript).GetField("amountAchivementsBonus", Flags);
        bonuses.SetValue(main, new int[100]);
        worker.mS_ = main;
        worker.s_motivation = 90;
        worker.roomID = 12;
        worker.objectUsingID = 23;
        worker.krank = 0;
        typeof(characterScript).GetField("perks", Flags).SetValue(worker, new bool[100]);
        var calc = typeof(characterScript).GetMethod("GetWorkSpeed", Flags);
        float Speed() => (float)calc.Invoke(worker, null);
        mods.Start();
        Check(Math.Abs(Speed() - .5f) < .001, "native work speed 0.5");
        mods.Convert("examples.studio:lab", 12, 1, _ => true);
        mods.Convert("examples.studio:desk", 23, 0, _ => true);
        Check(Math.Abs(Speed() - .6325f) < .001, "modded work speed 0.6325");
        main.multiplayer = true;
        Check(Math.Abs(Speed() - .5f) < .001, "multiplayer bypass");
        main.multiplayer = false;
        npc.mS_ = main;
        npc.ownerID = -1;
        main.year = 1976;
        npc.developmentSpeed = 0;
        var state = UnityEngine.Random.state;
        int expected = UnityEngine.Random.Range(10, 20);
        UnityEngine.Random.state = state;
        npc.SetNewGameInWeeks(0);
        int ai = expected / 26f < .4f ? 1 : 0;
        Check(npc.newGameInWeeks == expected + ai - 1, $"NPC {expected} -> {npc.newGameInWeeks}");
        Check(mods.Schedule(5, 52) == 50, "local AI + studio 52 -> 50");
        npc.SetNewGameInWeeks(12);
        Check(npc.newGameInWeeks == 12, "forced schedule");
        main.myID = 1;
        worker.myID = 2;
        worker.s_programmieren = 67;
        npc.myID = 3;
        npc.fanGenre = 7;
        npc.developer = npc.isUnlocked = true;
        main.arrayPublisherScripts = new publisherScript[] { null, npc };
        main.arrayCharactersScripts = new characterScript[] { worker, null };
        TestContent(go, main);
        var world = new Company(main);
        mods.Company = world;
        main.money = 10000;
        var budget = world.Snapshot().Value;
        Check(!world.TrySpend(budget, 10001, Expense.Furniture)
            && !world.TryEarn(budget, -1, Income.GameSales)
            && !world.TryEarn(budget, long.MaxValue, Income.GameSales)
            && !world.TrySpend(budget, 1, (Expense)99) && main.money == 10000, "invalid postings rejected");
        Check(world.TrySpend(budget, 300, Expense.Furniture) && main.finanzenMonat[1] == 300
            && main.finanzenJahr[1] == 300 && !world.TrySpend(budget, 300, Expense.Furniture),
            "native expense and stale budget");
        Check(world.TryEarn(world.Snapshot().Value, 1200, Income.GameSales)
            && main.finanzenMonat[50] == 1200 && main.finanzenJahr[50] == 1200
            && world.Snapshot().Value.MonthProfit == 900 && world.Snapshot().Value.YearProfit == 900
            && main.money == 10900, "native income and profit");
        var employee = world.Employees()[0];
        var rival = world.Rivals()[0];
        Check(employee.Programming == 67 && world.TryMotivate(employee, 15)
            && worker.s_motivation == 100 && !world.TryMotivate(employee, -1), "motivation clamp and stale guard");
        Check(!world.TryReschedule(rival, 4) && world.TryReschedule(rival, 24)
            && npc.newGameInWeeks == 24 && npc.newGameInWeeksORG == 24
            && !world.TryReschedule(rival, 25), "NPC schedule and stale guard");
        rival = world.Rivals()[0];
        employee = world.Employees()[0];
        main.multiplayer = true;
        main.Earn(400, 3);
        Check(world.Snapshot() == null && !world.TryEarn(budget, 10, Income.GameSales), "finance multiplayer bypass");
        Check(world.Employees().Length == 0 && !world.TryReschedule(rival, 30)
            && !world.TryMotivate(employee, -1), "world multiplayer bypass");
        main.multiplayer = false;
        Check(world.TryMotivate(employee, -10) && worker.s_motivation == 90
            && Math.Abs(Speed() - .6325f) < .001, "motivation restored before save");
        int original = mods.Plan(rival);
        var game = go.AddComponent<gameScript>();
        game.mS_ = main;
        game.developerID = 4;
        game.maingenre = 7;
        game.reviewTotal = 90;
        game.isOnMarket = true;
        Plugin.Release(game);
        Check(mods.Plan(rival) == original + 2, "Director reacts to rival hit");
        UnityEngine.Random.state = state;
        npc.SetNewGameInWeeks(0);
        Check(npc.newGameInWeeks == expected + ai + 1, "native schedule after hit");
        npc.SetNewGameInWeeks(24);
        var path = Path.Combine(Plugin.Root, "probe.sav");
        File.WriteAllText(path, "probe");
        mods.Save(path, 0);
        mods.Start();
        mods.Notify(new Notice(Signal.WeekChanged));
        Check(main.money == 11300 && mods.Plan(rival) == original, "market and fund reset");
        mods.Company = new Company(main);
        mods.Load(path, 0);
        mods.Tick();
        main.week++;
        mods.Tick();
        main.week++;
        mods.Tick();
        Check(main.money == 11240 && main.finanzenMonat[18] == 60 && main.finanzenJahr[18] == 60
            && world.Snapshot() == null && mods.Errors == 0, "fund restored and charged once");
        Check(!world.TryReschedule(rival, 25) && mods.Plan(rival) == original + 2,
            "old world rejected and market restored");
        Check(Math.Abs(Speed() - .6325f) < .001, "sidecar restored in Unity");
        TestEvents(main, worker, game, rival, path);
        TestCoach(main, worker, path);
        TestSaves(main);
        TestModel(main, path);
        TestDepartment(main, worker, path);
        TestTraining(main, npc, path);
        testObject = go;
    }
}
