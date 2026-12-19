using System;
using Mgs.Economy;

namespace Competition;

public sealed class Entry
{
    public readonly Listing Game;
    public readonly Platforms Platforms;
    public double Strength, User, Gain, Loss, MaxOverlap;
    public double StudioTrust, Following, PublisherTrust, Pressure;
    internal double CompetitionLoad, Capacity, Threshold, Exposure;
    internal double PeriodPlayers, WeeklyReach, PeriodExposure;
    public double EffectivePressure { get; internal set; }
    public double PressureAt(double demand)
    {
        double p=Pressure;
        if (demand>Threshold) p=Math.Max(p,Exposure*(1-Threshold/demand));
        double protectedDemand=Math.Max(WeeklyReach,.8*Threshold);
        if (demand>protectedDemand)
            p=Math.Max(p,PeriodExposure*(1-protectedDemand/demand));
        return p;
    }
    public int Count, Rank, Movement;
    internal int GenreLinks;
    internal double Core, Desired, Scale, Incoming;
    public Sale Actual;
    public double Net => Gain-Loss;
    public double Forecast => Game.Base+Net;
    public bool CanTrade { get; }
    public Entry(Listing g)
    {
        Game = g;
        Platforms = new Platforms(g);
        CanTrade = Platforms.Total > 0 && Platforms.Remaining > 0 && g.Base > 0 &&
            g.Age < 99 && (!g.SelfPublished || g.Digital || g.Stock > 0);
    }
    public static bool Eligible(in Listing g) =>
        g.Release <= 0 && g.Id >= 0 && g.Genre >= 0 && g.Developer >= 0 && g.Publisher >= 0 &&
        (g.Type & ~(Product.Sequel | Product.SpinOff | Product.Retro | Product.Purchases |
            Product.Subscription)) == 0 && CompetitiveStrength.Price(g) > 0;
}

public readonly struct Rival
{
    public readonly Entry Other;
    public readonly double Flow, Overlap;
    public Rival(Entry other,double flow,double overlap)
    {
        Other = other; Flow = flow; Overlap = overlap;
    }
}
