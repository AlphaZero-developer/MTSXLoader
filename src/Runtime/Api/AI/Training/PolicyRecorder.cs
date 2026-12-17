using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Mgs.Content;
using Mgs.ModApi.AI;

namespace Mgs.ModApi;

public sealed class PolicyRecorder
{
    readonly HashSet<string> inputs = new(StringComparer.Ordinal);
    readonly HashSet<int> observed = new();
    readonly List<string> lines = new();
    readonly float[] input = new float[5];
    internal readonly string Pack;
    internal readonly int Genre;

    internal PolicyRecorder(string pack, string target)
    {
        Pack = Context.Key(pack);
        if (target == "production") Genre = -5;
        else if (target == "platforms") Genre = -4;
        else if (target == "pricing") Genre = -3;
        else if (target == "market") Genre = -2;
        else if (target == "coach") Genre = -1;
        else if (!int.TryParse(target, NumberStyles.None, CultureInfo.InvariantCulture, out Genre)
            || Genre < 0 || Genre > 65535) throw new ArgumentException("Expected production, platforms, pricing, market, coach or genre ID");
    }

    public int Count => lines.Count;

    internal void Strategy(string pack, Rival npc, int year, int weeks, int choice)
    {
        if (Genre < 0 || Genre != npc.Genre || !Pack.Equals(pack, StringComparison.OrdinalIgnoreCase)
            || Count >= 10000 || year < 1 || year > 9999 || weeks < 1 || weeks > 520) return;
        StrategyRunner.Encode(input, npc, year, weeks);
        if (!inputs.Add(TrainingSet.Key(input, 0))) return;
        float stars = float.IsNaN(npc.Stars) ? 0 : Math.Max(0, Math.Min(5, npc.Stars));
        int speed = Math.Max(0, Math.Min(2, npc.DevelopmentSpeed));
        Add(choice, FormattableString.Invariant($"{weeks},{year},{npc.MobileOnly},{stars:R},{speed}"));
    }

    internal void Production(string pack, ContentPack.Strategy spec, ProductionContext s, int tier)
    {
        if (Genre != -5 || !Pack.Equals(pack, StringComparison.OrdinalIgnoreCase) || Count >= 10000) return;
        int mask = ProductionPolicy.Encode(spec, input, s);
        if (!inputs.Add(TrainingSet.Key(input, mask))) return;
        string costs = FormattableString.Invariant(
            $"{s.SizeCost(0)}|{s.SizeCost(1)}|{s.SizeCost(2)}|{s.SizeCost(3)}|{s.SizeCost(4)}|{s.SizeCost(5)}");
        Add(tier, FormattableString.Invariant($"{s.Year},{s.Stars:R},{s.Speed},{(int)s.Mode},{costs}"));
    }

    internal void Platforms(string pack, ContentPack.Strategy spec, PlatformContext studio, PlatformMode mode)
    {
        if (Genre != -4 || !Pack.Equals(pack, StringComparison.OrdinalIgnoreCase) || Count >= 10000) return;
        int mask = PlatformPolicy.Encode(spec, input, studio);
        if (!inputs.Add(TrainingSet.Key(input, mask))) return;
        Add((int)mode, FormattableString.Invariant(
            $"{studio.Year},{studio.Stars:R},{studio.Speed},{studio.Publisher},{studio.MobileUnlocked}"));
    }

    internal void Pricing(string pack, float[] features, PriceContext game, int tier)
    {
        if (Genre != -3 || !Pack.Equals(pack, StringComparison.OrdinalIgnoreCase) ||
            Count >= 10000 || !inputs.Add(TrainingSet.Key(features, 0))) return;
        Add(tier, FormattableString.Invariant(
            $"{game.Review},{game.Size},{game.Hype:R},{game.Popularity:R},{game.Saturation}"));
    }

    internal void Candidate(string pack, float[] features, float popularity, int saturation, bool pick)
    {
        if (Genre != -2 || !Pack.Equals(pack, StringComparison.OrdinalIgnoreCase) ||
            Count >= 10000 || !inputs.Add(TrainingSet.Key(features, 3))) return;
        Add(pick ? 1 : 0, FormattableString.Invariant(
            $"{popularity:R},{saturation},{features[2] > 0},{features[3] > 0},{features[4] > 0}"));
    }

    internal void Award(string pack, ContentPack.Strategy spec, BonusReview team, int choice)
    {
        if (Genre != -1 || !Pack.Equals(pack, StringComparison.OrdinalIgnoreCase)
            || Count >= 10000 || team.Count < 1 || team.Count > 10000 ||
            team.Budget.Balance <= spec.Reserve || team.Mean >= spec.Below) return;
        var b = team.Budget;
        long available = Math.Min((long)spec.Cap, b.Balance - spec.Reserve);
        CoachPolicy.Encode(input, available, b.MonthProfit, team.Count, team.Mean, team.Lowest, spec.Cap);
        int mask = TrainingSet.Mask(spec, team.Count, available);
        if (!inputs.Add(TrainingSet.Key(input, mask))) return;
        Add(choice, FormattableString.Invariant(
            $"{b.Balance},{b.MonthProfit},{team.Count},{team.Mean:R},{team.Lowest:R}"));
    }

    void Add(int choice, string values)
    {
        string split = !observed.Add(choice) && (Count + 1) % 5 == 0 ? "test" : "train";
        lines.Add(FormattableString.Invariant($"{split},{values},{choice}"));
    }

    public void Export(string path)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        using var output = new StreamWriter(stream, new UTF8Encoding(false));
        output.WriteLine(TrainingSet.Header(Genre == -1, Genre == -2, Genre == -3, Genre == -4, Genre == -5));
        foreach (var line in lines) output.WriteLine(line);
    }
}

public sealed partial class Runtime
{
    public PolicyRecorder Recording { get; private set; }

    public PolicyRecorder RecordPolicy(string pack, string target) =>
        Recording = new PolicyRecorder(pack, target);

    public void StopRecording() => Recording = null;
}

public sealed partial class Context
{
    internal PolicyRecorder Recording => runtime.Recording;
}
