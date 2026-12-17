using System;
using Mgs.ModApi;

namespace Mgs.Host;

internal sealed partial class Company : IPayroll, IWorld, IFinance, INpcCatalog, ITeam
{
    readonly mainScript main;
    internal Company(mainScript main) => this.main = main;
    public int Id => main.myID;
    public int Year => main.year;
    public int Month => main.month;
    public int Week => main.week;
    public long Money => main.money;

    readonly int thread = Environment.CurrentManagedThreadId;
    bool Active => thread == Environment.CurrentManagedThreadId && Plugin.Solo(main)
        && ReferenceEquals(Plugin.Mods.Company, this);

    internal static Rival Read(publisherScript p) => new(p.myID, p.ownerID, p.fanGenre,
        p.country, p.newGameInWeeks, p.developmentSpeed, p.stars, p.relation, p.firmenwert,
        p.developer, p.publisher, p.onlyMobile);

    static Employee Read(characterScript e) => new(e.myID, e.roomID, e.beruf, e.krank,
        e.s_motivation, e.s_gamedesign, e.s_programmieren, e.s_grafik, e.s_sound,
        e.s_pr, e.s_gametests, e.s_technik, e.s_forschen);

    bool Visible(publisherScript p) => p && p.mS_ == main && p.isUnlocked && !p.isPlayer
        && !p.tf_geschlossen && p.myID != main.myID;

    public Rival[] Rivals()
    {
        if (!Active || main.arrayPublisherScripts == null) return Array.Empty<Rival>();
        var result = new System.Collections.Generic.List<Rival>(main.arrayPublisherScripts.Length);
        foreach (var p in main.arrayPublisherScripts)
            if (Visible(p)) result.Add(Read(p));
        return result.ToArray();
    }

    public Employee[] Employees()
    {
        if (!Active || main.arrayCharactersScripts == null) return Array.Empty<Employee>();
        var result = new System.Collections.Generic.List<Employee>(main.arrayCharactersScripts.Length);
        foreach (var e in main.arrayCharactersScripts)
            if (e && e.mS_ == main) result.Add(Read(e));
        return result.ToArray();
    }

    public int Motivate(int delta, int job = -1, int below = 101)
    {
        if (!Active || delta < -100 || delta > 100 || delta == 0 || job < -1
            || below < 1 || below > 101 || main.arrayCharactersScripts == null) return 0;
        var seen = new System.Collections.Generic.HashSet<int>();
        int changed = 0;
        foreach (var e in main.arrayCharactersScripts)
        {
            if (!e || e.mS_ != main || (job != -1 && e.beruf != job) || e.s_motivation >= below
                || !seen.Add(e.myID))
                continue;
            float before = e.s_motivation;
            e.AddMotivation(delta);
            if (e.s_motivation != before) changed++;
        }
        return changed;
    }

    public bool TryMotivate(Employee expected, float delta)
    {
        if (!Active || !(delta >= -100 && delta <= 100) || main.arrayCharactersScripts == null)
            return false;
        foreach (var e in main.arrayCharactersScripts)
            if (e && e.mS_ == main && e.myID == expected.Id && Read(e).Equals(expected))
            {
                e.AddMotivation(delta);
                return true;
            }
        return false;
    }

    public bool TryReschedule(Rival expected, int weeks)
    {
        if (!Active || weeks < 5 || weeks > 520 || main.arrayPublisherScripts == null)
            return false;
        foreach (var p in main.arrayPublisherScripts)
            if (Visible(p) && p.developer && p.myID == expected.Id && p.newGameInWeeks > 0
                && Read(p).Equals(expected))
            {
                p.SetNewGameInWeeks(weeks);
                return true;
            }
        return false;
    }

    public bool TryAddGame(string title, int genre)
    {
        if (!Active || !main.tS_ || !main.genres_) return false;
        var text = main.tS_;
        return Runtime.InsertGame(ref text.npcGames, ref text.npcGameNameInUse,
            main.genres_.genres_LEVEL?.Length ?? 0, title, genre);
    }

    internal bool Owns(mainScript instance) => ReferenceEquals(instance, main) && Active;

    public Budget? Snapshot()
    {
        if (!Active || main.finanzenMonat?.Length != 100 || main.finanzenJahr?.Length != 100
            || main.finanzenMonatLast?.Length != 100 || main.finanzenJahrLast?.Length != 100)
            return null;
        return new Budget(Money, main.finanzenMonat_GetGewinn(), main.finanzenMonatLast_GetGewinn(),
            main.finanzenJahr_GetGewinn(), main.finanzenJahrLast_GetGewinn(), Year, Month, Week);
    }

    bool CanPost(Budget expected, long amount, int row, bool income)
    {
        if (row < 0 || amount <= 0 || !Active || Plugin.Mods.ReportingTransaction
            || Snapshot() is not Budget current || current.Year != expected.Year
            || current.Month != expected.Month || current.Week != expected.Week
            || current.Balance != expected.Balance || current.MonthProfit != expected.MonthProfit
            || current.YearProfit != expected.YearProfit || current.PreviousYearProfit != expected.PreviousYearProfit
            || current.PreviousMonthProfit != expected.PreviousMonthProfit) return false;
        long max = long.MaxValue - amount;
        return main.finanzenMonat[row] <= max && main.finanzenJahr[row] <= max
            && (income ? Money <= max && current.MonthProfit <= max && current.YearProfit <= max
                : Money >= amount && current.MonthProfit >= long.MinValue + amount
                    && current.YearProfit >= long.MinValue + amount);
    }

    public bool TrySpend(Budget expected, long amount, Expense category)
    {
        int row = category switch
        {
            Expense.Room => 0, Expense.Furniture => 1, Expense.EngineFeature => 3,
            Expense.Payroll => 4, Expense.SubsidiaryAdmin => 16, Expense.Subsidy => 18, _ => -1
        };
        if (!CanPost(expected, amount, row, false)) return false;
        main.Pay(amount, (int)category);
        return true;
    }

    public bool TryEarn(Budget expected, long amount, Income category)
    {
        int row = category switch { Income.FurnitureSale => 54, Income.GameSales => 50, _ => -1 };
        if (!CanPost(expected, amount, row, true)) return false;
        main.Earn(amount, (int)category);
        return true;
    }

    public bool TryPay(int amount, Kind category)
    {
        if (amount < 0 || !Enum.IsDefined(typeof(Kind), category))
            throw new ArgumentOutOfRangeException();
        if (!Active || Plugin.Mods.ReportingTransaction || main.NotEnoughMoney(amount)) return false;
        main.Pay(amount, category == Kind.Room ? 0 : 1);
        return true;
    }
}
