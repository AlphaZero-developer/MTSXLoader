using System;
using System.Collections.Generic;
using System.Globalization;
using Mgs.Content;
using Mgs.ModApi.AI;

namespace Mgs.ModApi;

public sealed partial class Runtime
{
    internal void StrategyLog(string message) => log(message);
    internal readonly Dictionary<string, ITextModel> Models = new(StringComparer.OrdinalIgnoreCase);
    public void SetStrategyModel(string pack, ITextModel model)
    {
        Context.Key(pack);
        if (model == null) Models.Remove(pack);
        else Models[pack] = model;
    }

    public static int Predict(string path, Rival npc, int year, int weeks)
    {
        if (weeks < 1 || weeks > 520) throw new ArgumentOutOfRangeException(nameof(weeks));
        var pack = ContentPack.Read(path);
        if (!pack.Strategies.TryGetValue(npc.Genre, out var s))
            throw new ArgumentException("No strategy for genre " + npc.Genre);
        return new StrategyRunner(s).Local(npc, year, weeks);
    }
}

public sealed partial class Context
{
    internal void StrategyLog(int genre, string result, bool fallback = false)
    {
        string code = fallback ? "STRATEGY_FALLBACK" : "STRATEGY";
        runtime.StrategyLog($"{code} mod={Id} genre={genre} {result}");
    }
    internal bool StrategyRequest(ITextModel model, string prompt, Action<string> done,
        Action<Exception> failed) =>
        runtime.Enqueue(this, token => model.CompleteAsync(prompt, token), done, 10000, failed);

    internal ITextModel StrategyModel(string pack) =>
        runtime.Models.TryGetValue(pack, out var result) ? result : null;
}

internal sealed class StrategyRunner
{
    readonly ContentPack.Strategy spec;
    readonly DensePolicy policy;
    readonly float[] input = new float[5], hidden, scores;
    int wait, epoch;
    int? decision;
    ITextModel provider;

    internal StrategyRunner(ContentPack.Strategy spec)
    {
        this.spec = spec;
        policy = new DensePolicy(5, spec.Hidden.ToArray(), spec.Bias.ToArray(),
            spec.Output.ToArray(), spec.Scores.ToArray());
        hidden = new float[policy.Hidden];
        scores = new float[policy.Outputs];
    }

    internal static void Encode(float[] input, Rival npc, int year, int weeks)
    {
        input[0] = weeks / 26f;
        input[1] = Math.Max(0, Math.Min(1, (year - 1976) / 50f));
        input[2] = npc.MobileOnly ? 1 : 0;
        input[3] = float.IsNaN(npc.Stars) ? 0 : Math.Max(0, Math.Min(1, npc.Stars / 5));
        input[4] = Math.Max(0, Math.Min(1, npc.DevelopmentSpeed / 2f));
    }

    internal int Local(Rival npc, int year, int weeks)
    {
        Encode(input, npc, year, weeks);
        return spec.Choices[policy.Decide(input, hidden, scores)];
    }

    void Reset()
    {
        epoch++;
        wait = 0;
        decision = null;
    }

    void Tick(Signal signal)
    {
        if (signal == Signal.NewGame || signal == Signal.Loaded) Reset();
        else if (signal == Signal.WeekChanged && wait > 0 && --wait == 0) Reset();
    }

    int Decide(Context c, string pack, Rival npc, int weeks)
    {
        var model = c.StrategyModel(pack);
        if (!ReferenceEquals(provider, model))
        {
            Reset();
            provider = model;
        }
        int year = c.Company?.Year ?? 1976;
        if (model != null && wait == 0 && c.Company != null)
            Request(c, model, npc.Genre, year, weeks);
        int choice = decision ?? Local(npc, year, weeks);
        c.Recording?.Strategy(pack, npc, year, weeks, choice);
        return choice;
    }

    void Request(Context c, ITextModel model, int genre, int year, int weeks)
    {
        int generation = epoch;
        wait = spec.Interval;
        var choices = string.Join(",", spec.Choices);
        var prompt = FormattableString.Invariant(
            $"Year {year}, genre {genre}, cycle {weeks} weeks. Choose a market delay in weeks. Return only one integer from [{choices}].");
        bool Current() => epoch == generation && ReferenceEquals(model, c.StrategyModel(c.Id));
        bool queued = c.StrategyRequest(model, prompt, answer =>
        {
            if (!Current()) return;
            if (int.TryParse(answer?.Trim(), NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out var delta) && spec.Choices.Contains(delta))
            {
                decision = delta;
                c.StrategyLog(genre, $"weeks={delta}");
            }
            else c.StrategyLog(genre, "reason=invalid_choice", true);
        }, error =>
        {
            if (!Current()) return;
            string reason = error is OperationCanceledException ? "timeout" : error.GetType().Name;
            c.StrategyLog(genre, "reason=" + reason, true);
        });
        if (!queued) c.StrategyLog(genre, "reason=queue_full", true);
    }

    internal static void Attach(Context c, ContentPack pack)
    {
        var runners = new Dictionary<int, StrategyRunner>();
        foreach (var pair in pack.Strategies) runners.Add(pair.Key, new StrategyRunner(pair.Value));
        var prior = c.PlanRelease;
        c.PlanRelease = (npc, weeks) =>
        {
            weeks = prior?.Invoke(npc, weeks) ?? weeks;
            if (!runners.TryGetValue(npc.Genre, out var runner)) return weeks;
            return Math.Max(1, Math.Min(520, weeks + runner.Decide(c, pack.Id, npc, weeks)));
        };
        c.OnEvent += notice =>
        {
            if (notice.Signal == Signal.NewGame || notice.Signal == Signal.Loaded
                || notice.Signal == Signal.WeekChanged)
                foreach (var runner in runners.Values) runner.Tick(notice.Signal);
        };
    }
}
