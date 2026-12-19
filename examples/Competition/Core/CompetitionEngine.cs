using System;
using System.Collections.Generic;
using Mgs.Economy;

namespace Competition;

public sealed class CompetitionEngine
{
    readonly CompetitionConfig config;
    readonly Dictionary<long,List<int>> index = new();
    readonly Stack<List<int>> pool = new();
    readonly List<Edge[]> blocks = new();
    int[] seen = Array.Empty<int>();
    int used;
    double intensity;
    public long Pairs { get; private set; }
    public readonly List<Entry> Rows = new();
    public readonly Dictionary<int,Entry> ById = new();
    struct Edge { public ushort From, To; public float Amount; }
    struct Cohort { public double Review, Price; public int Samples, Count; }
    public CompetitionEngine(CompetitionConfig config) => this.config = config;
    public void Clear()
    {
        Rows.Clear(); ById.Clear();
        foreach (var list in index.Values) { list.Clear(); pool.Push(list); }
        index.Clear();
        used = 0; Pairs = 0;
    }

    public void Compute(Market market, MarketPlan draft = null,
        CommercialMarket companies = null)
    {
        Clear();
        if (!config.Enabled || market.Multiplayer) return;
        intensity = config.CompetitionIntensity *
            (market.Competition == 2 ? 3 : market.Competition == 1 ? 2 : 1);
        for (int i=0;i<market.Games.Count;i++)
        {
            var g = market.Games[i];
            if (!Entry.Eligible(g)) continue;
            if (draft != null) g.Base = draft.Demand(g.Id);
            if (!(g.Base >= 0 && g.Base <= float.MaxValue/2) || !(g.Fame >= 0 && g.Fame <= 1)
                || !(Math.Abs(g.Hype) <= float.MaxValue) || g.Positive < 0 || g.Negative < 0 ||
                g.Sold < 0 || g.Age < 0 || g.Orders < 0 || g.Rating < 0 || g.Rating > 100)
                throw new ArithmeticException("Invalid snapshot " + g.Id);
            var row = new Entry(g);
            ById.Add(g.Id,row);
            Rows.Add(row);
        }
        int n = Rows.Count;
        if (n > ushort.MaxValue) throw new InvalidOperationException("Market too large");
        Rows.Sort((a,b) => a.Game.Id.CompareTo(b.Game.Id));
        companies ??= new CommercialMarket();
        double cap = companies.Prepare(Rows,market.Year,config);
        var cohorts = new Dictionary<long,Cohort>();
        foreach (var e in Rows)
        {
            long key = Bucket(e.Game);
            cohorts.TryGetValue(key,out var c);
            double count = (double)e.Game.Positive + e.Game.Negative;
            if (count > 0) { c.Review += e.Game.Positive/count; c.Samples++; }
            c.Price += CompetitiveStrength.Price(e.Game);
            c.Count++;
            cohorts[key] = c;
        }
        if (seen.Length < n) seen = new int[n];
        else Array.Clear(seen,0,n);
        for (int i=0;i<n;i++)
        {
            var row = Rows[i];
            var c = cohorts[Bucket(row.Game)];
            CompetitiveStrength.Score(row,c.Samples > 0 ? c.Review/c.Samples : .5,c.Price/c.Count,config);
            if (!row.CanTrade) continue;
            for (int k=0;k<4;k++)
            {
                int id = row.Platforms.Id(k);
                if (id < 0) continue;
                Join(id,row.Game.Genre,i);
                if (row.Game.Subgenre >= 0 && row.Game.Subgenre != row.Game.Genre)
                    Join(id,row.Game.Subgenre,i);
            }
        }
        Settle(cap,companies,market.Year+((market.Month-1)*4+market.Week-1)/48d);
    }
    static long Bucket(in Listing g) => ((long)g.Genre<<2) |
        (g.SelfPublished && g.Digital && (!g.Retail || g.Stock <= 0) ? 1L : 0L);

