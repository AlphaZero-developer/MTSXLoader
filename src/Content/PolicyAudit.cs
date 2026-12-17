using System;
using System.Collections.Generic;

namespace Mgs.Content;

internal sealed partial class ContentPack
{
    internal string Summary => $"{Id} games={Games.Count} variants={Variants.Count} events={Events.Count} " +
        $"strategies={Strategies.Count} coach={Coach != null} schema={Schema} models={Models.Count} " +
        $"planner={Plan != null} departmentRules={DepartmentRules} market={Market != null} " +
        $"pricing={Pricing != null} platforms={Platforms != null} production={Production != null} agents={Agents != null}";
}

// Keep one example of a collision per incoming rule, even for large mod folders.
internal sealed class PolicyAudit
{
    readonly Dictionary<(string Rule, int Genre), string> owners = new();
    readonly Dictionary<string, (int Genre, string Id)> first = new();

    string schedule = string.Empty;
    internal void Inspect(ContentPack pack, Action<string> warn)
    {
        void Track(string rule, int genre)
        {
            if (genre == -1 && first.TryGetValue(rule, out var previous))
                warn($"{rule} genre={previous.Genre} packs={previous.Id},{pack.Id}");
            else if (owners.TryGetValue((rule, genre), out var id) || owners.TryGetValue((rule, -1), out id))
                warn($"{rule} genre={genre} packs={id},{pack.Id}");
            if (!first.ContainsKey(rule)) first.Add(rule, (genre, pack.Id));
            owners[(rule, genre)] = pack.Id;
        }
        if (pack.Agents != null)
        {
            Track("Agents", -1);
            Track("Platforms", -1);
            Track("Production", -1);
            Track("Pricing", -1);
            Track("Genre", -1);
            if (schedule.Length != 0) warn($"Schedule packs={schedule},{pack.Id}");
        }
        if (pack.Market != null) Track("Genre", -1);
        if (pack.Strategies.Count + pack.Pace.Count > 0)
        {
            if (owners.TryGetValue(("Agents", -1), out var agents)) warn($"Schedule packs={agents},{pack.Id}");
            schedule = pack.Id;
        }
        if (pack.Platforms != null) Track("Platforms", pack.Platforms.PlatformGenre);
        if (pack.Production != null) Track("Production", pack.Production.ProductionGenre);
        if (pack.Pricing != null) Track("Pricing", pack.Pricing.PriceGenre);
    }
}
