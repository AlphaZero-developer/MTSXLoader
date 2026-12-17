using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Mgs.Content;

internal sealed partial class ContentPack
{
    internal string Id = "";
    internal int Schema = 1;
    internal int DepartmentRules => Events.Count(r => r.Room.Length != 0)
        + (string.IsNullOrEmpty(Coach?.Room) ? 0 : 1);
    internal readonly List<(int Step, string Kind, string Old, string New)> Changes = new();
    internal readonly List<string> Needs = new();
    internal readonly List<(string Title, int Genre)> Games = new();
    internal readonly List<(string Key, bool Room, int Type, string Name, int Price, float Factor)>
        Variants = new();
    internal readonly Dictionary<int, int> Pace = new();

    static InvalidDataException Error(XElement e, string message) =>
        new($"Line {((IXmlLineInfo)e).LineNumber}: {message}");

    static void Check(XElement e, params string[] names)
    {
        foreach (var a in e.Attributes())
            if (a.Name.NamespaceName.Length != 0 || !names.Contains(a.Name.LocalName))
                throw Error(e, "Unknown attribute " + a.Name);
        foreach (var name in names)
            if (string.IsNullOrWhiteSpace(e.Attribute(name)?.Value))
                throw Error(e, "Missing " + name);
        if (e.Nodes().OfType<XText>().Any(t => !string.IsNullOrWhiteSpace(t.Value)))
            throw Error(e, "Unexpected text");
    }

    static string Key(XElement e, string field = "id")
    {
        string id = e.Attribute(field)!.Value;
        if (!Regex.IsMatch(id, @"\A[a-zA-Z0-9._-]{1,96}\z")) throw Error(e, "Invalid id");
        return id;
    }

    static int Number(XElement e, string key, int min, int max)
    {
        if (!int.TryParse(e.Attribute(key)!.Value, NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out var n) || n < min || n > max)
            throw Error(e, $"Expected {key} in [{min}, {max}]");
        return n;
    }

    internal static bool ValidName(string name) =>
        !string.IsNullOrWhiteSpace(name) && name.Length <= 100 && name.Trim() == name
        && !name.Any(char.IsControl) && !name.Contains("<") && !name.Contains(">");

    internal static ContentPack Read(string path) => Read(path, out _);

