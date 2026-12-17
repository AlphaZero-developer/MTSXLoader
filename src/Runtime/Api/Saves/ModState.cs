using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Mgs.ModApi;

public sealed class ModState
{
    readonly string prefix;
    readonly Dictionary<string, string> data;
    internal ModState(string id, Dictionary<string, string> data)
    {
        prefix = id + ":";
        this.data = data;
    }

    public string Get(string key, string fallback = "") =>
        data.TryGetValue(prefix + Context.Key(key), out var value) ? value : fallback;
    public void Set(string key, string value) =>
        data[prefix + Context.Key(key)] = value ?? throw new ArgumentNullException(nameof(value));
    public bool Remove(string key) => data.Remove(prefix + Context.Key(key));

    public void Rename(string oldKey, string newKey)
    {
        string from = prefix + Context.Key(oldKey), to = prefix + Context.Key(newKey);
        if (!data.TryGetValue(from, out var value)) return;
        if (data.ContainsKey(to)) throw new InvalidDataException("Migration target exists");
        data.Add(to, value);
        data.Remove(from);
    }

    public void RenameVariant(string oldKey, string newKey)
    {
        string from = prefix + Context.Key(oldKey), to = prefix + Context.Key(newKey);
        foreach (var key in data.Where(p => p.Key.StartsWith("@", StringComparison.Ordinal)
            && p.Value == from).Select(p => p.Key).ToArray()) data[key] = to;
    }
}

public sealed partial class Context
{
    internal int Schema = 1;
    internal Action<int, ModState> Upgrade;
    internal string[] Needs;
    internal string SchemaKey => "#schema:" + Id;

    public void SaveSchema(int version, Action<int, ModState> upgrade)
    {
        if (Closed || Upgrade != null || version < 2 || version > 1000 || upgrade == null)
            throw new ArgumentException("Expected one save schema 2..1000 during Load");
        Schema = version;
        Upgrade = upgrade;
    }
}

public sealed partial class Runtime
{
    readonly List<Context> registered = new();
    public int ActiveCount => contexts.Count;
    bool unreadable;

    void Activate(Context c)
    {
        c.Ready = true;
        contexts.Add(c);
        foreach (var v in c.Types) types.Add(v.Id, v);
    }

    void BeginSession()
    {
        lastWeek = -1;
        unreadable = false;
        foreach (var c in registered) c.Ready = false;
        contexts.Clear();
        types.Clear();
        assigned.Clear();
        State.Clear();
        ResetTasks();
    }

    void Migrate(Context c)
    {
        int from = 1;
        if (State.TryGetValue(c.SchemaKey, out var raw) &&
            (!int.TryParse(raw, out from) || from < 1 || from > c.Schema))
            throw new InvalidDataException("Invalid or newer schema");
        if (raw == null && c.Schema > 1 && !State.Any(p =>
            p.Key.StartsWith(c.Id + ":", StringComparison.Ordinal) ||
            (p.Key.StartsWith("@", StringComparison.Ordinal) && p.Value.StartsWith(c.Id + ":", StringComparison.Ordinal))))
            from = c.Schema;
        if (from != c.Schema)
        {
            var next = new Dictionary<string, string>(State);
            var view = new ModState(c.Id, next);
            for (int step = from; step < c.Schema; step++) c.Upgrade(step, view);
            State = new Dictionary<string, string>(next);
            log($"MIGRATED mod={c.Id} from={from} to={c.Schema}");
        }
        State[c.SchemaKey] = c.Schema.ToString();
    }

    public void Start()
    {
        BeginSession();
        foreach (var c in registered) Activate(c);
        Notify(new Notice(Signal.NewGame));
    }

    public void Save(string file, int slot)
    {
        if (unreadable) throw new InvalidDataException("Cannot overwrite unreadable mod state");
        Notify(new Notice(Signal.Saving, slot));
        foreach (var c in contexts) State[c.SchemaKey] = c.Schema.ToString();
        Sidecar.Write(file, State);
    }

    public void Load(string file, int slot)
    {
        BeginSession();
        try
        {
            State = Sidecar.Read(file, out var source);
            if (source.EndsWith(".bak", StringComparison.Ordinal))
                log($"RECOVERED slot={slot} backup matched");
        }
        catch
        {
            unreadable = true;
            log($"LOAD_ERROR slot={slot} mod state unavailable");
            throw;
        }
        var active = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in registered)
        {
            try
            {
                if (!c.Needs.All(active.Contains)) throw new InvalidOperationException("Dependency unavailable");
                Migrate(c);
                Activate(c);
                active.Add(c.Id);
            }
            catch (Exception ex)
            {
                Errors++;
                string reason = !c.Needs.All(active.Contains) ? "dependency" :
                    State.TryGetValue(c.SchemaKey, out var saved) && int.TryParse(saved, out int newer)
                    && newer > c.Schema ? "newer_schema" : "migration";
                log($"SUSPENDED mod={c.Id} slot={slot} schema={c.Schema} reason={reason} error={ex.GetType().Name}");
            }
        }
        Reindex();
        Notify(new Notice(Signal.Loaded, slot));
    }
}
