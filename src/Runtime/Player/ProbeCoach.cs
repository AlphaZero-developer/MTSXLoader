using Mgs.ModApi;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    void TestCoach(mainScript main, characterScript worker, string path)
    {
        var mods = Plugin.Mods;
        var payroll = (IPayroll)mods.Company;
        var second = worker.gameObject.AddComponent<characterScript>();
        second.mS_ = main;
        second.myID = 35;
        second.perks = new bool[100];
        second.beruf = 5;
        worker.beruf = 3;
        main.arrayCharactersScripts = new[] { worker, null, second, worker };
        main.money = 50000;
        worker.s_motivation = 20;
        Check(((ITeam)mods.Company).Motivate(5, 3) == 1 && worker.s_motivation == 25,
            "team duplicate reference counted once");
        worker.s_motivation = 20;
        second.s_motivation = 30;
        var team = payroll.Review(-1, 60);
        Check(team.Count == 2 && team.Mean == 25 && team.Lowest == 20
            && payroll.Review(3, 60).Count == 1, "payroll group and profession");
        second.krank = 1;
        Check(!team.TryAward(5, 100, 0, 200) && payroll.Review(-1, 60).Count == 1
            && main.money == 50000, "stale team rejected");
        second.krank = 0;
        main.multiplayer = true;
        Check(payroll.Review(-1, 60) == null && !team.TryAward(5, 100, 0, 200),
            "payroll multiplayer bypass");
        main.multiplayer = false;
        main.money--;
        Check(!team.TryAward(5, 100, 0, 200), "stale payroll budget rejected");
        main.money++;
        team = payroll.Review(-1, 60);
        Check(!team.TryAward(5, 100, 49801, 200) && !team.TryAward(5, 100, 0, 199)
            && main.money == 50000 && worker.s_motivation == 20, "payroll reserve and cap");
        Check(team.TryAward(5, 100, 49800, 200) && !team.TryAward(5, 100, 0, 200)
            && main.money == 49800 && main.finanzenMonat[4] == 200 && main.finanzenJahr[4] == 200
            && worker.s_motivation == 25 && second.s_motivation == 35, "native payroll charged once");

        main.arrayCharactersScripts = new[] { worker, second };
        worker.s_motivation = second.s_motivation = 15;
        mods.Start();
        mods.Tick();
        void Week() { main.week++; mods.Tick(); }
        Week();
        Check(worker.s_motivation == 32 && second.s_motivation == 32
            && main.finanzenMonat[4] == 700 && main.money == 48800,
            "neural team bonus plus Season rules");
        mods.Save(path, 0);
        mods.Start();
        mods.Load(path, 0);
        mods.Tick();
        Week();
        Week();
        Week();
        Check(main.finanzenMonat[4] == 700 && main.money == 48800, "coach cooldown restored");
        main.money = 30200;
        Week();
        Check(main.finanzenMonat[4] == 900 && main.money == 30000
            && mods.Errors == 0, "coach affordable tier");
        for (int i = 0; i < 4; i++) Week();
        Check(main.finanzenMonat[4] == 900 && main.money == 30000, "coach reserve retained");
    }
}
