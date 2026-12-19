using System;
using System.Collections.Generic;
using System.Linq;

namespace Mgs.ModApi;

/// <summary>Detached single-player data. IDs and calendar values are the game's original values.</summary>
public sealed class StudioSnapshot
{
    public int CompanyId { get; }
    public (int Year, int Month, int Week) Date { get; }
    public (int Genre, int Topic, int WeakGenre, int WeakTopic, int Weeks) Trends { get; }
    public (int Id, int Weeks) GlobalEvent { get; }
    public IReadOnlyList<(int Id, int Type, string Name, int TaskId)> Rooms { get; }
    public IReadOnlyList<(int Id, string Name, int Owner, int Revenue, float Share)> Engines { get; }
    public IReadOnlyList<(int Id, string Name, int Owner, int Units, float Share, long Revenue)>
        Platforms { get; }
    public IReadOnlyList<GameSales> Games { get; }

    /// <summary>Copies all sequences. Null inputs throw ArgumentNullException.</summary>
    public StudioSnapshot(int companyId, (int, int, int) date, (int, int, int, int, int) trends,
        (int, int) globalEvent, IEnumerable<(int, int, string, int)> rooms,
        IEnumerable<(int, string, int, int, float)> engines,
        IEnumerable<(int, string, int, int, float, long)> platforms,
        IEnumerable<GameSales> games)
    {
        CompanyId = companyId;
        Date = date;
        Trends = trends;
        GlobalEvent = globalEvent;
        Rooms = Array.AsReadOnly(rooms.ToArray());
        Engines = Array.AsReadOnly(engines.ToArray());
        Platforms = Array.AsReadOnly(platforms.ToArray());
        Games = Array.AsReadOnly(games.ToArray());
    }
}

/// <summary>Optional company capability. Capture on the game thread only.</summary>
public interface IStudio
{
    /// <summary>Returns null outside the active solo office.</summary>
    StudioSnapshot Capture();
}

public sealed partial class Context
{
    /// <summary>One read per access. Returns null when the host has no active office.</summary>
    public StudioSnapshot CaptureStudio() => (Company as IStudio)?.Capture();

    /// <summary>Called once per observed week change. A thrown exception detaches this callback.</summary>
    public Action<StudioSnapshot> OnStudioWeek { get; set; }
}

public sealed partial class Runtime
{
    void ReportStudio()
    {
        if (!(Company is IStudio source) || !contexts.Exists(c => c.OnStudioWeek != null)) return;
        StudioSnapshot snapshot;
        try { snapshot = source.Capture(); }
        catch (Exception ex)
        {
            Errors++;
            log("FAULT studio=" + ex.GetType().Name);
            return;
        }
        if (snapshot == null) return;
        foreach (var c in contexts)
        {
            try { c.OnStudioWeek?.Invoke(snapshot); }
            catch (Exception ex) { c.OnStudioWeek = null; Fault(c, "OnStudioWeek", ex); }
        }
    }
}
