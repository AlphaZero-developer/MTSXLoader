using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LiveMarket;

internal sealed class Catalog
{
    internal int Year, Week, Genre;
    internal bool Annual;
    internal bool Archive;
    internal Catalog Previous;
    internal string Brand;
    internal string Studio, Title;

    internal static IEnumerable<Catalog> Opening(List<Catalog> rows, int start)
    {
        var preset = rows.Where(x => !x.Annual && x.Year == start).ToArray();
        if (preset.Length != 0) return preset;
        return rows.Where(x => x.Annual && x.Year <= start && x.Year >= start - 3)
            .OrderByDescending(x => x.Year)
            .GroupBy(x => x.Title, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .Select(x => new Catalog { Studio = x.Studio, Title = x.Title, Genre = x.Genre,
                Year = x.Year, Week = x.Year == start ? x.Week : 0 });
    }

    internal static List<Catalog> Parse(IEnumerable<string> lines)
    {
        var result = new List<Catalog>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var slots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int year = 0, number = 0;
        bool annual = false;
        foreach (var raw in lines)
        {
            number++;
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#")) continue;
            InvalidDataException Error(string reason) =>
                new($"games.txt:{number} {reason} ({line})");
            if (line.StartsWith("[") && line.EndsWith("]"))
            {
                annual = line.StartsWith("[@");
                int offset = annual ? 2 : 1;
                if (!int.TryParse(line.Substring(offset, line.Length - offset - 1), out year)
                    || year < 1973 || year > 9999) throw Error("Invalid start year");
                continue;
            }
            var parts = line.Split('|');
            string studio = parts[0].Trim();
            if (year == 0 || studio.Length == 0 || parts.Length != 2)
                throw Error("Expected [year] then studio | games");
            foreach (var entry in parts[1].Split(';'))
            {
                var fields = entry.Trim().Split(new[] {' '}, 2);
                var tag = fields[0].Split('+');
                int week = 0;
                if (fields.Length != 2 || tag.Length > 2 ||
                    !int.TryParse(tag[0], out int genre) || genre < 0 || genre > 20)
                    throw Error("Expected genre 0..20 and title");
                if (tag.Length == 2 && (!int.TryParse(tag[1], out week) || week < 1 ||
                    week > 12 || !slots.Add($"{annual}/{year}/{studio}")))
                    throw Error("One announcement per studio, week 1..12");
                var title = fields[1].Trim();
                if (title.Length == 0 || !names.Add($"{annual}/{year}/{title}"))
                    throw Error("Empty or duplicate title");
                result.Add(new Catalog { Year = year, Annual = annual, Studio = studio, Title = title,
                    Week = week, Genre = genre });
            }
        }
        return result;
    }
}
