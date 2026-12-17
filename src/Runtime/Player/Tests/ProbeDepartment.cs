using System;
using System.IO;
using Mgs.ModApi;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    void TestDepartment(mainScript main, characterScript worker, string path)
    {
        var previous = Plugin.Mods;
        var folder = Directory.CreateDirectory(Path.Combine(Plugin.Root, "team-test")).FullName;
        const string pack = "Atelier.mgs.xml";
        File.Copy(Path.Combine(Plugin.Root, "MgsMods", pack), Path.Combine(folder, pack));
        using var mods = new Runtime(Write);
        var originalStaff = main.arrayCharactersScripts;
        var originalRooms = main.arrayRoomScripts;
        try
        {
            Plugin.Mods = mods;
            var company = new Company(main);
            mods.Company = company;
            mods.LoadFolder(folder);
            mods.Start();
            mods.Tick();
            var other = originalStaff[1];
            main.arrayCharactersScripts = new[] { worker, null, other, worker };
            other.roomID = 13;
            worker.roomID = 12;
            var room = main.gameObject.AddComponent<roomScript>();
            room.mS_ = main;
            room.typ = 1;
            room.myID = 12;
            room.myName = "Лаборатория";
            main.arrayRoomScripts = new[] { room, null, room };
            const string id = "examples.atelier:lab";
            Check(mods.Convert(id, 12, 1, price => price == 3500), "department specialization");
            var list = company.Rooms();
            Check(list.Length == 1 && list[0].Employees == 1 && list[0].Variant == id
                && list[0].Name == room.myName, "room snapshot and staff deduplication");
            var target = Department.Specialization(id);
            var one = Department.Single(12);
            worker.s_motivation = other.s_motivation = 20;
            main.money = 50000;
            var stale = company.Review(target, -1, 50);
            Check(stale.Count == 1 && company.HasWorkers(one, 3) && !company.HasWorkers(one, 5),
                "department job filter");
            worker.roomID = 13;
            Check(!stale.TryAward(10, 150, 0, 1000) && !company.HasWorkers(target),
                "transfer invalidates payroll review");
            worker.roomID = 12;
            main.multiplayer = true;
            Check(company.Rooms().Length == 0 && company.Motivate(one, 10) == 0
                && company.Review(target, -1, 50) == null, "department multiplayer bypass");
            main.multiplayer = false;
            worker.krank = 1;
            Check(!company.HasWorkers(one) && company.Motivate(one, 10) == 0, "department sickness filter");
            worker.krank = 0;
            long paid = main.finanzenMonat[4];
            main.week++;
            mods.Tick();
            Check(worker.s_motivation == 35 && other.s_motivation == 20 && main.money == 49850
                && main.finanzenMonat[4] == paid + 150, "department neural bonus and motivation");
            var trial = DepartmentTrial.Run(Path.Combine(folder, pack), "lab", 1, 50000, 1, 20)[1];
            Check(trial.Motivation == worker.s_motivation && trial.ControlMotivation == other.s_motivation
                && trial.Balance == main.money && trial.Payroll == main.finanzenMonat[4] - paid,
                "simulation agrees with native department pay");
            worker.s_motivation = other.s_motivation = 90;
            var calc = typeof(characterScript).GetMethod("GetWorkSpeed", Flags);
            float Speed() => (float)calc.Invoke(worker, null);
            worker.roomID = 13;
            var speed = Speed();
            worker.roomID = 12;
            Check(speed > 0 && Math.Abs(Speed() - speed * trial.Speed) < .001, "native department productivity");
            mods.Save(path, 0);
            mods.Start();
            Check(Math.Abs(Speed() - speed) < .001, "department reset");
            mods.Load(path, 0);
            mods.Tick();
            Check(Math.Abs(Speed() - speed * 1.32f) < .001, "department restore");
            main.week += 1;
            mods.Tick();
            main.week += 1;
            mods.Tick();
            Check(Math.Abs(Speed() - speed * 1.1f) < .001 && main.money == 49850
                && mods.Errors == 0, "department expiry without duplicate pay");
        }
        finally
        {
            main.multiplayer = false;
            main.arrayRoomScripts = originalRooms;
            main.arrayCharactersScripts = originalStaff;
            Plugin.Mods = previous;
        }
    }
}