    internal static ContentPack Read(string path, out XDocument document)
    {
        using var stream = File.OpenRead(path);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null,
            MaxCharactersInDocument = 512 * 1024
        });
        document = XDocument.Load(reader, LoadOptions.SetLineInfo);
        var root = document.Root!;
        if (root.Name != "Pack") throw Error(root, "Expected Pack");
        if (root.Attribute("schema") != null) Check(root, "id", "version", "schema");
        else Check(root, "id", "version");
        if (root.Attribute("version")!.Value != "1") throw Error(root, "Expected version 1");
        var pack = new ContentPack { Id = Key(root) };
        if (root.Attribute("schema") != null) pack.Schema = Number(root, "schema", 1, 1000);
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var titles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int count = 0;
        foreach (var e in root.Elements())
        {
            count += 1 + e.Elements().Count();
            if (count > 2048 || (e.HasElements && e.Name != "Strategy" && e.Name != "Coach" && e.Name != "Market" && e.Name != "Pricing" && e.Name != "Platforms" && e.Name != "Production" && e.Name != "Agents") || e.Name.NamespaceName != "")
                throw Error(e, "Invalid element or too many entries");
            switch (e.Name.LocalName)
            {
                case "Rename":
                    Check(e, "from", "kind", "old", "new");
                    int step = Number(e, "from", 1, pack.Schema - 1);
                    string kind = e.Attribute("kind")!.Value;
                    string oldId = Key(e, "old"), newId = Key(e, "new");
                    if ((kind != "Event" && kind != "Variant") || oldId == newId ||
                        (kind == "Event" && (oldId.Length > 80 || newId.Length > 80)) ||
                        pack.Changes.Any(x => x.Step == step && x.Kind == kind &&
                            (x.Old == oldId || x.New == newId || x.New == oldId || x.Old == newId)))
                        throw Error(e, "Invalid or ambiguous rename");
                    pack.Changes.Add((step, kind, oldId, newId));
                    break;
                case "Agents":
                    pack.AddAgents(e);
                    break;
                case "Production":
                    pack.AddProduction(e);
                    break;
                case "Platforms":
                    pack.AddPlatforms(e);
                    break;
                case "Pricing":
                    pack.AddPricing(e);
                    break;
                case "Market":
                    pack.AddMarket(e);
                    break;
                case "Planner":
                    pack.ReadPlanner(e);
                    break;
                case "Model":
                    pack.AddModel(e, path);
                    break;
                case "Coach":
                    pack.AddCoach(e);
                    break;
                case "Strategy":
                    pack.AddStrategy(e);
                    break;
                case "Event":
                    var rule = ParseRule(e);
                    if (!keys.Add(rule.Id)) throw Error(e, "Duplicate event or variant id " + rule.Id);
                    pack.Events.Add(rule);
                    break;
                case "Require":
                    Check(e, "id");
                    string need = Key(e);
                    if (need.Equals(pack.Id, StringComparison.OrdinalIgnoreCase)
                        || pack.Needs.Contains(need, StringComparer.OrdinalIgnoreCase))
                        throw Error(e, "Invalid dependency " + need);
                    pack.Needs.Add(need);
                    break;
                case "Game":
                    Check(e, "name", "genre");
                    string title = e.Attribute("name")!.Value;
                    if (!ValidName(title) || !titles.Add(title))
                        throw Error(e, "Invalid or duplicate game name");
                    pack.Games.Add((title, Number(e, "genre", 0, 65535)));
                    break;
                case "Pace":
                    Check(e, "genre", "weeks");
                    int genre = Number(e, "genre", 0, 65535);
                    if (pack.Pace.ContainsKey(genre)) throw Error(e, "Duplicate pace");
                    pack.Pace.Add(genre, Number(e, "weeks", -519, 519));
                    break;
                case "Room":
                case "Desk":
                    Check(e, "id", "base", "name", "price", "factor");
                    string key = Key(e), name = e.Attribute("name")!.Value;
                    bool room = e.Name == "Room";
                    if (!keys.Add(key) || !ValidName(name)) throw Error(e, "Duplicate id or invalid name");
                    if (!float.TryParse(e.Attribute("factor")!.Value, NumberStyles.AllowDecimalPoint,
                        CultureInfo.InvariantCulture, out var factor) || !(factor >= .1f && factor <= 5))
                        throw Error(e, "Expected factor in [0.1, 5]");
                    pack.Variants.Add((key, room, Number(e, "base", room ? 1 : -1, 65535),
                        name, Number(e, "price", 0, int.MaxValue), factor));
                    break;
                default: throw Error(e, "Unknown element " + e.Name);
            }
        }
        if (count == pack.Needs.Count + pack.Changes.Count) throw Error(root, "Empty pack");
        pack.CheckPlanner(root);
        pack.CheckAgents(root);
        var rooms = new HashSet<string>(pack.Variants.Where(v => v.Room).Select(v => v.Key));
        foreach (var target in pack.Events.Select(r => r.Room).Concat(new[] { pack.Coach?.Room ?? "" }))
            if (target.Length != 0 && !rooms.Contains(target)) throw Error(root, "Missing room " + target);
        foreach (var desk in pack.Models.Keys)
            if (!pack.Variants.Any(v => !v.Room && v.Key == desk))
                throw Error(root, "Missing desk " + desk);
        foreach (var change in pack.Changes)
        {
            string target = change.New;
            foreach (var next in pack.Changes.Where(x => x.Step > change.Step && x.Kind == change.Kind)
                .OrderBy(x => x.Step))
                if (next.Old == target) target = next.New;
            bool exists = change.Kind == "Event" ? pack.Events.Any(x => x.Id == target)
                : pack.Variants.Any(x => x.Key == target);
            if (!exists) throw Error(root, "Missing rename target " + target);
        }
        return pack;
    }
}
