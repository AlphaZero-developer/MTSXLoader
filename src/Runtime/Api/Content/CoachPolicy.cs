using System;
using Mgs.Content;
using Mgs.ModApi.AI;

namespace Mgs.ModApi;

public readonly struct Bonus
{
    public readonly int Boost, Cost;
    public readonly long Total;
    internal Bonus(int boost, int cost, int count)
    {
        Boost = boost;
        Cost = cost;
        Total = (long)cost * count;
    }
}

public interface IPayroll
{
    BonusReview Review(int job, int below);
}

public abstract class BonusReview
{
    public abstract Budget Budget { get; }
    public abstract int Count { get; }
    public abstract float Mean { get; }
    public abstract float Lowest { get; }
    public abstract bool TryAward(int boost, int cost, long reserve, long cap);
}

public sealed partial class Context
{
    public IPayroll Payroll => Company as IPayroll;
    internal void CoachLog(string result) => runtime.StrategyLog($"COACH mod={Id} {result}");
}

public sealed class CoachPolicy
{
    readonly ContentPack.Strategy spec;
    readonly DensePolicy policy;
    readonly float[] input = new float[5], hidden, scores;
    public string Room => spec.Room;
    public int Interval => spec.Interval;
    public int Below => spec.Below;
    public int Job => spec.Job;
    public int Cap => spec.Cap;
    public int Reserve => spec.Reserve;

    internal CoachPolicy(ContentPack.Strategy strategy)
    {
        spec = strategy;
        policy = new DensePolicy(5, spec.Hidden.ToArray(), spec.Bias.ToArray(),
            spec.Output.ToArray(), spec.Scores.ToArray());
        hidden = new float[policy.Hidden];
        scores = new float[policy.Outputs];
    }

    public static CoachPolicy Load(string file) =>
        new(ContentPack.Read(file).Coach ?? throw new ArgumentException("Expected Coach in pack"));

    internal static void Encode(float[] input, long available, long monthProfit, int count,
        float mean, float lowest, int cap)
    {
        input[0] = 1 - mean / 100f;
        input[1] = 1 - lowest / 100f;
        input[2] = Math.Min(1, count / 100f);
        input[3] = (float)available / cap;
        input[4] = Math.Max(-1, Math.Min(1, (float)monthProfit / cap));
    }

    public Bonus Decide(long balance, long monthProfit, int count, float mean, float lowest)
    {
        if (count < 0 || !(lowest >= 0 && mean >= lowest && mean <= 100))
            throw new ArgumentException("Invalid employee statistics");
        if (count == 0 || balance <= Reserve || lowest >= Below || mean >= Below) return default;
        long available = Math.Min((long)Cap, balance - Reserve);
        Encode(input, available, monthProfit, count, mean, lowest, Cap);
        policy.Decide(input, hidden, scores);
        int best = -1;
        for (int i = 0; i < scores.Length; i++)
            if ((long)spec.Costs[i] * count <= available && (best < 0 || scores[i] > scores[best]))
                best = i;
        return new Bonus(spec.Choices[best], spec.Costs[best], count);
    }

    internal void Attach(Context c)
    {
        const string key = "coach.wait";
        var target = Room.Length == 0 ? default : Department.Specialization(c.Id + ":" + Room);
        int wait = 0, date = -1;
        bool disabled = false;
        int Current() => c.Company == null ? -1 :
            c.Company.Year * 10000 + c.Company.Month * 100 + c.Company.Week;
        c.OnEvent += e =>
        {
            if (e.Signal == Signal.NewGame || e.Signal == Signal.Loaded)
            {
                date = Current();
                wait = 0;
                disabled = e.Signal == Signal.Loaded &&
                    (!int.TryParse(c.Get(key, "0"), out wait) || wait < 0 || wait > 520);
                if (disabled) c.RuleError("Coach", new FormatException("Invalid coach state"));
                return;
            }
            if (disabled) return;
            if (e.Signal == Signal.Saving) c.Set(key, wait.ToString());
            if (e.Signal != Signal.WeekChanged || c.Payroll == null || date == Current()) return;
            date = Current();
            if (wait > 0 && --wait > 0) return;
            wait = Interval;
            try
            {
                var team = Room.Length == 0 ? c.Payroll.Review(Job, Below)
                    : c.Departments?.Review(target, Job, Below);
                if (team == null || team.Count == 0) return;
                var b = team.Budget;
                var bonus = Decide(b.Balance, b.MonthProfit, team.Count, team.Mean, team.Lowest);
                c.Recording?.Award(c.Id, spec, team, bonus.Boost);
                if (bonus.Boost == 0) return;
                if (team.TryAward(bonus.Boost, bonus.Cost, Reserve, Cap))
                    c.CoachLog($"employees={team.Count} boost={bonus.Boost} total={bonus.Total}");
                else c.CoachLog("skipped=stale_or_unavailable");
            }
            catch (Exception ex) { disabled = true; c.RuleError("Coach", ex); }
        };
    }
}
