using System;
using System.Collections.Generic;
using System.Globalization;
using Mgs.Content;

namespace Mgs.ModApi;

public enum ProjectKind
{
    Sequel = 0, Remaster = 1, Addon = 2, OnlineAddon = 3, Budget = 4, Bundle = 5,
    Original = 6, Spinoff = 7, GameOfTheYear = 8, MobilePort = 9, ArcadePort = 10, DesktopPort = 11, AddonBundle = 12
}

public sealed partial class AgentLeague
{
    readonly ContentPack.AgentSpec config;
    readonly AgentBrain brain = new();
    readonly AgentProjects projects = new();
    readonly Dictionary<int, AgentMemory> studios = new();
    Context context;
    const int Market = -1;
    public int Capacity => config.Memory;
    public int Cap => config.Cap;
    public int Count => studios.Count - (studios.ContainsKey(Market) ? 1 : 0);

    internal AgentLeague(ContentPack.AgentSpec spec) => config = spec;
    public static AgentLeague Load(string path) =>
        new(ContentPack.Read(path).Agents ?? throw new ArgumentException("Expected Agents"));

    static string Key(int id) => "company." + id.ToString(CultureInfo.InvariantCulture);
    AgentMemory Memory(int id)
    {
        if (id < Market || id >= 100000) throw new ArgumentOutOfRangeException(nameof(id));
        if (studios.TryGetValue(id, out var m)) return m;
        m = new AgentMemory(config, id);
        if (context != null && !m.Restore(context.Get(Key(id)))) context.Log("AGENT_MEMORY_INVALID id=" + id);
        studios.Add(id, m);
        return m;
    }

    public static AgentResult[] ReadHistory(string packPath, string save, int studio)
    {
        var pack = ContentPack.Read(packPath);
        var league = new AgentLeague(pack.Agents ?? throw new ArgumentException("Expected Agents"));
        var data = Sidecar.Read(save, out _);
        if (data.TryGetValue(pack.Id + ":" + Key(studio), out string raw) && !league.Memory(studio).Restore(raw))
            throw new System.IO.InvalidDataException("Invalid agent memory");
        return league.History(studio);
    }

    public int Attempts(int studio) => Memory(studio).Attempts;
    public float Forecast(int studio, int genre, int topic = -1) => Memory(studio).Predict(genre, topic);
    public AgentTraits Traits(int studio) => Memory(studio).Traits;
    public AgentResult[] History(int studio)
    {
        var m = Memory(studio);
        var results = new AgentResult[m.Count];
        Array.Copy(m.Games, results, m.Count);
        return results;
    }

    bool Eligible(int id) => id >= 0 && id < 100000 && id != context?.Company?.Id;
    bool Eligible(Rival r) => Eligible(r.Id) && r.Developer && r.Owner == -1;

    public void Observe(Release release)
    {
        var item = new AgentResult(release.Id, release.Genre, release.Topic, release.Review);
        if (!item.Valid) return;
        Memory(Market).Remember(item);
        if (Eligible(release.Developer)) Memory(release.Developer).Remember(item);
        if (release.Publisher != release.Developer && Eligible(release.Publisher))
            Memory(release.Publisher).Remember(item);
    }

    public void Sales(int developer, int publisher, AgentResult result)
    {
        if (result.Week <= 0 || !result.Valid) return;
        Memory(Market).Remember(result);
        if (Eligible(developer)) Memory(developer).Remember(result);
        if (publisher != developer && Eligible(publisher)) Memory(publisher).Remember(result);
    }

    internal void Attach(Context c)
    {
        context = c;
        c.League = this;
        c.OnEvent += e =>
        {
            if (e.Signal == Signal.NewGame || e.Signal == Signal.Loaded) studios.Clear();
            if (e.Signal != Signal.Saving) return;
            foreach (var pair in studios)
                if (pair.Value.Dirty)
                {
                    c.Set(Key(pair.Key), pair.Value.Encode());
                    pair.Value.Dirty = false;
                }
        };
        c.OnRelease = Observe;
        c.PlanRelease = Schedule;
        c.ChooseGenre = Genre;
        c.ChoosePlatform = Platform;
        c.PlanProduction = Production;
        c.SetPrice = Price;
    }

    public int Schedule(Rival npc, int current)
    {
        if (!Eligible(npc)) return current;
        var y = brain.Think(Memory(npc.Id), npc.Stars);
        int year = context?.Company?.Year ?? 2024;
        int era = Math.Max(10, Math.Min(48, (year - 1976) * 2 + 10));
        return Math.Max(10, (int)Math.Round(era * (.8 + AgentBrain.Unit(y[2]) * 1.25) *
            (1.2 - Math.Min(2, Math.Max(0, npc.DevelopmentSpeed)) * .2)));
    }

    public ProjectKind Project(Rival npc, ProjectKind current)
    {
        if (!Eligible(npc)) return current;
        var m = Memory(npc.Id);
        var y = brain.Think(m, npc.Stars);
        m.Dirty = true;
        m.Attempts = (m.Attempts + 1) % 1000000;
        // A rejected follow-up must not trap a company in endless retries.
        if (m.Count == 0 || m.Attempts % 2 == 0) return ProjectKind.Original;
        return projects.Select(npc, m, y);
    }

    public int Genre(Rival npc, GenreMarket market, int current)
    {
        if (!Eligible(npc)) return current;
        var m = Memory(npc.Id);
        var trend = Memory(Market);
        float best = float.NegativeInfinity;
        for (int i = 0; i < market.Count; i++)
        {
            if (!market.TryGet(i, out var demand, out var supply)) continue;
            bool fresh = true;
            for (int j = 0; j < m.Count; j++) if (m.Games[j].Genre == i) { fresh = false; break; }
            float score = brain.Think(m, npc.Stars, demand, supply, i, i == npc.Genre,
                Math.Max(0, trend.Experience(i)), fresh)[0] + .55f * m.Predict(i);
            if (score > best) { best = score; current = i; }
        }
        return current;
    }
}
