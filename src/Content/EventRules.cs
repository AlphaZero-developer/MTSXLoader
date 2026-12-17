using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace Mgs.Content;

internal sealed partial class ContentPack
{
    internal sealed class Rule
    {
        internal string Id = "", Action = "", Owner = "", Room = "";
        internal bool Release;
        internal int Amount, Cooldown, Limit, Duration, Genre, Review, Year, Job, Below, Balance;
    }

    internal readonly List<Rule> Events = new();

    static Rule ParseRule(XElement e)
    {
        string Text(string key, string fallback = "") => e.Attribute(key)?.Value ?? fallback;
        int Read(string key, int min, int max, int fallback = 0) =>
            e.Attribute(key) == null ? fallback : Number(e, key, min, max);
        var allowed = new List<string>
            { "id", "on", "action", "amount", "cooldown", "limit", "minYear", "minBalance" };
        var r = new Rule
        {
            Action = Text("action"),
            Release = Text("on") switch
            {
                "Release" => true, "Week" => false, _ => throw Error(e, "Expected Week or Release")
            }
        };
        if (r.Release)
        {
            allowed.AddRange(new[] { "owner", "genre", "minReview" });
            r.Owner = Text("owner", "Any");
            if (r.Owner != "Any" && r.Owner != "Player" && r.Owner != "Rival")
                throw Error(e, "Expected Player, Rival or Any");
        }
        if (r.Action == "Motivate" || r.Action == "Productivity") allowed.Add("room");
        if (e.Attribute("room") != null) r.Room = Key(e, "room");
        if (r.Action == "Motivate") allowed.AddRange(new[] { "job", "below" });
        if (r.Action == "Productivity" || r.Action == "NpcDelay") allowed.Add("duration");
        foreach (var a in e.Attributes())
            if (!allowed.Contains(a.Name.LocalName)) throw Error(e, "Unknown event attribute " + a.Name);
        Check(e, e.Attributes().Select(a => a.Name.LocalName).ToArray());
        if (e.Attribute("id") == null || e.Attribute("amount") == null)
            throw Error(e, "Event requires id and amount");
        r.Id = Key(e);
        if (r.Id.Length > 80) throw Error(e, "Event id exceeds 80 characters");
        r.Amount = r.Action switch
        {
            "Motivate" => Number(e, "amount", -100, 100),
            "Productivity" => Number(e, "amount", -90, 400),
            "NpcDelay" => Number(e, "amount", -519, 519),
            "Subsidy" => Number(e, "amount", 1, int.MaxValue),
            "SalesBonus" => Number(e, "amount", 1, int.MaxValue),
            _ => throw Error(e, "Unknown event action " + r.Action)
        };
        if (r.Amount == 0) throw Error(e, "Zero effect");
        r.Cooldown = Read("cooldown", 1, 5200, 1);
        r.Duration = Read("duration", 1, 5200, 1);
        r.Limit = Read("limit", 1, int.MaxValue, int.MaxValue);
        r.Review = Read("minReview", 0, 100);
        r.Genre = Read("genre", 0, 65535, -1);
        r.Job = Read("job", 0, 65535, -1);
        r.Below = Read("below", 1, 100, 101);
        r.Balance = Read("minBalance", 0, int.MaxValue, -1);
        r.Year = Read("minYear", 1, 9999);
        return r;
    }
}
