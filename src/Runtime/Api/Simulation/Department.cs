using System;
using System.Collections.Generic;

namespace Mgs.ModApi;

public readonly struct Department
{
    public readonly int Room;
    public readonly string Variant;
    public readonly bool Valid;

    Department(int room, string variant)
    {
        Room = room;
        Variant = variant;
        Valid = true;
    }

    public static Department Single(int room) => room >= 0
        ? new Department(room, null) : throw new ArgumentOutOfRangeException(nameof(room));

    public static Department Specialization(string variant)
    {
        var parts = variant?.Split(':');
        if (parts == null || parts.Length != 2) throw new ArgumentException("Expected pack:room");
        Context.Key(parts[0]);
        Context.Key(parts[1]);
        return new Department(-1, variant);
    }

    public bool Matches(int room, string variant) => Valid && room >= 0 &&
        (Variant == null ? Room == room : Variant == variant);
}

public readonly struct RoomInfo
{
    public readonly int Id, Type, Task, Employees;
    public readonly string Name, Variant;
    public RoomInfo(int id, int type, int task, int employees, string name, string variant)
    {
        Id = id;
        Type = type;
        Task = task;
        Employees = employees;
        Name = name;
        Variant = variant;
    }
}

public interface IDepartments
{
    RoomInfo[] Rooms();
    bool HasWorkers(Department target, int job = -1, int below = 101);
    int Motivate(Department target, int delta, int job = -1, int below = 101);
    BonusReview Review(Department target, int job, int below);
}

public sealed partial class Context
{
    public IDepartments Departments => Company as IDepartments;
    public Variant AssignedRoom(int room) => runtime.Assigned(Kind.Room, room);
}

internal sealed partial class EventEngine
{
    readonly Dictionary<string, int> boosts = new(StringComparer.Ordinal);

    bool HasTarget(State s) => !s.Target.Valid ||
        c.Departments?.HasWorkers(s.Target, s.Rule.Job, s.Rule.Below) == true;

    bool ApplyDepartment(State s)
    {
        var r = s.Rule;
        if (r.Action == "Productivity") return HasTarget(s);
        return c.Departments?.Motivate(s.Target, r.Amount, r.Job, r.Below) > 0;
    }

    void AddBoost(State s)
    {
        if (!s.Target.Valid) { percent += s.Rule.Amount; return; }
        boosts.TryGetValue(s.Target.Variant, out int current);
        boosts[s.Target.Variant] = current + s.Rule.Amount;
    }

    float Productivity(Work work)
    {
        int value = percent;
        if (boosts.Count != 0 && c.AssignedRoom(work.Room) is Variant room
            && boosts.TryGetValue(room.Id, out int extra)) value += extra;
        return Math.Max(10, Math.Min(500, value)) / 100f;
    }
}
