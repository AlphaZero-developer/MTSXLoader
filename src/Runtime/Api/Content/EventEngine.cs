using System;
using System.Collections.Generic;
using Mgs.Content;

namespace Mgs.ModApi;

public interface ITeam
{
    int Motivate(int delta, int job = -1, int below = 101);
}

public sealed partial class Context
{
    public ITeam Team => Company as ITeam;
    internal void RuleError(string id, Exception ex) => runtime.RuleError(this, id, ex);
}

public sealed partial class Runtime
{
    internal void RuleError(Context c, string id, Exception ex) => Fault(c, "Event." + id, ex);
}

internal sealed partial class EventEngine
{
    sealed class State
    {
        internal readonly ContentPack.Rule Rule;
        internal readonly string Key;
        internal int Count, Wait, Left;
        internal bool Disabled, Planned;
        internal void Disable(Context c, Exception ex)
        {
            Disabled = true;
            Left = 0;
            c.RuleError(Rule.Id, ex);
        }
        internal readonly Department Target;
        internal State(ContentPack.Rule rule, Context c)
        {
            Rule = rule;
            if (rule.Room.Length != 0) Target = Department.Specialization(c.Id + ":" + rule.Room);
            Key = "event." + rule.Id;
        }

        internal void Restore(string data)
        {
            Disabled = false;
            Count = Wait = Left = 0;
            if (data.Length == 0) return;
            var parts = data.Split(',');
            if (parts.Length != 3 || !int.TryParse(parts[0], out int count) || count < 0
                || !int.TryParse(parts[1], out int wait) || wait < 0 || wait > 5200
                || !int.TryParse(parts[2], out int left) || left < 0 || left > 5200)
                throw new FormatException("Invalid event state " + Rule.Id);
            Count = count;
            Wait = wait;
            Left = left;
        }
    }

    readonly Context c;
    readonly List<State> rules = new();
    readonly EventPlanner planner;
    readonly Dictionary<ContentPack.Rule, State> planned = new();
    readonly Func<ContentPack.Rule, bool> eligible;
    bool Eligible(ContentPack.Rule r)
    {
        var s = planned[r];
        return !s.Disabled && s.Wait <= 1 && s.Count < r.Limit &&
            EventPlanner.Available(r, c.Company.Year, c.Company.Money) && HasTarget(s);
    }
    int percent = 100;
    int delay;
    int lastWeek = -1;
    internal EventEngine(Context context, ContentPack pack)
    {
        c = context;
        foreach (var rule in pack.Events) rules.Add(new State(rule, c));
        if (pack.Plan != null)
        {
            planner = new EventPlanner(c, pack.Plan);
            eligible = Eligible;
            foreach (var s in rules)
                if (pack.Plan.Options.Contains(s.Rule))
                {
                    s.Planned = true;
                    planned.Add(s.Rule, s);
                }
        }
        c.OnEvent = Handle;
        c.OnRelease = game => Run(game);
        if (pack.Events.Exists(r => r.Action == "Productivity")) c.WorkFactor = Productivity;
        if (pack.Events.Exists(r => r.Action == "NpcDelay"))
        {
            var prior = c.PlanRelease;
            c.PlanRelease = (npc, weeks) =>
                Math.Max(1, Math.Min(520, (prior?.Invoke(npc, weeks) ?? weeks) + delay));
        }
    }

    int Date => c.Company == null ? -1 :
        c.Company.Year * 10000 + c.Company.Month * 100 + c.Company.Week;

    void Handle(Notice notice)
    {
        switch (notice.Signal)
        {
            case Signal.NewGame:
            case Signal.Loaded:
                planner?.Restore(notice.Signal == Signal.Loaded);
                lastWeek = Date;
                foreach (var state in rules)
                {
                    try { state.Restore(notice.Signal == Signal.NewGame ? "" : c.Get(state.Key)); }
                    catch (FormatException ex) { state.Disable(c, ex); }
                }
                Refresh();
                break;
            case Signal.Saving:
                planner?.Save();
                foreach (var s in rules)
                    if (!s.Disabled)
                        c.Set(s.Key, FormattableString.Invariant($"{s.Count},{s.Wait},{s.Left}"));
                break;
            case Signal.WeekChanged:
                Advance();
                break;
        }
    }

    void Advance()
    {
        int date = Date;
        if (date == -1 || lastWeek == date) return;
        if (lastWeek == -1) { lastWeek = date; return; }
        lastWeek = date;
        foreach (var s in rules)
        {
            if (s.Wait > 0) s.Wait--;
            if (s.Left > 0) s.Left--;
        }
        Run(null);
        planner?.Schedule(eligible);
    }

    void Run(Release? release)
    {
        if (c.Company == null) return;
        if (release.HasValue) Advance();
        string choice = release.HasValue ? null : planner?.Take();
        foreach (var s in rules)
        {
            var r = s.Rule;
            if (s.Planned && r.Id != choice) continue;
            if (s.Disabled || r.Release != release.HasValue || s.Wait > 0 || s.Count >= r.Limit
                || c.Company.Year < r.Year || (r.Balance >= 0 && c.Company.Money < r.Balance))
                continue;
            if (release is Release g && (g.Review < r.Review || (r.Genre >= 0 && g.Genre != r.Genre)
                || (r.Owner == "Player" && g.Developer != c.Company.Id)
                || (r.Owner == "Rival" && (g.Developer < 0 || g.Developer == c.Company.Id)))) continue;
            try { if (!Apply(s)) continue; }
            catch (Exception ex) { s.Disable(c, ex); continue; }
            s.Count++;
            s.Wait = r.Cooldown;
            if (r.Action == "Productivity" || r.Action == "NpcDelay") s.Left = r.Duration;
            c.Log($"EVENT id={r.Id} action={r.Action} count={s.Count}");
        }
        Refresh();
    }

    bool Apply(State s)
    {
        var r = s.Rule;
        if (r.Room.Length != 0) return ApplyDepartment(s);
        if (r.Action == "Motivate") return c.Team?.Motivate(r.Amount, r.Job, r.Below) > 0;
        if (r.Action == "Productivity" || r.Action == "NpcDelay") return true;
        var finance = c.Finance;
        if (finance?.Snapshot() is not Budget budget) return false;
        return r.Action == "SalesBonus"
            ? finance.TryEarn(budget, r.Amount, Income.GameSales)
            : finance.TrySpend(budget, r.Amount, Expense.Subsidy);
    }

    void Refresh()
    {
        percent = 100;
        boosts.Clear();
        delay = 0;
        foreach (var s in rules)
        {
            if (s.Left <= 0) continue;
            if (s.Rule.Action == "Productivity") AddBoost(s);
            if (s.Rule.Action == "NpcDelay") delay += s.Rule.Amount;
        }
    }
}
