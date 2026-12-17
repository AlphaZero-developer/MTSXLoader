using System;
using Mgs.ModApi;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    void TestEvents(mainScript main, characterScript worker, gameScript game, Rival rival, string path)
    {
        var mods = Plugin.Mods;
        main.money = 25000;
        worker.s_motivation = 45;
        var team = (ITeam)mods.Company;
        Check(team.Motivate(5, worker.beruf + 1) == 0 && team.Motivate(5, -1, 45) == 0,
            "team filters");
        int plan = mods.Plan(rival);
        game.developerID = 4;
        game.reviewTotal = 96;
        Plugin.Release(game);
        Check(mods.Plan(rival) == plan - 2, "rival event adjusts plan");
        game.developerID = main.myID;
        var work = new Work(1, -1, -1, 80);
        Plugin.Release(game);
        Plugin.Release(game);
        Check(Math.Abs(mods.Speed(work, 1) - 1.2f) < .001, "player hit without stacking");
        main.week++;
        mods.Tick();
        Check(worker.s_motivation == 50 && main.money == 24500 && main.finanzenMonat[18] == 560,
            "weekly team and budget effects");
        mods.Save(path, 0);
        mods.Start();
        Check(mods.Speed(work, 1) == 1, "new campaign clears events");
        mods.Load(path, 0);
        mods.Tick();
        Check(Math.Abs(mods.Speed(work, 1) - 1.2f) < .001, "event duration restored");
        main.week++;
        mods.Tick();
        Plugin.Release(game);
        Check(mods.Speed(work, 1) == 1 && worker.s_motivation == 50 && main.money == 24500,
            "cooldown and one-time charge after load");
        main.week++;
        mods.Tick();
        Check(worker.s_motivation == 55 && main.money == 24500 && mods.Errors == 0,
            "weekly cooldown elapsed");
        main.year = 1990;
        mods.Tick();
        long before = main.money;
        long sales = main.finanzenMonat[50];
        Plugin.Release(game);
        Plugin.Release(game);
        Check(main.money == before + 1000 && main.finanzenMonat[50] == sales + 1000
            && mods.Errors == 0, "sales award and release limit");
    }
}
