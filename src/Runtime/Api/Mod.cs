using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Mgs.ModApi;

public abstract class Mod
{
    public abstract string Id { get; }
    public virtual IEnumerable<string> Requires => Array.Empty<string>();
    /// <summary>Incompatible mod IDs. Checked in both directions before Load.</summary>
    public virtual IEnumerable<string> Conflicts => Array.Empty<string>();
    /// <summary>Exclusive feature keys. The first successfully registered owner wins.</summary>
    public virtual IEnumerable<string> Exclusive => Array.Empty<string>();
    public abstract void Load(Context context);
    public virtual void Unload() { }
}

public enum Signal { NewGame, GameReleased, Saving, Loaded, Converted, WeekChanged }
public enum Kind { Room, Desk }

public interface ICompany
{
    int Id { get; }
    int Year { get; }
    int Month { get; }
    int Week { get; }
    long Money { get; }
    bool TryPay(int amount, Kind category);
}

public readonly struct Work
{
    public readonly int Employee, Room, Desk;
    public readonly float Motivation;
    public Work(int employee, int room, int desk, float motivation)
    {
        Employee = employee;
        Room = room;
        Desk = desk;
        Motivation = motivation;
    }
}

public readonly struct Notice
{
    public readonly Signal Signal;
    public readonly int Id, Owner;
    public readonly string Name;
    public Notice(Signal signal, int id = 0, string name = "", int owner = -1)
    {
        Signal = signal;
        Id = id;
        Name = name;
        Owner = owner;
    }
}

public sealed class Variant
{
    public string Id { get; }
    public Kind Kind { get; }
    public int BaseType { get; }
    public string Name { get; }
    public int Price { get; }
    public float Productivity { get; }
    public DeskModel Model { get; internal set; }

    internal Variant(string id, Kind kind, int type, string name, int price, float factor)
    {
        if (string.IsNullOrWhiteSpace(name) || price < 0 || !(factor >= 0.1f && factor <= 5f)
            || type < (kind == Kind.Desk ? -1 : 1) || !Enum.IsDefined(typeof(Kind), kind))
            throw new ArgumentException("Invalid variant");
        Id = id;
        Kind = kind;
        BaseType = type;
        Name = name;
        Price = price;
        Productivity = factor;
    }
}

public sealed partial class Context
{
    readonly Runtime runtime;
    readonly string prefix;
    internal string Id { get; }
    internal readonly List<Variant> Types = new();
    internal readonly Dictionary<string, Action<int>> Commands = new();
    internal bool Ready, Closed;
    public Action<string> Log { get; }
    public ICompany Company => runtime.Company;
    public Action<Notice> OnEvent { get; set; }
    public Func<Work, float> WorkFactor { get; set; }
    public Func<int, int, int> ReleaseWeeks { get; set; }

    internal Context(Runtime runtime, string id, Action<string> log)
    {
        this.runtime = runtime;
        Id = Key(id);
        prefix = Id + ":";
        Log = text => log(prefix + " " + text);
    }

    internal static string Key(string value) =>
        Regex.IsMatch(value, @"\A[a-zA-Z0-9._-]{1,96}\z") ? value
            : throw new ArgumentException("Invalid mod or state identifier");

    public void Register(string key, Kind kind, int baseType, string name, int price, float factor)
    {
        var id = prefix + Key(key);
        if (Closed || Types.Exists(x => x.Id == id))
            throw new InvalidOperationException("Registration closed or duplicate variant");
        Types.Add(new Variant(id, kind, baseType, name, price, factor));
    }

    public void RoomAction(string label, Action<int> action)
    {
        if (Closed || string.IsNullOrWhiteSpace(label) || action == null)
            throw new InvalidOperationException("Invalid room command");
        Commands.Add(label, runtime.GuardCommand(this, label, action));
    }

    public string Get(string key, string fallback = "") =>
        runtime.State.TryGetValue(prefix + Key(key), out var value) ? value : fallback;

    public void Set(string key, string value)
    {
        if (!Ready || value == null) throw new InvalidOperationException("Set state during play");
        runtime.State[prefix + Key(key)] = value;
    }
}