    void Join(int platform,int genre,int i)
    {
        long key = ((long)platform<<32) | (uint)genre;
        if (!index.TryGetValue(key,out var list))
            index.Add(key,list = pool.Count > 0 ? pool.Pop() : new List<int>());
        foreach (int j in list)
        {
            if (seen[j] == i+1) continue;
            seen[j] = i+1;
            Pairs++;
            var a = Rows[i]; var b = Rows[j];
            bool forward = a.Strength < b.Strength;
            var donor = forward ? a : b;
            var receiver = forward ? b : a;
            float amount = Desired(donor,receiver,out double overlap,out double content);
            if (overlap <= 0) continue;
            CommercialMarket.Contest(a,b,content);
            CommercialMarket.Contest(b,a,content);
            a.Count++; b.Count++;
            a.GenreLinks++;
            if (a.Game.Genre != b.Game.Genre) b.GenreLinks++;
            a.MaxOverlap = Math.Max(a.MaxOverlap,overlap);
            b.MaxOverlap = Math.Max(b.MaxOverlap,overlap);
            if (amount <= 0) continue;
            donor.Desired += amount;
            int block = used >> 12;
            if (block >= 4096) throw new InvalidOperationException("Transfer memory limit");
            if (block == blocks.Count) blocks.Add(new Edge[4096]);
            blocks[block][used++ & 4095] = new Edge { From = (ushort)(forward ? i : j),
                To = (ushort)(forward ? j : i), Amount = amount };
        }
        list.Add(i);
    }

    float Desired(Entry donor,Entry receiver,out double overlap,out double content)
    {
        content = AudienceOverlap.Content(donor.Game,receiver.Game,config);
        overlap = donor.Platforms.Overlap(receiver.Platforms)*content;
        if (overlap < config.MinimumAudienceOverlap) overlap = 0;
        if (receiver.Core <= donor.Core) return 0;
        return (float)(donor.Game.Base*(intensity*overlap*(receiver.Strength-donor.Strength)));
    }

    void Settle(double cap,CommercialMarket companies,double year)
    {
        foreach (var e in Rows) e.Scale = e.Desired <= 0 ? 1 :
            Math.Min(1,e.Game.Base*config.MaxDemandLoss/e.Desired);
        for (int i=0;i<used;i++)
        {
            var edge = blocks[i>>12][i&4095];
            Rows[edge.To].Incoming += edge.Amount*Rows[edge.From].Scale;
        }
        foreach (var e in Rows)
        {
            double load = e.CompetitionLoad*intensity*4;
            PeriodAudience.Prepare(e,companies,config,year,load);
            e.Pressure = cap*(load/(e.Capacity+load));
            e.EffectivePressure = e.Pressure;
            e.Exposure = double.IsInfinity(e.Capacity) ? 0 :
                config.SurgeCap*load/(load+10000);
            double limit = CommercialMarket.GainLimit(e,config);
            e.Incoming = e.Incoming <= 0 ? 1 : Math.Min(1,limit/e.Incoming);
        }
        for (int i=0;i<used;i++)
        {
            var edge = blocks[i>>12][i&4095];
            var donor = Rows[edge.From]; var receiver = Rows[edge.To];
            double transfer = edge.Amount*donor.Scale*receiver.Incoming;
            receiver.Gain += transfer; donor.Loss += transfer;
        }
        if (blocks.Count > Math.Max(16,(used>>12)+2))
            blocks.RemoveRange(16,blocks.Count-16);
    }

    public List<Rival> Rivals(Entry focus)
    {
        var result = new List<Rival>();
        if (!focus.CanTrade) return result;
        foreach (var other in Rows)
        {
            if (other == focus || !other.CanTrade) continue;
            bool lost = focus.Strength < other.Strength;
            var donor = lost ? focus : other;
            var receiver = lost ? other : focus;
            var amount = Desired(donor,receiver,out var overlap,out _);
            if (overlap > 0) result.Add(new Rival(other,(lost ? -1 : 1)*
                amount*donor.Scale*receiver.Incoming,overlap));
        }
        return result;
    }
}
