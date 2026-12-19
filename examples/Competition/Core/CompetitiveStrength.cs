using System;
using Mgs.Economy;

namespace Competition;

public static class CompetitiveStrength
{
    public static int Price(in Listing row) =>
        row.SelfPublished && row.Digital && (!row.Retail || row.Stock <= 0)
            ? row.DigitalPrice : row.Price;

    public static double Reviews(in Listing row,double prior,double m)
    {
        double count = (double)row.Positive + row.Negative;
        return count == 0 ? prior : (row.Positive + prior*m)/(count+m);
    }

    internal static void Score(Entry e,double prior,double reference,CompetitionConfig c)
    {
        ref readonly var g = ref e.Game;
        double price = Price(g);
        e.User = Reviews(g,prior,c.ReviewPriorWeight);
        double value = price <= 0 ? .5 : reference/(price+reference);
        double rating = g.Rating*.01;
        if (c.ReviewExponent != 1) rating = Math.Pow(rating,c.ReviewExponent);
        double weight = c.ReviewWeight+c.UserReviewWeight+c.PriceWeight+
            c.FreshnessWeight+c.IpWeight+c.HistoryWeight+c.HypeWeight+
            c.StudioWeight+c.FanWeight+c.PublisherWeight;
        double history = c.HistoryWeight > 0 ? Math.Min(1,Math.Max(0,g.Previous)/
            Math.Max(1d,e.Platforms.Total*.01)) : 0;
        e.Core = (rating*c.ReviewWeight+e.User*c.UserReviewWeight+value*c.PriceWeight+
            c.FreshnessWeight/(1+g.Age/c.FreshnessHalfLife)+g.Fame*c.IpWeight+
            history*c.HistoryWeight+e.StudioTrust*c.StudioWeight+
            e.Following*c.FanWeight+e.PublisherTrust*c.PublisherWeight)/weight;
        e.Strength = e.Core + Math.Max(0, Math.Min(100,g.Hype))*.01*c.HypeWeight/weight;
    }
}
