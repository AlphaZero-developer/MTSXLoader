using System;
using System.Collections.Generic;

namespace Mgs.Economy;

// A private draft for one handler. Changes become visible only after a successful return.
public sealed class MarketPlan
{
    public Market Snapshot { get; }
    readonly Dictionary<int, float> values;
    internal readonly Dictionary<int, int> Groups;
    bool closed;
    internal MarketPlan(Market market)
    {
        Snapshot = market;
        values = new Dictionary<int, float>();
        Groups = new Dictionary<int, int>();
        foreach (var row in market.Games) values.Add(row.Id, row.Base);
        closed = true;
    }
    internal MarketPlan(MarketPlan prior)
    {
        Snapshot = prior.Snapshot;
        values = new Dictionary<int, float>(prior.values);
        Groups = new Dictionary<int, int>(prior.Groups);
    }
    internal void Seal() => closed = true;
    public float Demand(int id) => values[id];
    public void SetDemand(int id, float value)
    {
        if (closed || !values.ContainsKey(id)) throw new InvalidOperationException("Invalid draft");
        if (!(value >= 0 && value <= float.MaxValue)) throw new ArgumentOutOfRangeException();
        values[id] = value;
    }
    // Products claimed by one handler replace only their mutual vanilla pressure.
    public void ReplaceMutualPressure(int id)
    {
        if (closed || !values.ContainsKey(id) || Groups.ContainsKey(id))
            throw new InvalidOperationException("Pressure group conflict");
        Groups.Add(id, Owner);
    }
    internal int Owner;
    internal bool Replaces(int a, int b) => Groups.TryGetValue(a, out var group)
        && Groups.TryGetValue(b, out var other) && group == other;
}
