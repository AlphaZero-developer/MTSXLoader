using System;
using Mgs.Economy;

namespace Competition;

public static class AudienceOverlap
{
    static int Bits(int value)
    {
        int n=0;
        while (value != 0) { n++; value &= value-1; }
        return n;
    }
    static double Match(int a,int b,int x,int y,double main,double second,ref double total)
    {
        if (b == a) b = -1;
        if (y == x) y = -1;
        bool primary = a >= 0 && x >= 0;
        bool secondary = b >= 0 && y >= 0;
        if (primary) total += main;
        if (secondary) total += second;
        if (primary && a == x) return main + (secondary && b == y ? second : 0);
        if ((a >= 0 && a == y) || (x >= 0 && x == b))
        {
            if (!primary) total += main;
            return .6 * main;
        }
        return secondary && b == y ? second : 0;
    }

    public static double Content(in Listing a,in Listing b,CompetitionConfig c)
    {
        double total=0;
        double genre = Match(a.Genre,a.Subgenre,b.Genre,b.Subgenre,
            c.GenreWeight,c.SubgenreWeight,ref total);
        if (genre <= 0) return 0;
        double score = genre + Match(a.Theme,a.Secondary,b.Theme,b.Secondary,
            c.ThemeWeight,c.SecondaryThemeWeight,ref total);
        if ((uint)a.Target < 5 && (uint)b.Target < 5)
        {
            total += c.AudienceWeight;
            score += c.AudienceWeight*c.Matrix[a.Target,b.Target];
        }
        if (a.Languages > 0 && b.Languages > 0)
        {
            total += c.LanguageWeight;
            score += c.LanguageWeight*Bits(a.Languages & b.Languages)/Bits(a.Languages | b.Languages);
        }
        return Math.Min(1,score/total);
    }
}

public readonly struct Platforms
{
    readonly Device a,b,c,d;
    public readonly long Total, Remaining;
    public Platforms(in Listing row)
    {
        a = row.A; b = row.B; c = row.C; d = row.D;
        if (b.Id == a.Id) b = new Device(-1,0,0);
        if (c.Id == a.Id || c.Id == b.Id) c = new Device(-1,0,0);
        if (d.Id == a.Id || d.Id == b.Id || d.Id == c.Id) d = new Device(-1,0,0);
        long units=0, known=0;
        int count=0;
        for (int i=0;i<4;i++)
        {
            var p = i == 0 ? a : i == 1 ? b : i == 2 ? c : d;
            if (p.Id < 0 || p.Active <= 0) continue;
            known += p.Active;
            count++;
        }
        // A missing measurement (-1) is distinct from a measured zero.
        long fallback = count == 0 ? 1 : known/count;
        a = Normalize(a,fallback); b = Normalize(b,fallback);
        c = Normalize(c,fallback); d = Normalize(d,fallback);
        Total = a.Active+b.Active+c.Active+d.Active;
        units = a.Units+b.Units+c.Units+d.Units;
        Remaining = Math.Max(0,units-row.Sold-row.Orders);
    }
    static Device Normalize(Device p,long fallback) => p.Id < 0 || p.Active == 0
        ? new Device(-1,0,0) : new Device(p.Id,p.Active < 0 ? fallback : p.Active,
            p.Units < 0 ? int.MaxValue : p.Units);
    public int Id(int i) => (i == 0 ? a : i == 1 ? b : i == 2 ? c : d).Id;
    bool Has(int id) => id == a.Id || id == b.Id || id == c.Id || id == d.Id;
    public double Overlap(in Platforms other)
    {
        if (Total <= 0) return 0;
        long common = (other.Has(a.Id) ? a.Active : 0) + (other.Has(b.Id) ? b.Active : 0)
            + (other.Has(c.Id) ? c.Active : 0) + (other.Has(d.Id) ? d.Active : 0);
        return (double)common/Total;
    }
}
