using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LiveMarket;

internal static class Series
{
    internal static List<Catalog> Plan(IEnumerable<Catalog> opening, int year, IEnumerable<string> lines)
    {
        var active = opening.ToDictionary(x => x.Title, StringComparer.OrdinalIgnoreCase);
        var plan = new List<Catalog>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var brands = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int number = 0;
        foreach (var raw in lines)
        {
            number++;
            if (string.IsNullOrWhiteSpace(raw) || raw.TrimStart().StartsWith("#")) continue;
            InvalidDataException Error(string reason) =>
                new($"series.txt:{number} {reason} ({raw})");
            var parts = raw.Split('|').Select(s => s.Trim()).ToArray();
            if (parts.Length != 3 || parts.Any(string.IsNullOrEmpty))
                throw Error("Expected studio | genre series | year title > year sequel");
            var header = parts[1].Split(new[] {' '}, 2);
            if (header.Length != 2 || !int.TryParse(header[0], out int genre) ||
                genre < 0 || genre > 20 || !brands.Add(header[1].Trim()))
                throw Error("Invalid genre or duplicate series");
            string brand = header[1].Trim();
            var chain = new List<Catalog>();
            int lastActive = -1, lastPast = -1, previousYear = 0;
            foreach (var entry in parts[2].Split('>'))
            {
                var fields = entry.Trim().Split(new[] {' '}, 2);
                if (fields.Length != 2 || !int.TryParse(fields[0], out int release) ||
                    release < 1970 || release < previousYear || release > 9999)
                    throw Error("Expected chronological release years");
                previousYear = release;
                var title = fields[1].Trim();
                if (!seen.Add(title)) throw Error("Duplicate title " + title);
                active.TryGetValue(title, out var item);
                if (item != null)
                {
                    if (!string.Equals(item.Studio, parts[0], StringComparison.OrdinalIgnoreCase))
                        throw Error("Studio mismatch for " + title);
                    if (lastActive >= 0 && chain[lastActive].Week > 0)
                        throw Error("Announcement must be the last part");
                    lastActive = chain.Count;
                }
                if (release < year) lastPast = chain.Count;
                chain.Add(new Catalog { Year = item == null ? Math.Min(year - 1, release) : release,
                    Studio = parts[0], Title = title,
                    Genre = item?.Genre ?? genre, Week = item?.Week ?? 0, Archive = item == null,
                    Brand = brand, Previous = chain.LastOrDefault() });
            }
            if (chain.Count < 2) throw Error("Expected two or more titles");
            // Include recent dormant series so NPCs can choose them immediately.
            if (lastActive < 0 && (lastPast < 1 || chain[lastPast].Year < year - 5)) continue;
            int last = lastActive >= 0 ? lastActive : lastPast;
            foreach (var part in chain.Take(last + 1))
            {
                active.Remove(part.Title);
                plan.Add(part);
            }
        }
        plan.AddRange(active.Values);
        return plan.OrderBy(x => x.Week).ToList();
    }
}
