using System;

namespace Mgs.ModApi;

public readonly struct Rival
{
    public readonly int Id, Owner, Genre, Country, Weeks, DevelopmentSpeed;
    public readonly float Stars, Relation;
    public readonly long Value;
    public readonly bool Developer, Publisher, MobileOnly;
    public Rival(int id, int owner, int genre, int country, int weeks, int developmentSpeed,
        float stars, float relation, long value, bool developer, bool publisher, bool mobileOnly)
    {
        Id = id;
        Owner = owner;
        Genre = genre;
        Country = country;
        Weeks = weeks;
        DevelopmentSpeed = developmentSpeed;
        Stars = stars;
        Relation = relation;
        Value = value;
        Developer = developer;
        Publisher = publisher;
        MobileOnly = mobileOnly;
    }
}

public readonly struct Employee
{
    public readonly int Id, Room, Job, Sick;
    public readonly float Motivation, Design, Programming, Graphics, Sound, Marketing, Testing, Tech, Research;
    public Employee(int id, int room, int job, int sick, float motivation, float design,
        float programming, float graphics, float sound, float marketing, float testing, float tech, float research)
    {
        Id = id;
        Room = room;
        Job = job;
        Sick = sick;
        Motivation = motivation;
        Design = design;
        Programming = programming;
        Graphics = graphics;
        Sound = sound;
        Marketing = marketing;
        Testing = testing;
        Tech = tech;
        Research = research;
    }
}

public readonly struct Release
{
    public readonly int Id, Developer, Publisher, Genre, Topic, Size, Review;
    public readonly string Name;
    public Release(int id, string name, int developer, int publisher, int genre, int topic, int size, int review)
    {
        Id = id;
        Name = name;
        Developer = developer;
        Publisher = publisher;
        Genre = genre;
        Topic = topic;
        Size = size;
        Review = review;
    }
}

public interface IWorld : ICompany
{
    Employee[] Employees();
    Rival[] Rivals();
    bool TryMotivate(Employee expected, float delta);
    bool TryReschedule(Rival expected, int weeks);
}

public sealed partial class Context
{
    public IWorld World => Company as IWorld;
    public Action<Release> OnRelease { get; set; }
    public Func<Rival, int, int> PlanRelease { get; set; }
    internal readonly Timing PlanTime = new();
    internal readonly Timing ReleaseTime = new();
}

public sealed partial class Runtime
{
    public void Publish(Release release)
    {
        foreach (var c in contexts)
        {
            if (c.OnRelease == null) continue;
            long start = Profiling ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            try { c.OnRelease(release); }
            catch (Exception ex) { c.OnRelease = null; Fault(c, "OnRelease", ex); }
            if (Profiling) c.ReleaseTime.Sample(start);
        }
        Notify(new Notice(Signal.GameReleased, release.Id, release.Name, release.Developer));
    }

    public int Plan(Rival rival)
    {
        int weeks = Schedule(rival.Id, rival.Weeks);
        foreach (var c in contexts)
        {
            if (c.PlanRelease == null) continue;
            long start = Profiling ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            try
            {
                int next = c.PlanRelease(rival, weeks);
                if (next < 1 || next > 520) throw new ArgumentOutOfRangeException("weeks");
                weeks = next;
            }
            catch (Exception ex) { c.PlanRelease = null; Fault(c, "PlanRelease", ex); }
            if (Profiling) c.PlanTime.Sample(start);
        }
        return weeks;
    }
}
