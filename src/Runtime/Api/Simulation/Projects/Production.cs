using System;

namespace Mgs.ModApi;

public readonly struct ProductionPlan
{
    public readonly int Size, Marketing;
    public ProductionPlan(int size, int marketing) { Size = size; Marketing = marketing; }
    public float Hype => Marketing / 7500f;
}

public readonly struct ProductionContext
{
    public readonly int Studio, Genre, Year, Speed;
    public readonly float Stars;
    public readonly PlatformMode Mode;
    readonly int a, b, c, d, e, f;
    public ProductionContext(int studio, int genre, int year, float stars, int speed,
        PlatformMode mode, int[] costs, int difficulty = 0)
    {
        if (costs == null || costs.Length < 6 || difficulty < 0)
            throw new ArgumentException("Expected six size costs and non-negative difficulty");
        Studio = studio;
        Genre = genre;
        Year = year;
        Stars = stars;
        Speed = speed;
        Mode = mode;
        int Scale(int value)
        {
            long cost = value * (1L + difficulty);
            return cost < 0 || cost > int.MaxValue ? -1 : (int)cost;
        }
        a = costs[0];
        b = Scale(costs[1]);
        c = Scale(costs[2]);
        d = Scale(costs[3]);
        e = Scale(costs[4]);
        f = Scale(costs[5]);
    }

    public int MaxSize => Year < 1979 ? 0 : Year < 1984 ? 1 :
        Year < 1986 || Mode == PlatformMode.Retro ? 2 : Year < 1990 ? 3 : Year < 2020 ? 4 : 5;

    public bool Valid => Genre >= 0 && Genre <= 65535 && Year >= 1 && Year <= 9999 &&
        Stars >= 0 && Stars <= 5 && Speed >= 0 && Speed <= 2 &&
        (Mode is PlatformMode.Standard or PlatformMode.Exclusive or PlatformMode.Mobile or PlatformMode.Arcade ||
            (Mode == PlatformMode.Retro && Year > 1995)) &&
        a >= 0 && b >= 0 && c >= 0 && d >= 0 && e >= 0 && f >= 0;

    public int SizeCost(int size) => size switch
    {
        0 => a, 1 => b, 2 => c, 3 => d, 4 => e, 5 => f,
        _ => throw new ArgumentOutOfRangeException(nameof(size))
    };

    public long Total(ProductionPlan plan) => (long)SizeCost(plan.Size) + plan.Marketing;
    public bool Allows(ProductionPlan plan) => Valid && plan.Size >= 0 && plan.Size <= MaxSize &&
        plan.Marketing >= 0 && plan.Marketing <= 750000;
}

public sealed partial class Context
{
    public Func<ProductionContext, ProductionPlan, ProductionPlan> PlanProduction { get; set; }
    internal readonly Timing ProductionTime = new();
}

public sealed partial class Runtime
{
    public bool HasProduction
    {
        get
        {
            foreach (var c in contexts) if (c.PlanProduction != null) return true;
            return false;
        }
    }

    public ProductionPlan PlanProject(ProductionContext studio, ProductionPlan current)
    {
        if (!studio.Allows(current)) return current;
        foreach (var c in contexts)
        {
            if (c.PlanProduction == null) continue;
            long start = Profiling ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            try
            {
                var next = c.PlanProduction(studio, current);
                if (!studio.Allows(next)) throw new ArgumentOutOfRangeException("production");
                current = next;
            }
            catch (Exception ex) { c.PlanProduction = null; Fault(c, "PlanProduction", ex); }
            if (Profiling) c.ProductionTime.Sample(start);
        }
        return current;
    }
}
