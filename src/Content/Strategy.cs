using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace Mgs.Content;

internal sealed partial class ContentPack
{
    internal sealed class Strategy
    {
        internal readonly List<float> Hidden = new(), Bias = new(), Output = new(), Scores = new();
        internal readonly List<int> Choices = new();
        internal readonly List<int> Costs = new();
        internal string Room = "";
        internal readonly List<int> Candidates = new();
        internal int Favorite, PriceGenre, PlatformGenre, ProductionGenre;
        internal readonly List<(int Size, int Marketing)> Projects = new();
        internal readonly List<(int Standard, int Mobile, int Arcade)> Prices = new();
        internal int Interval, Below, Job, Reserve, Cap;
    }

#nullable enable
    internal Strategy? Coach, Market, Pricing, Platforms, Production;

    void AddProduction(XElement e)
    {
        if (Production != null) throw Error(e, "Duplicate Production");
        if (e.Attribute("advisorWeeks") == null) Check(e, "genre", "cap");
        else Check(e, "genre", "cap", "advisorWeeks");
        var s = new Strategy { Interval = e.Attribute("advisorWeeks") == null ? 12 : Number(e, "advisorWeeks", 1, 520),
            ProductionGenre = Number(e, "genre", -1, 65535),
            Cap = Number(e, "cap", 0, int.MaxValue) };
        ReadLayers(e, s, false);
        if (!s.Projects.Contains((0, 0))) throw Error(e, "Production requires size 0 with marketing 0");
        Production = s;
    }

    void AddPlatforms(XElement e)
    {
        if (Platforms != null) throw Error(e, "Duplicate Platforms");
        Check(e, "genre");
        var s = new Strategy { PlatformGenre = Number(e, "genre", -1, 65535) };
        ReadLayers(e, s, false);
        if (!s.Choices.Contains(0)) throw Error(e, "Platforms requires mode 0");
        Platforms = s;
    }

    void AddPricing(XElement e)
    {
        if (Pricing != null) throw Error(e, "Duplicate Pricing");
        Check(e, "genre");
        var s = new Strategy { PriceGenre = Number(e, "genre", -1, 65535) };
        ReadLayers(e, s, false);
        Pricing = s;
    }

    void AddMarket(XElement e)
    {
        if (Market != null) throw Error(e, "Duplicate Market");
        Check(e, "favorite", "candidates");
        var s = new Strategy { Favorite = Number(e, "favorite", -1, 65535) };
        foreach (var token in e.Attribute("candidates")!.Value.Split(','))
        {
            if (!int.TryParse(token.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int id)
                || id < 0 || id > 65535 || s.Candidates.Contains(id) || s.Candidates.Count >= 128)
                throw Error(e, "Expected 1..128 distinct genre IDs");
            s.Candidates.Add(id);
        }
        ReadLayers(e, s, false);
        if (s.Choices.Count != 2) throw Error(e, "Expected both pick=0 and pick=1");
        Market = s;
    }
    internal readonly Dictionary<int, Strategy> Strategies = new();

    static float Weight(XElement e, string text)
    {
        if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            || !(value >= -10000 && value <= 10000)) throw Error(e, "Invalid strategy weight");
        return value;
    }

    void AddStrategy(XElement e)
    {
        Check(e, "genre", "interval");
        int genre = Number(e, "genre", 0, 65535);
        if (Strategies.Count >= 64 || Strategies.ContainsKey(genre))
            throw Error(e, "Duplicate genre or too many strategies");
        var s = new Strategy { Interval = Number(e, "interval", 1, 520) };
        ReadLayers(e, s, false);
        Strategies.Add(genre, s);
    }

    void AddCoach(XElement e)
    {
        if (Coach != null) throw Error(e, "Only one Coach allowed per pack");
        if (e.Attribute("room") == null) Check(e, "interval", "below", "job", "reserve", "cap");
        else Check(e, "interval", "below", "job", "reserve", "cap", "room");
        var s = new Strategy
        {
            Interval = Number(e, "interval", 1, 520),
            Room = e.Attribute("room") == null ? "" : Key(e, "room"),
            Below = Number(e, "below", 1, 100),
            Job = Number(e, "job", -1, 65535),
            Reserve = Number(e, "reserve", 0, int.MaxValue),
            Cap = Number(e, "cap", 1, int.MaxValue)
        };
        ReadLayers(e, s, true);
        if (!s.Choices.Contains(0)) throw Error(e, "Coach requires a zero-cost skip choice");
        Coach = s;
    }

    static void ReadLayers(XElement e, Strategy s, bool coach)
    {
        foreach (var row in e.Elements())
        {
            bool hidden = row.Name == "Neuron";
            if (row.HasElements || (!hidden && row.Name != "Choice"))
                throw Error(row, "Expected Neuron or Choice");
            if (hidden)
            {
                Check(row, "weights", "bias");
                if (s.Bias.Count >= 64 || s.Choices.Count != 0)
                    throw Error(row, "Expected up to 64 neurons before choices");
            }
            else
            {
                int value;
                if (e.Name == "Production")
                {
                    Check(row, "weights", "bias", "tier", "size", "marketing");
                    value = Number(row, "tier", 0, 15);
                    var plan = (Number(row, "size", 0, 5), Number(row, "marketing", 0, Math.Min(750000, s.Cap)));
                    if (s.Projects.Contains(plan)) throw Error(row, "Duplicate production plan");
                    s.Projects.Add(plan);
                }
                else if (e.Name == "Platforms")
                {
                    Check(row, "weights", "bias", "mode");
                    value = Number(row, "mode", 0, 5);
                    if (value == 2) throw Error(row, "Mode 2 reserved for subsidiaries");
                }
                else if (e.Name == "Pricing")
                {
                    Check(row, "weights", "bias", "tier", "standard", "mobile", "arcade");
                    value = Number(row, "tier", 0, 15);
                    s.Prices.Add((Number(row, "standard", 1, 99),
                        Number(row, "mobile", 1, 5), Number(row, "arcade", 500, 1500)));
                }
                else if (e.Name == "Market")
                {
                    Check(row, "weights", "bias", "pick");
                    value = Number(row, "pick", 0, 1);
                }
                else if (coach)
                {
                    Check(row, "weights", "bias", "boost", "cost");
                    value = Number(row, "boost", 0, 100);
                    s.Costs.Add(Number(row, "cost", value == 0 ? 0 : 1, value == 0 ? 0 : s.Cap));
                }
                else
                {
                    Check(row, "weights", "bias", "weeks");
                    value = Number(row, "weeks", -519, 519);
                }
                if (s.Bias.Count == 0 || s.Choices.Count >= 16 || s.Choices.Contains(value))
                    throw Error(row, "Expected 2..16 distinct choices after neurons");
                s.Choices.Add(value);
            }
            int width = hidden ? 5 : s.Bias.Count;
            var weights = row.Attribute("weights")!.Value.Split(
                new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (weights.Length != width) throw Error(row, $"Expected {width} weights");
            foreach (var value in weights) (hidden ? s.Hidden : s.Output).Add(Weight(row, value));
            (hidden ? s.Bias : s.Scores).Add(Weight(row, row.Attribute("bias")!.Value));
        }
        if (s.Choices.Count < 2) throw Error(e, "Expected at least two choices");
    }
}
