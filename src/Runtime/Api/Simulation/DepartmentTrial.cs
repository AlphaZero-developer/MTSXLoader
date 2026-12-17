using System;
using System.Linq;
using Mgs.Content;

namespace Mgs.ModApi;

public readonly struct TrialWeek
{
    public readonly int Week, Motivation, ControlMotivation;
    public readonly long Balance, Payroll;
    public readonly float Speed, ControlSpeed;

    internal TrialWeek(int week, int motivation, int control, long balance, long payroll,
        float speed, float controlSpeed)
    {
        Week = week;
        Motivation = motivation;
        ControlMotivation = control;
        Balance = balance;
        Payroll = payroll;
        Speed = speed;
        ControlSpeed = controlSpeed;
    }
}

public static class DepartmentTrial
{
    public static TrialWeek[] Run(string path, string room, int weeks, long balance,
        int employees, int motivation, int job = 0, int year = 2000)
    {
        if (weeks < 1 || weeks > 520 || employees < 1 || employees > 10000 ||
            motivation < 0 || motivation > 100 || job < 0 || job > 65535 ||
            year < 1 || year > 9988 || balance < 0 || balance > long.MaxValue / 2)
            throw new ArgumentException("Invalid simulation parameters");
        var pack = ContentPack.Read(path);
        using var runtime = new Runtime(_ => {});
        var office = new Office(year, balance, employees, motivation, job);
        runtime.Company = office;
        runtime.Register(new PackMod(pack));
        runtime.Start();
        string key = pack.Id + ":" + room;
        var variant = runtime.Variants.SingleOrDefault(x => x.Kind == Kind.Room && x.Id == key)
            ?? throw new ArgumentException("Missing room " + room);
        if (!runtime.Convert(key, 1, variant.BaseType, _ => true))
            throw new InvalidOperationException("Cannot assign room");
        office.Variant = key;
        office.Type = variant.BaseType;
        runtime.Tick();
        var result = new TrialWeek[weeks + 1];
        for (int i = 0; i <= weeks; i++)
        {
            if (i > 0) { office.Advance(); runtime.Tick(); }
            float Speed(int id) => runtime.Speed(new Work(id, id, -1, office.Morale[id]), 1);
            result[i] = new TrialWeek(i, office.Morale[1], office.Morale[2],
                office.Money, office.Payroll, Speed(1), Speed(2));
            if (runtime.Errors > 0) throw new InvalidOperationException("Simulation callback failed");
        }
        return result;
    }

    sealed class Office : ICompany, IPayroll, IFinance, IDepartments, ITeam
    {
        readonly int job, count;
        internal readonly int[] Morale;
        internal int Type;
        internal long Payroll;
        internal string Variant = "";
        long profit;
        public int Id => 1;
        public long Money { get; private set; }
        public int Year { get; private set; }
        public int Month { get; private set; } = 1;
        public int Week { get; private set; }

        internal Office(int year, long money, int count, int motivation, int job)
        {
            Year = year;
            Money = money;
            this.count = count;
            this.job = job;
            Morale = new[] { 0, motivation, motivation };
        }

        internal void Advance()
        {
            Payroll = 0;
            if (++Week <= 4) return;
            Week = 1;
            profit = 0;
            if (++Month > 12) { Month = 1; Year++; }
        }

        public Budget? Snapshot() => new Budget(Money, profit, 0, 0, 0, Year, Month, Week);
        public bool TryPay(int amount, Kind category) => false;
        public bool TrySpend(Budget expected, long amount, Expense category)
        {
            if (amount <= 0 || amount > Money || expected.Balance != Money) return false;
            Money -= amount;
            profit -= amount;
            if (category == Expense.Payroll) Payroll += amount;
            return true;
        }

        public bool TryEarn(Budget expected, long amount, Income category)
        {
            if (amount <= 0 || expected.Balance != Money) return false;
            Money = checked(Money + amount);
            profit = checked(profit + amount);
            return true;
        }

        public RoomInfo[] Rooms() => new[] {
            new RoomInfo(1, Type, -1, count, "Trial", Variant),
            new RoomInfo(2, Type, -1, count, "Control", null) };

        bool Eligible(int id, Department? filter, int role, int below) =>
            (role < 0 || job == role) && Morale[id] < below &&
            (!filter.HasValue || filter.Value.Matches(id, id == 1 ? Variant : null));

        public bool HasWorkers(Department target, int job, int below) =>
            Eligible(1, target, job, below) || Eligible(2, target, job, below);

        public int Motivate(int delta, int job, int below) => Change(null, delta, job, below);
        public int Motivate(Department target, int delta, int job, int below) =>
            Change(target, delta, job, below);

        int Change(Department? target, int delta, int job, int below)
        {
            int changed = 0;
            for (int i = 1; i <= 2; i++)
            {
                if (!Eligible(i, target, job, below)) continue;
                int prior = Morale[i];
                Morale[i] = Math.Max(0, Math.Min(100, prior + delta));
                if (prior != Morale[i]) changed += count;
            }
            return changed;
        }

        public BonusReview Review(int job, int below) => new ReviewTeam(this, null, job, below);
        public BonusReview Review(Department target, int job, int below) =>
            new ReviewTeam(this, target, job, below);

        sealed class ReviewTeam : BonusReview
        {
            readonly Office office;
            readonly Department? target;
            readonly int job, below;
            public override Budget Budget { get; }
            public override int Count { get; }
            public override float Mean { get; }
            public override float Lowest { get; }

            internal ReviewTeam(Office office, Department? target, int job, int below)
            {
                this.office = office;
                this.target = target;
                this.job = job;
                this.below = below;
                Budget = office.Snapshot().Value;
                int sum = 0;
                Lowest = 100;
                for (int i = 1; i <= 2; i++)
                    if (office.Eligible(i, target, job, below))
                    {
                        Count += office.count;
                        sum += office.Morale[i] * office.count;
                        Lowest = Math.Min(Lowest, office.Morale[i]);
                    }
                Mean = Count == 0 ? 0 : (float)sum / Count;
            }

            public override bool TryAward(int boost, int cost, long reserve, long cap)
            {
                long total = (long)cost * Count;
                if (total > cap || Budget.Balance - total < reserve ||
                    !office.TrySpend(Budget, total, Expense.Payroll)) return false;
                office.Change(target, boost, job, below);
                return true;
            }
        }
    }
}
