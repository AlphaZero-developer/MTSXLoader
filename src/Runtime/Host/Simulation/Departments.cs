using System;
using System.Collections.Generic;
using Mgs.ModApi;

namespace Mgs.Host;

internal sealed partial class Company : IDepartments
{
    public RoomInfo[] Rooms()
    {
        if (!Active || main.arrayRoomScripts == null) return Array.Empty<RoomInfo>();
        var counts = new Dictionary<int, int>();
        var seen = new HashSet<int>();
        if (main.arrayCharactersScripts != null)
            foreach (var e in main.arrayCharactersScripts)
            {
                if (!e || e.mS_ != main || e.roomID < 0 || !seen.Add(e.myID)) continue;
                counts.TryGetValue(e.roomID, out int count);
                counts[e.roomID] = count + 1;
            }
        var result = new List<RoomInfo>();
        seen.Clear();
        foreach (var r in main.arrayRoomScripts)
        {
            if (!r || r.mS_ != main || r.myID < 0 || !seen.Add(r.myID)) continue;
            counts.TryGetValue(r.myID, out int count);
            result.Add(new RoomInfo(r.myID, r.typ, r.taskID, count, r.myName,
                Plugin.Mods.Assigned(Kind.Room, r.myID)?.Id));
        }
        return result.ToArray();
    }

    static bool Matches(Department target, characterScript e) =>
        target.Matches(e.roomID, Plugin.Mods.Assigned(Kind.Room, e.roomID)?.Id);

    bool Eligible(characterScript e, Department target, int job, int below) =>
        e && e.mS_ == main && e.krank == 0 && e.perks != null && e.perks.Length > 0 &&
        (job == -1 || e.beruf == job) && e.s_motivation >= 0 && e.s_motivation < below &&
        Matches(target, e);

    public bool HasWorkers(Department target, int job = -1, int below = 101)
    {
        if (!Active || !target.Valid || job < -1 || below < 1 || below > 101 ||
            main.arrayCharactersScripts == null) return false;
        foreach (var e in main.arrayCharactersScripts)
            if (Eligible(e, target, job, below)) return true;
        return false;
    }

    public int Motivate(Department target, int delta, int job = -1, int below = 101)
    {
        if (delta < -100 || delta > 100 || delta == 0 || !HasWorkers(target, job, below)) return 0;
        var seen = new HashSet<int>();
        int changed = 0;
        foreach (var e in main.arrayCharactersScripts)
        {
            if (!Eligible(e, target, job, below) || !seen.Add(e.myID)) continue;
            float prior = e.s_motivation;
            e.AddMotivation(delta);
            if (prior != e.s_motivation) changed++;
        }
        return changed;
    }

    public BonusReview Review(Department target, int job, int below)
    {
        if (!target.Valid || job < -1 || below < 1 || below > 100 ||
            Snapshot() is not Budget budget || main.arrayCharactersScripts == null) return null;
        return new ReviewData(this, budget, job, below, target);
    }
}
