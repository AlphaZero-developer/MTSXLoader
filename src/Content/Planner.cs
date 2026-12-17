using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

#nullable enable
namespace Mgs.Content;

internal sealed partial class ContentPack
{
    internal sealed class Planner
    {
        internal string[] Ids = Array.Empty<string>();
        internal readonly List<Rule> Options = new();
        internal int Interval;
        internal bool First;
    }

    internal Planner? Plan;

    void ReadPlanner(XElement e)
    {
        if (Plan != null) throw Error(e, "Duplicate planner");
        Check(e, "events", "interval", "fallback");
        var ids = e.Attribute("events")!.Value.Split(',').Select(x => x.Trim()).ToArray();
        if (ids.Length < 2 || ids.Length > 16 || ids.Distinct().Count() != ids.Length)
            throw Error(e, "Expected 2..16 distinct event IDs");
        Plan = new Planner
        {
            Ids = ids,
            Interval = Number(e, "interval", 1, 520),
            First = e.Attribute("fallback")!.Value switch
            {
                "skip" => false, "first" => true, _ => throw Error(e, "Expected first or skip")
            }
        };
    }

    void CheckPlanner(XElement root)
    {
        if (Plan == null) return;
        foreach (var id in Plan.Ids)
        {
            var rule = Events.Find(x => x.Id == id);
            if (rule == null || rule.Release || id == "skip")
                throw Error(root, "Expected weekly event, excluding reserved skip ID: " + id);
            Plan.Options.Add(rule);
        }
    }
}
