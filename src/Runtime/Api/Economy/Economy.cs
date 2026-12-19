using System;
using System.Collections.Generic;

namespace Mgs.Economy;

/// <summary>Override only required stages. Values are per call, no Unity objects escape.</summary>
public abstract class MarketHandler
{
    public virtual void MarketWeekStarted(Market market) { }
    public virtual void CompetitionCalculating(MarketPlan draft) { }
    public virtual float DemandCalculating(Quote product, float demand) => demand;
    public virtual void DemandCalculated(Quote product, float input, float result) { }
    public virtual void GameSold(Sale result) { }
    public virtual void MarketWeekFinished(Market market) { }
}

public static class Economy
{
    internal sealed class Entry : IDisposable
    {
        internal string Id;
        internal int Order, Errors;
        internal MarketHandler Handler;
        public void Dispose()
        {
            lock (entries)
            {
                entries.Remove(this);
                active = entries.ToArray();
            }
        }
        internal void Fail(Exception error)
        {
            if (++Errors > 4) return;
            try { Log?.Invoke("Economy " + Id + ": " + error.Message); } catch { }
        }
    }

    static readonly List<Entry> entries = new();
    static volatile Entry[] active = Array.Empty<Entry>();
    internal static Action<string> Log;
    internal static bool Active => active.Length != 0;
    public static bool Available { get; internal set; }

    /// <summary>Priority ascending then ordinal key. Duplicate keys throw. Dispose to remove.</summary>
    public static IDisposable Register(string id, int priority, MarketHandler handler)
    {
        if (string.IsNullOrWhiteSpace(id) || handler == null) throw new ArgumentException();
        lock (entries)
        {
            if (entries.Exists(e => e.Id == id)) throw new InvalidOperationException(id);
            var entry = new Entry { Id = id, Order = priority, Handler = handler };
            entries.Add(entry);
            entries.Sort((a,b) => a.Order != b.Order ? a.Order.CompareTo(b.Order)
                : string.CompareOrdinal(a.Id,b.Id));
            active = entries.ToArray();
            return entry;
        }
    }

    internal sealed class Week
    {
        readonly Entry[] frozen = active;
        internal readonly MarketPlan Plan;
        internal Week(Market market)
        {
            Plan = new MarketPlan(market);
            var index = 0;
            foreach (var e in frozen)
            {
                try
                {
                    e.Handler.MarketWeekStarted(market);
                    var next = new MarketPlan(Plan) { Owner = ++index };
                    try { e.Handler.CompetitionCalculating(next); }
                    finally { next.Seal(); }
                    if (!market.Multiplayer) Plan = next;
                }
                catch (Exception ex) { e.Fail(ex); }
            }
        }
        internal float Apply(Quote item, float demand) => Dispatch(frozen, item, demand);
        internal void Sold(Sale sale)
        {
            foreach (var e in frozen)
                try { e.Handler.GameSold(sale); } catch (Exception ex) { e.Fail(ex); }
        }
        internal void Finish()
        {
            foreach (var e in frozen)
                try { e.Handler.MarketWeekFinished(Plan.Snapshot); }
                catch (Exception ex) { e.Fail(ex); }
        }
    }
    internal static float Outside(Quote item, float demand) => Dispatch(active,item,demand);

    static float Dispatch(Entry[] handlers, Quote item, float input)
    {
        float demand = input;
        foreach (var e in handlers)
        {
            try
            {
                float value = e.Handler.DemandCalculating(item, demand);
                if (!(value >= 0 && value <= float.MaxValue)) throw new ArithmeticException();
                demand = value;
            }
            catch (Exception ex) { e.Fail(ex); }
        }
        foreach (var e in handlers)
            try { e.Handler.DemandCalculated(item,input,demand); }
            catch (Exception ex) { e.Fail(ex); }
        return demand;
    }
}
