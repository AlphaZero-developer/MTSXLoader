using System;

namespace Mgs.ModApi;

/// <summary>Cumulative sales and gross revenue at the end of a sales calculation.</summary>
public readonly struct GameSales
{
    public readonly int Id, Developer, Publisher, Weeks, Review;
    public readonly string Name;
    public readonly long Sales, Revenue, Marketing;

    public GameSales(int id, string name, int developer, int publisher, int weeks,
        long sales, long revenue, long marketing, int review)
    {
        Id = id;
        Name = name;
        Developer = developer;
        Publisher = publisher;
        Weeks = weeks;
        Sales = sales;
        Revenue = revenue;
        Marketing = marketing;
        Review = review;
    }
}

public sealed partial class Context
{
    /// <summary>Market titles only. May run more than once per week. Throws detach this handler.</summary>
    public Action<GameSales> OnSales { get; set; }
}

public sealed partial class Runtime
{
    bool reportingSales;

    /// <summary>Dispatches cumulative values. Ignores recursive calls and isolates subscribers.</summary>
    public void ReportSales(GameSales item)
    {
        if (reportingSales) return;
        reportingSales = true;
        try
        {
            foreach (var c in contexts)
            {
                try { c.OnSales?.Invoke(item); }
                catch (Exception ex) { c.OnSales = null; Fault(c, "OnSales", ex); }
            }
        }
        finally { reportingSales = false; }
    }
}
