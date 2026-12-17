using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Mgs.Content;

namespace Mgs.ModApi.AI;

public sealed class PolicyReport
{
    public int TrainCount { get; internal set; }
    public int TrainCorrect { get; internal set; }
    public int TestCount { get; internal set; }
    public int TestCorrect { get; internal set; }
    public IReadOnlyList<string> Errors { get; internal set; }
    public override string ToString() =>
        $"train={TrainCorrect}/{TrainCount} test={TestCorrect}/{TestCount}";
}

public static class PolicyTrainer
{
    public static PolicyReport Evaluate(string pack, string target, string csv)
    {
        var data = new TrainingSet(pack, target, csv);
        return Measure(data, data.Spec);
    }

    public static PolicyReport Train(string pack, string target, string csv, string output,
        CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        string dest = Path.GetFullPath(output);
        if (!dest.EndsWith(".mgs.xml", StringComparison.OrdinalIgnoreCase) ||
            dest.EndsWith(".sav.mgs.xml", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Expected a new .mgs.xml file");
        if (File.Exists(dest) || Directory.Exists(dest)) throw new IOException("Destination exists");
        var data = new TrainingSet(pack, target, csv);
        new PolicyFit(data.Spec.Choices.Count).Fit(data, token);
        var folder = Path.GetDirectoryName(dest);
        Directory.CreateDirectory(folder);
        string temp = Path.Combine(folder, ".model-" + Guid.NewGuid().ToString("N") + ".tmp");
        var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write);
        try
        {
            using (stream) data.Document.Save(stream);
            var saved = ContentPack.Read(temp);
            var report = Measure(data, data.Production ? saved.Production : data.Platforms ? saved.Platforms : data.Pricing ? saved.Pricing :
                data.Market ? saved.Market : data.Coach ? saved.Coach : saved.Strategies[data.Genre]);
            token.ThrowIfCancellationRequested();
            File.Move(temp, dest);
            return report;
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    static PolicyReport Measure(TrainingSet data, ContentPack.Strategy spec)
    {
        var report = new PolicyReport();
        var errors = new List<string>();
        var coach = data.Coach ? new CoachPolicy(spec) : null;
        var market = data.Market ? new GenrePolicy(spec) : null;
        var pricing = data.Pricing ? new PricingPolicy(spec) : null;
        var platforms = data.Platforms ? new PlatformPolicy(spec) : null;
        var production = data.Production ? new ProductionPolicy(spec) : null;
        var runner = data.Production || data.Platforms || data.Pricing || data.Market || data.Coach ? null : new StrategyRunner(spec);
        foreach (var row in data.Rows)
        {
            int actual = data.Production ? production.Decide(row.Project).Value.Tier :
                data.Platforms ? (int)platforms.Decide(row.Studio).Value : data.Pricing ? pricing.Decide(row.Game).Value.Id :
                data.Market ? (market.Margin(row.Input) > 0 ? 1 : 0) : data.Coach
                ? coach.Decide(row.Money, row.Profit, row.Count, row.Mean, row.Low).Boost
                : runner.Local(row.Rival, row.Year, row.Rival.Weeks);
            int expected = data.Spec.Choices[row.Label];
            if (row.Test)
            {
                report.TestCount++;
                if (actual == expected) report.TestCorrect++;
            }
            else
            {
                report.TrainCount++;
                if (actual == expected) report.TrainCorrect++;
            }
            if (actual != expected)
                errors.Add($"line={row.Line} split={(row.Test ? "test" : "train")} expected={expected} actual={actual}");
        }
        report.Errors = errors.AsReadOnly();
        return report;
    }
}
