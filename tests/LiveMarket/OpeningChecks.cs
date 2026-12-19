using System;
using System.IO;
using System.Linq;

internal sealed partial class CampaignChecks
{
    readonly int openingYear = SelectYear();

    static int SelectYear()
    {
        int index = int.Parse(Environment.GetEnvironmentVariable("MGS_TEST_ERA") ?? "0");
        int year = new[] { 1976, 1985, 1995, 2005, 2015, 2020, 1977, 2009 }[index];
        SessionPrefs.SetInt("optYear", year - 1976);
        return year;
    }

    partial void Inspect(mainScript main, GUI_Main gui, bool create)
    {
        var games = main.games_.arrayGamesScripts.Where(g => g).ToArray();
        var market = games.Where(g => g.isOnMarket).ToArray();
        var upcoming = games.Where(g => g.angekuendigt && g.inDevelopment).ToArray();
        log($"Opening {main.year} market={market.Length} announcements={upcoming.Length}");
        Check(main.year == openingYear, "selected year");
        var catalog = Directory.GetFiles(PathFor("mods"), "games.txt",
            SearchOption.AllDirectories).Single();
        var lines = File.ReadAllLines(catalog);
        bool preset = lines.Contains($"[{openingYear}]");
        var years = preset ? new[] { openingYear } : Enumerable.Range(openingYear - 3, 4);
        var entries = years.SelectMany(y => lines
            .SkipWhile(l => l != (preset ? $"[{y}]" : $"[@{y}]"))
            .Skip(1).TakeWhile(l => !l.StartsWith("[")).Where(l => l.Contains("|"))
            .SelectMany(l => l.Split('|')[1].Split(';').Select(e =>
            {
                var pair = e.Trim().Split(new[] {' '}, 2);
                var tag = y == openingYear ? pair[0] : pair[0].Split('+')[0];
                return new[] { tag, pair[1], l.Split('|')[0].Trim() };
            })))
            .ToArray();
        foreach (var e in entries)
        {
            var g = games.SingleOrDefault(x => x.myName == e[1]);
            if (!g || (e[0].Contains("+") ? !upcoming.Contains(g) : !market.Contains(g)))
                throw new InvalidOperationException("Unexpected status for " + e[1]);
            if (!main.arrayPublisherScripts.Any(p => p && p.myID == g.developerID &&
                p.name_EN == e[2])) throw new InvalidOperationException("Studio for " + e[1]);
        }
        Check(market.Length >= 15 && market.All(g => g.sellsTotal > 0), "active market");
        Check(main.games_.chartsWeekList.Count >= 15, "weekly charts");
        Check(upcoming.Length >= 4, "announcements");
        var sequels = games.Where(g => g.typ_nachfolger).ToArray();
        Check(sequels.Length >= 2, "sequels " + sequels.Length);
        foreach (var g in sequels)
        {
            var parent = g.FindVorgaengerScript();
            var root = g.FindMainIpScript();
            if (!parent || !root || !parent.nachfolger_created || g.typ_standard ||
                parent.mainIP != root.myID || parent.teile + 1 != g.teile ||
                root.ownerID != g.ownerID || g.GetIpBekanntheit() != root.GetIpBekanntheit())
                throw new InvalidOperationException("Broken series " + g.myName);
        }
        Check(sequels.Any(g => g.GetIpBekanntheit() > 0), "IP reputation");
        if (openingYear == 1976)
        {
            var atari = main.arrayPublisherScripts.Single(p => p && p.name_EN == "Atari");
            var pick = typeof(publisherScript).GetMethod("GetGameForNachfolger",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var choice = (gameScript)pick.Invoke(atari, null);
            Check(choice && choice.myName == "Gran Trak 20", "native sequel selection");
        }
        if (stage == "reload")
        {
            foreach (var game in upcoming)
            {
                var p = main.arrayPublisherScripts.Single(x => x && x.myID == game.developerID);
                var tag = entries.Single(e => e[1] == game.myName)[0];
                int weeks = int.Parse(tag.Split('+')[1]);
                Check(p.newGameInWeeks == weeks, game.myName + " countdown");
                for (int i = 0; i < weeks; i++) p.CreateNewGame2(false, false);
                Check(game.isOnMarket && !game.inDevelopment, game.myName + " release");
            }
            if (openingYear == 1976)
            {
                var previous = games.Single(g => g.myName == "Gran Trak 20");
                var studio = main.arrayPublisherScripts.Single(p => p && p.myID == previous.ownerID);
                for (int attempt = 0; attempt < 64 && !previous.nachfolger_created; attempt++)
                {
                    studio.newGameInWeeks = 1;
                    studio.CreateNewGame2(false, false);
                }
                Check(main.games_.arrayGamesScripts.Any(g => g && g.typ_nachfolger &&
                    g.originalGameID == previous.myID && g.mainIP == previous.mainIP &&
                    g.teile == 3), "NPC created Gran Trak part 3");
            }
        }
    }
}
