using LiveMarket;

var rows = Catalog.Parse(File.ReadLines(Path.Combine(AppContext.BaseDirectory, "games.txt")));
var series = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "series.txt"));
foreach (var bad in new[] { "1980 One", "1980 One > 1979 Two", "1980 One > 1981 One" })
{
    try { Series.Plan(Array.Empty<Catalog>(), 1982, new[] { "Studio | 1 Series | " + bad }); }
    catch (InvalidDataException ex) when (ex.Message.Contains("series.txt:1")) { continue; }
    throw new Exception("Invalid series accepted " + bad);
}
var testSeries = new[] { "Studio | 1 Series | 1980 One > 1981 Two > 1983 Three" };
var past = Series.Plan(Array.Empty<Catalog>(), 1982, testSeries);
if (past.Count != 2 || !past.All(x => x.Archive) || past[1].Previous != past[0])
    throw new Exception("History does not stop at the most recent past release");
var future = Series.Plan(Catalog.Parse(new[] { "[1983]", "Studio | 1+2 Three" }), 1983, testSeries);
if (future.Count != 3 || future.Last().Archive || future.Last().Previous != future[1] ||
    future.Last().Week != 2) throw new Exception("Missing sequel announcement");
Console.WriteLine($"{rows.Select(r => r.Title).Distinct().Count()} distinct titles");
var publishers = new HashSet<string>();
if (args.Length != 0)
{
    foreach (var line in File.ReadLines(Path.Combine(args[0], "Text/DATA/Publisher.txt")))
        if (line.StartsWith("[NAME EN]")) publishers.Add(line.Substring(9).Trim());
    foreach (var studio in rows.Select(r => r.Studio).Distinct())
        if (!publishers.Contains(studio)) throw new Exception($"Missing publisher {studio}");
    Console.WriteLine($"Publisher names verified in {args[0]}");
}
for (int year = 1976; year <= 2020; year++)
{
    var opening = Catalog.Opening(rows, year).ToArray();
    var plan = Series.Plan(opening, year, series);
    int franchises = plan.Where(x => x.Previous != null).Select(x => x.Brand).Distinct().Count();
    Console.Write($"{franchises} series, {plan.Count(x => x.Archive)} archived, ");
    if (franchises < 2 || plan.Count(x => !x.Archive) != opening.Length ||
        plan.Any(x => x.Archive && x.Year >= year || x.Previous != null &&
            plan.IndexOf(x.Previous) >= plan.IndexOf(x)) ||
        plan.Any(x => publishers.Count > 0 && !publishers.Contains(x.Studio)))
        throw new Exception($"Invalid series for {year}");
    var next = opening.Where(x => x.Week > 0).ToArray();
    int sales = opening.Length - next.Length;
    Console.WriteLine($"{year} market={sales} announced={next.Length}");
    if (sales < 15 || next.Length < 4 || !next.Any(g => g.Week == 1) ||
        next.Select(x => x.Studio).Distinct().Count() != next.Length ||
        opening.Select(x => x.Title).Distinct().Count() != opening.Length)
        throw new Exception($"Invalid opening for {year}");
}
var sample = Catalog.Parse(new[] { "[@1990]", "Studio | 1+3 Мир", "[@1991]", "Studio | 5+1 Test" });
if (Catalog.Opening(sample, 1991).Single(x => x.Title == "Мир").Week != 0 ||
    Catalog.Opening(sample, 1990).Single().Week != 3 || Catalog.Opening(sample, 1995).Any())
    throw new Exception("Invalid release window");
foreach (var entry in new[] { "0 Game; 1 game", "0+1 A; 2+3 B", "0+0 A", "0+13 A", "21 X", "0" })
{
    try { Catalog.Parse(new[] { "[1976]", "Studio | " + entry }); }
    catch (InvalidDataException ex) when (ex.Message.Contains("games.txt:2")) { continue; }
    throw new Exception("Accepted invalid entry " + entry);
}
