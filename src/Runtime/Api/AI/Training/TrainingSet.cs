using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using Mgs.Content;

namespace Mgs.ModApi.AI;

internal sealed partial class TrainingSet
{
    internal sealed class Row
    {
        internal readonly float[] Input = new float[5];
        internal int Label, Mask, Line;
        internal bool Test;
        internal Rival Rival;
        internal PriceContext Game;
        internal PlatformContext Studio;
        internal ProductionContext Project;
        internal int Year, Count;
        internal long Money, Profit;
        internal float Mean, Low;
    }

    internal readonly List<Row> Rows = new();
    internal readonly ContentPack.Strategy Spec;
    internal readonly XDocument Document;
    internal readonly XElement Node;
    internal readonly bool Coach, Market, Pricing, Platforms, Production;
    internal readonly int Genre;
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    internal static string Header(bool coach, bool market = false, bool pricing = false, bool platforms = false,
        bool production = false) => production
        ? "split,year,stars,speed,mode,costs,tier" : platforms
        ? "split,year,stars,speed,publisher,mobileUnlocked,mode" : pricing
        ? "split,review,size,hype,popularity,saturation,tier" : market
        ? "split,popularity,saturation,favorite,current,mobile,pick" : coach
        ? "split,balance,monthProfit,count,mean,lowest,boost"
        : "split,weeks,year,mobile,stars,speed,delta";

    internal static string Key(float[] input, int mask) =>
        mask + ":" + string.Join(",", input.Select(x => x == 0 ? "0" : x.ToString("R", Inv)));

    internal static int Mask(ContentPack.Strategy spec, int count, long available)
    {
        int mask = 0;
        for (int i = 0; i < spec.Costs.Count; i++)
            if ((long)spec.Costs[i] * count <= available) mask |= 1 << i;
        return mask;
    }

    internal TrainingSet(string path, string target, string csv)
    {
        var pack = ContentPack.Read(path, out Document);
        Coach = target == "coach";
        Market = target == "market";
        Pricing = target == "pricing";
        Platforms = target == "platforms";
        Production = target == "production";
        if (Production)
        {
            Spec = pack.Production ?? throw new InvalidDataException("No Production in pack");
            Node = Document.Root.Element("Production");
        }
        else if (Platforms)
        {
            Spec = pack.Platforms ?? throw new InvalidDataException("No Platforms in pack");
            Node = Document.Root.Element("Platforms");
        }
        else if (Pricing)
        {
            Spec = pack.Pricing ?? throw new InvalidDataException("No Pricing in pack");
            Node = Document.Root.Element("Pricing");
        }
        else if (Market)
        {
            Spec = pack.Market ?? throw new InvalidDataException("No Market in pack");
            Node = Document.Root.Element("Market");
        }
        else if (Coach)
        {
            Spec = pack.Coach ?? throw new InvalidDataException("No Coach in pack");
            Node = Document.Root.Element("Coach");
        }
        else
        {
            if (!int.TryParse(target, NumberStyles.None, Inv, out Genre)
                || !pack.Strategies.TryGetValue(Genre, out Spec))
                throw new InvalidDataException("Expected production, platforms, pricing, market, coach or a strategy genre ID");
            Node = Document.Root.Elements("Strategy").Single(x => (int)x.Attribute("genre") == Genre);
        }
        if (new FileInfo(csv).Length > 2097152) throw new InvalidDataException("CSV exceeds 2 MiB");
        string header = Header(Coach, Market, Pricing, Platforms, Production);
        int line = 0;
        var seen = new Dictionary<string, int>();
        foreach (var raw in File.ReadLines(csv, new UTF8Encoding(false, true)))
        {
            if (++line == 1)
            {
                if (raw.Trim() != header) throw new InvalidDataException("Expected header " + header);
                continue;
            }
            if (string.IsNullOrWhiteSpace(raw)) continue;
            if (Rows.Count >= 10000 || raw.Length > 512) throw new InvalidDataException("CSV limit exceeded");
            var row = Parse(raw.Split(',').Select(s => s.Trim()).ToArray(), line);
            string key = Key(row.Input, row.Mask);
            if (seen.TryGetValue(key, out int prior))
                throw new InvalidDataException($"CSV lines {prior} and {line}: duplicate normalized input");
            seen.Add(key, line);
            Rows.Add(row);
        }
        if (!Rows.Any(r => r.Test)) throw new InvalidDataException("Add at least one test row");
        var missing = Spec.Choices.Where((_, i) => !Rows.Any(r => !r.Test && r.Label == i)).ToArray();
        if (missing.Length != 0)
            throw new InvalidDataException("Missing train example for choice " + string.Join(", ", missing) +
                ". Add one distinct train row per missing " + header.Split(',').Last() + " value.");
    }
}
