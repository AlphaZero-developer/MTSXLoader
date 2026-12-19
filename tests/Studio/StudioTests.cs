using Mgs.ModApi;

internal static class StudioTests
{
    sealed class Office : ICompany, IStudio
    {
        public int Id => 7;
        public int Year => 2001;
        public int Month => 2;
        public int Week { get; set; }
        public long Money => 0;
        public bool TryPay(int amount, Kind category) => false;
        public int Reads;
        public GameSales[] Games = { new(1, "Тест", 7, 8, 2, 11000, 55555, 20, 90) };
        public StudioSnapshot Capture()
        {
            Reads++;
            return new(Id, (Year, Month, Week), default, default, [], [], [], Games);
        }
    }

    sealed class Sample(string id, Action<Context> setup, string key = "", string conflict = "") : Mod
    {
        public override string Id => id;
        public override IEnumerable<string> Exclusive => key == "" ? [] : [key];
        public override IEnumerable<string> Conflicts => conflict == "" ? [] : [conflict];
        public override void Load(Context c) => setup(c);
    }

    internal static void Run()
    {
        static void Assert(bool ok)
        {
            if (!ok) throw new Exception("Studio or isolation regression");
        }
        var log = new List<string>();
        var office = new Office();
        using var r = new Runtime(log.Add) { Company = office };
        r.Register(new WeeklyReport());
        int hits = 0;
        r.Register(new Sample("first", c =>
        {
            c.OnStudioWeek = _ => throw new Exception();
            c.OnSales = _ => throw new Exception();
            c.RoomAction("test", _ => throw new Exception());
        }, "pricing", "blocked"));
        foreach (var other in new[] { new Sample("second", _ => hits++, "PRICING"),
            new Sample("Blocked", _ => hits++), new Sample("third", _ => hits++, "", "FIRST") })
        {
            try { r.Register(other); throw new Exception("Conflict accepted"); }
            catch (InvalidOperationException ex) { Assert(ex.Message.Contains("owner=first")); }
        }
        Assert(hits == 0 && r.Count == 2);
        r.Register(new Sample("observer", c =>
        {
            c.OnSales = item => { hits++; r.ReportSales(item); };
            c.OnStudioWeek = s => hits++;
        }));
        r.Start();
        r.Tick();
        office.Week++;
        r.Tick();
        r.Tick();
        Assert(office.Reads == 1 && hits == 1);
        Assert(log.Any(s => s.Contains("year=2001 games=1 revenue=55555")));
        var command = r.Actions.Single().Value;
        command(1);
        command(2);
        Assert(!r.Actions.Any());
        r.ReportSales(office.Games[0]);
        r.ReportSales(office.Games[0]);
        Assert(hits == 3 && r.Errors == 3 && log.Count(s => s.Contains("sales>=10000")) == 1);
        var frozen = office.Capture();
        office.Games[0] = default;
        Assert(frozen.Games[0].Revenue == 55555);
        r.Start();
        r.Tick();
        Assert(hits == 3);
        Console.WriteLine("PASS weekly report, snapshots, claims, command and sales isolation");
    }
}
