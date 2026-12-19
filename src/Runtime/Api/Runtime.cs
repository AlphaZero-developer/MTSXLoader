using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Mgs.ModApi;

public sealed partial class Runtime : IDisposable
{
    readonly Action<string> log;
    readonly Dictionary<string, Mod> instances = new(StringComparer.OrdinalIgnoreCase);
    readonly List<Context> contexts = new();
    readonly Dictionary<string, Variant> types = new();
    internal Dictionary<string, string> State = new();
    public IEnumerable<Variant> Variants => types.Values;
    public int Count => registered.Count;
    public ICompany Company { get; set; }

    public Runtime(Action<string> log) => this.log = log;

    public bool Try(Action action)
    {
        try { action(); return true; }
        catch (Exception ex)
        {
            Errors++;
            log($"FAULT error={ex.GetType().Name} at={ex.TargetSite?.Name}");
            return false;
        }
    }

    public void Register(Mod mod)
    {
        string id = Context.Key(mod.Id);
        if (instances.ContainsKey(id)) throw new InvalidOperationException("Duplicate mod " + id);
        var needs = mod.Requires.ToArray();
        foreach (var need in needs)
            if (!instances.ContainsKey(need)) throw new InvalidOperationException("Missing " + need);
        var c = new Context(this, id, log);
        CheckClaims(mod, c);
        try
        {
            mod.Load(c);
            if (c.League != null && registered.Any(x => x.League != null))
                throw new InvalidOperationException("Only one Agents pack can control the simulation");
        }
        catch { Try(mod.Unload); throw; }
        c.Closed = true;
        c.Needs = needs;
        instances.Add(id, mod);
        registered.Add(c);
        Activate(c);
        Reindex();
        log("Loaded " + id);
    }

    public void Notify(Notice e)
    {
        foreach (var c in contexts)
            if (c.OnEvent != null)
            {
                long start = Profiling ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
                try { c.OnEvent(e); }
                catch (Exception ex) { c.OnEvent = null; Fault(c, "OnEvent", ex); }
                if (Profiling) c.EventTime.Sample(start);
            }
    }

    public IEnumerable<KeyValuePair<string, Action<int>>> Actions =>
        contexts.SelectMany(c => c.Commands);

    static string Slot(Kind kind, int id) => "@" + kind + id;
    readonly Dictionary<(Kind, int), Variant> assigned = new();

    void Reindex()
    {
        assigned.Clear();
        foreach (var pair in State)
        {
            if (!pair.Key.StartsWith("@", StringComparison.Ordinal) ||
                !types.TryGetValue(pair.Value, out var variant)) continue;
            var prefix = "@" + variant.Kind;
            if (pair.Key.StartsWith(prefix, StringComparison.Ordinal) &&
                int.TryParse(pair.Key.Substring(prefix.Length), out int id))
                assigned[(variant.Kind, id)] = variant;
        }
    }
    public Variant Assigned(Kind kind, int id) =>
        id >= 0 && assigned.TryGetValue((kind, id), out var value) ? value : null;

    public bool Convert(string key, int id, int baseType, Func<int, bool> purchase)
    {
        var v = types[key];
        if (id < 0 || (v.BaseType != -1 && v.BaseType != baseType) ||
            Assigned(v.Kind, id) == v || !purchase(v.Price)) return false;
        State[Slot(v.Kind, id)] = v.Id;
        assigned[(v.Kind, id)] = v;
        Notify(new Notice(Signal.Converted, id, key));
        return true;
    }

    public float Speed(Work w, float speed)
    {
        float factor = Assigned(Kind.Room, w.Room)?.Productivity ?? 1;
        factor *= Assigned(Kind.Desk, w.Desk)?.Productivity ?? 1;
        foreach (var c in contexts)
        {
            if (c.WorkFactor == null) continue;
            long start = Profiling ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            try
            {
                float f = c.WorkFactor(w);
                if (!(f >= 0.1f && f <= 5)) throw new ArgumentOutOfRangeException("factor");
                factor *= f;
            }
            catch (Exception ex) { c.WorkFactor = null; Fault(c, "WorkFactor", ex); }
            if (Profiling) c.WorkTime.Sample(start);
        }
        return speed * Math.Min(10f, Math.Max(.05f, factor));
    }

    public int Schedule(int publisher, int weeks)
    {
        foreach (var c in contexts)
            if (c.ReleaseWeeks != null)
            {
                long start = Profiling ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
                try
                {
                    var n = c.ReleaseWeeks(publisher, weeks);
                    if (n < 1 || n > 520) throw new ArgumentOutOfRangeException("weeks");
                    weeks = n;
                }
                catch (Exception ex) { c.ReleaseWeeks = null; Fault(c, "ReleaseWeeks", ex); }
                if (Profiling) c.ScheduleTime.Sample(start);
            }
        return weeks;
    }

    int lastWeek = -1;
    public void Tick()
    {
        Pump();
        if (Company == null) return;
        int key = Company.Year * 10000 + Company.Month * 100 + Company.Week;
        bool changed = lastWeek != -1 && lastWeek != key;
        lastWeek = key;
        if (!changed) return;
        ReportStudio();
        Notify(new Notice(Signal.WeekChanged, key));
    }

    public void Dispose()
    {
        foreach (var c in registered) c.Ready = false;
        if (Profiling) ReportPerformance();
        foreach (var mod in instances.Values.Reverse()) Try(mod.Unload);
        instances.Clear();
        registered.Clear();
        Models.Clear();
        Planners.Clear();
        ProductionModels.Clear();
        StopRecording();
        contexts.Clear();
        types.Clear();
        State.Clear();
        assigned.Clear();
        ResetTasks();
    }
}
