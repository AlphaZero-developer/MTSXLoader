using System.Diagnostics;
using System.Globalization;

namespace Mgs.ModApi;

internal sealed class Timing
{
    long calls, total, peak;
    public void Sample(long start)
    {
        long elapsed = Stopwatch.GetTimestamp() - start;
        calls++;
        total += elapsed;
        if (elapsed > peak) peak = elapsed;
    }

    public override string ToString()
    {
        double us = 1000000.0 / Stopwatch.Frequency;
        double mean = calls == 0 ? 0 : total * us / calls;
        return string.Format(CultureInfo.InvariantCulture,
            "calls={0} mean_us={1:F3} max_us={2:F3}", calls, mean, peak * us);
    }
}

public sealed partial class Context
{
    internal readonly Timing EventTime = new();
    internal readonly Timing WorkTime = new();
    internal readonly Timing ScheduleTime = new();
}

public sealed partial class Runtime
{
    public bool Profiling { get; set; }

    public void ReportPerformance()
    {
        foreach (var c in contexts)
        {
            log($"PERF mod={c.Id} callback=OnEvent {c.EventTime}");
            log($"PERF mod={c.Id} callback=OnTransaction {c.TransactionTime}");
            log($"PERF mod={c.Id} callback=WorkFactor {c.WorkTime}");
            log($"PERF mod={c.Id} callback=PlanProduction {c.ProductionTime}");
            log($"PERF mod={c.Id} callback=ChoosePlatform {c.PlatformTime}");
            log($"PERF mod={c.Id} callback=SetPrice {c.PriceTime}");
            log($"PERF mod={c.Id} callback=ChooseGenre {c.GenreTime}");
            log($"PERF mod={c.Id} callback=PlanRelease {c.PlanTime}");
            log($"PERF mod={c.Id} callback=OnRelease {c.ReleaseTime}");
            log($"PERF mod={c.Id} callback=ReleaseWeeks {c.ScheduleTime}");
        }
    }
}
