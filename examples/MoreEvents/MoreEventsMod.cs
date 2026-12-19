using System;
using System.Linq;
using Mgs.ModApi;

namespace MoreEvents;

public sealed partial class MoreEventsMod : Mod
{
    public override string Id => "mgs.more-events";
    Context api;
    uint seed;
    ulong seen;
    int wait, protection, weeks, percent, person, room, last;
    mainScript game;
    characterScript[] team;
    publisherScript[] rivals;
    gameScript[] projects;

    public override void Load(Context context)
    {
        api = context;
        api.OnEvent = Receive;
        api.WorkFactor = Factor;
    }

    public override void Unload()
    {
        api.OnEvent = null;
        api.WorkFactor = null;
        Clear();
    }

    float Factor(Work work) =>
        weeks > 0 && (person < 0 || person == work.Employee) && (room < 0 || room == work.Room)
            ? 1f + percent / 100f : 1f;

    void Receive(Notice notice)
    {
        switch (notice.Signal)
        {
            case Signal.NewGame:
            case Signal.Loaded:
                seed = (uint)Guid.NewGuid().GetHashCode() | 1;
                wait = 12;
                protection = 36;
                weeks = 0;
                last = -1;
                seen = 0;
                if (notice.Signal == Signal.Loaded) Restore(api.Get("calendar"));
                break;
            case Signal.Saving:
                api.Set("calendar", string.Join(",", seed, seen, wait, protection,
                    weeks, percent, person, room, last));
                break;
            case Signal.WeekChanged:
                var main = UnityEngine.Object.FindObjectOfType<mainScript>();
                if (main && main.officeLoaded && !main.multiplayer && !main.settings_sandbox
                    && main.settings_randomEvents != 2 && main.myID == api.Company?.Id)
                    Advance(main);
                break;
        }
    }

    void Restore(string text)
    {
        var p = text.Split(',');
        if (p.Length != 9 || !uint.TryParse(p[0], out var rng) || rng == 0
            || !ulong.TryParse(p[1], out var mask)) return;
        var a = new int[7];
        for (int i = 0; i < a.Length; i++)
            if (!int.TryParse(p[i + 2], out a[i])) return;
        if (a[0] < 1 || a[0] > 12 || a[1] < 0 || a[1] > 52 || a[2] < 0 || a[2] > 5
            || a[3] < -80 || a[3] > 50) return;
        seed = rng;
        seen = mask;
        (wait, protection, weeks, percent, person, room, last) =
            (a[0], a[1], a[2], a[3], a[4], a[5], a[6]);
    }

    int Roll(int count)
    {
        seed ^= seed << 13;
        seed ^= seed >> 17;
        seed ^= seed << 5;
        return (int)(seed % count);
    }

    T Pick<T>(T[] items) where T : class => items.Length == 0 ? null : items[Roll(items.Length)];

    void Prepare(mainScript main)
    {
        game = main;
        team = (main.arrayCharactersScripts ?? Array.Empty<characterScript>())
            .Where(c => c && c.mS_ == main && c.perks?.Length > 10 && !c.perks[0]
                && !c.picked && !c.hided && c.krank <= 0).ToArray();
        rivals = (main.arrayPublisherScripts ?? Array.Empty<publisherScript>())
            .Where(p => p && p.mS_ == main && p.myID != main.myID && p.isUnlocked && !p.isPlayer
                && p.ownerID == -1 && !p.tf_geschlossen && p.developer).ToArray();
        projects = (main.games_.arrayGamesScripts ?? Array.Empty<gameScript>())
            .Where(g => g && g.developerID == main.myID && g.inDevelopment).ToArray();
    }

    void Clear()
    {
        game = null;
        team = null;
        rivals = null;
        projects = null;
    }

    void Advance(mainScript main)
    {
        if (weeks > 0) weeks--;
        if (protection > 0) protection--;
        if (--wait > 0) return;
        wait = 1;
        try
        {
            Prepare(main);
            var ids = Enumerable.Range(0, 50).OrderBy(_ => Roll(int.MaxValue)).ToArray();
            foreach (int id in ids.OrderBy(i => (seen >> i) & 1))
            {
                if (id == last) continue;
                string message = Apply(id);
                if (message == null) continue;
                if ((seen & (1UL << id)) != 0) seen = 0;
                seen |= 1UL << id;
                last = id;
                wait = 6 + Roll(5);
                api.Log($"#{id + 1} {message}");
                main.guiMain_.CreateTopNewsInfo(message);
                return;
            }
        }
        finally { Clear(); }
    }

    string Apply(int id) => id < 10 ? Staff(id) : id < 20 ? Office(id) :
        id < 30 ? Project(id) : id < 40 ? Market(id) : Accounts(id);
}
