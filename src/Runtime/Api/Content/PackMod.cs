using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mgs.Content;

namespace Mgs.ModApi;

internal sealed class PackMod : Mod
{
    readonly ContentPack pack;
    internal PackMod(ContentPack pack) => this.pack = pack;
    public override string Id => pack.Id;
    public override IEnumerable<string> Requires => pack.Needs;

    public override void Load(Context c)
    {
        if (pack.Schema > 1)
            c.SaveSchema(pack.Schema, (step, state) =>
            {
                foreach (var change in pack.Changes)
                {
                    if (change.Step != step) continue;
                    if (change.Kind == "Variant") state.RenameVariant(change.Old, change.New);
                    else
                    {
                        state.Rename("event." + change.Old, "event." + change.New);
                        if (change.Old != "skip" && state.Get("planner.next") == change.Old)
                            state.Set("planner.next", change.New);
                    }
                }
            });
        foreach (var v in pack.Variants)
            c.Register(v.Key, v.Room ? Kind.Room : Kind.Desk, v.Type, v.Name, v.Price, v.Factor);
        foreach (var pair in pack.Models)
        {
            var m = pair.Value;
            c.AttachModel(pair.Key, new DeskModel(m.Mesh, m.Replace, m.Scale, m.X, m.Y, m.Z, m.Yaw));
        }
        foreach (var game in pack.Games) c.NpcGame(game.Title, game.Genre);
        if (pack.Pace.Count != 0)
            c.PlanRelease = (rival, weeks) => pack.Pace.TryGetValue(rival.Genre, out int delta)
                ? Math.Max(1, Math.Min(520, weeks + delta)) : weeks;
        if (pack.Events.Count != 0) _ = new EventEngine(c, pack);
        if (pack.Strategies.Count != 0) StrategyRunner.Attach(c, pack);
        if (pack.Agents != null) new AgentLeague(pack.Agents).Attach(c);
        if (pack.Production != null) new ProductionPolicy(pack.Production).Attach(c);
        if (pack.Platforms != null) new PlatformPolicy(pack.Platforms).Attach(c);
        if (pack.Pricing != null) new PricingPolicy(pack.Pricing).Attach(c);
        if (pack.Market != null) new GenrePolicy(pack.Market).Attach(c);
        if (pack.Coach != null) new CoachPolicy(pack.Coach).Attach(c);
    }
}

public sealed partial class Context
{
    internal readonly Dictionary<string, int> Titles = new(StringComparer.OrdinalIgnoreCase);

    public void NpcGame(string title, int genre)
    {
        if (Closed) throw new InvalidOperationException("Registration closed");
        if (!ContentPack.ValidName(title) || genre < 0 || genre > 65535)
            throw new ArgumentException("Invalid title or genre");
        Titles.Add(title, genre);
    }
}

public sealed partial class Runtime
{
    public int MergeGames(ref string[] games, ref bool[] used, int genreCount)
    {
        if (!contexts.Any(c => c.Titles.Count > 0)) return 0;
        if (games == null || used == null || (used.Length != 0 && games.Length != used.Length)
            || genreCount <= 0) throw new InvalidDataException("Invalid NPC catalogs");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in games)
        {
            if (line == null) continue;
            int i = line.IndexOf('<');
            seen.Add((i < 0 ? line : line.Substring(0, i)).Trim());
        }
        var extra = new List<string>();
        foreach (var c in contexts)
            foreach (var pair in c.Titles)
            {
                if (pair.Value >= genreCount)
                {
                    Errors++;
                    log($"REJECT mod={c.Id} unknown genre={pair.Value}");
                    continue;
                }
                if (seen.Add(pair.Key)) extra.Add($"{pair.Key} <{pair.Value}>");
            }
        if (extra.Count == 0) return 0;
        var names = new string[extra.Count + games.Length];
        var flags = new bool[names.Length];
        extra.CopyTo(names);
        games.CopyTo(names, extra.Count);
        used.CopyTo(flags, extra.Count);
        games = names;
        used = flags;
        log("CONTENT npcGames=" + extra.Count);
        return extra.Count;
    }
}
