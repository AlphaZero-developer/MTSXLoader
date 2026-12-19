using System;
using System.Collections.Generic;

namespace Competition;

public sealed class CommercialMarket
{
    public readonly Dictionary<int,double> Reputation = new();
    public readonly Dictionary<int,int> Types = new();
    public readonly Dictionary<int,double> Fans = new();
    static double Unit(double x) => Math.Min(1,Math.Max(0,x));
    static double Track(Entry e) => e.Game.Age < 4 || e.Game.Sold <= 0 ? 0 :
        Unit(e.Game.Sold/Math.Max(1,.05*e.Platforms.Total))*e.Game.Rating*.01;

    internal double Prepare(List<Entry> rows,int year,CompetitionConfig config)
    {
        var track = new Dictionary<int,double>();
        foreach (var e in rows)
        {
            track.TryGetValue(e.Game.Developer,out double past);
            track[e.Game.Developer] = past+Track(e);
        }
        double era = Unit((year-1976)/44d);
        double floor = config.SurgeThreshold*Math.Pow(1.14,44*era);
        foreach (var e in rows)
        {
            int id = e.Game.Developer;
            double prior = Math.Max(0,track[id]-Track(e));
            double record = prior/(1+prior);
            e.StudioTrust = .75*Stars(id)+.25*record;
            e.PublisherTrust = Stars(e.Game.Publisher);
            double reference = 10000*Math.Pow(20,era);
            e.Following = Fans.TryGetValue(id,out double fans)
                ? Unit(fans/(reference+fans)) : .5*(Stars(id)+record);
            // The threshold protects ordinary sales and grows with established reach.
            double trust = e.StudioTrust;
            e.Threshold = floor*(1+3*trust+16*trust*trust*trust+e.Game.Fame);
            // A weekly segment budget, in base demand units. Unknown reach is not zero.
            e.Capacity = e.Platforms.Total <= 4 ? double.PositiveInfinity :
                Math.Min(100000,e.Platforms.Total*(.08-.06*era));
        }
        double early = Math.Min(config.SegmentCap,config.EarlySegmentCap);
        return early+(config.SegmentCap-early)*era;
    }

    double Stars(int id) => Reputation.TryGetValue(id,out double value) ? Unit(value) : .5;

    internal static void Contest(Entry target,Entry peer,double content)
    {
        double gap = target.Core-peer.Core;
        double relevance = Unit(1-gap/.15)*Unit(1+(peer.Game.Rating-target.Game.Rating)/35d);
        if (relevance<=0) return;
        // Project the peer's budget onto shared devices, counting each title once.
        double share = peer.Platforms.Overlap(target.Platforms);
        target.CompetitionLoad += peer.Game.Base*share*content*relevance;
    }

    internal static double GainLimit(Entry e,CompetitionConfig c)
    {
        double limit = e.Game.Base*c.MaxDemandGain;
        double left = e.Platforms.Remaining;
        return left<=0 ? 0 : limit*(left/(left+limit));
    }
}
