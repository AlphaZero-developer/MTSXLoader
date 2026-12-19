using System;
using System.Linq;
using Mgs.ModApi;

namespace Mgs.Host;

internal sealed partial class Company : IStudio
{
    public StudioSnapshot Capture()
    {
        if (!Active || !main.officeLoaded) return null;
        var rooms = main.arrayRoomScripts ?? Array.Empty<roomScript>();
        var engines = main.arrayEnginesScripts ?? Array.Empty<engineScript>();
        var platforms = main.arrayPlatformsScripts ?? Array.Empty<platformScript>();
        var games = (main.games_ ? main.games_.arrayGamesScripts : null) ?? Array.Empty<gameScript>();
        return new StudioSnapshot(Id, (Year, Month, Week),
            (main.trendGenre, main.trendTheme, main.trendAntiGenre, main.trendAntiTheme,
                main.trendWeeks), (main.globalEvent, main.globalEventWeeks),
            rooms.Where(r => r).Select(r => (r.myID, r.typ, r.myName, r.taskID)),
            engines.Where(e => e && e.isUnlocked).Select(e =>
                (e.myID, e.myName, e.ownerID, e.umsatz, e.marktdominanz)),
            platforms.Where(p => p && p.isUnlocked).Select(p =>
                (p.myID, p.myName, p.ownerID, p.units, p.marktanteil, p.umsatzTotal)),
            games.Where(g => g && g.isOnMarket).Select(Sales));
    }

    internal static GameSales Sales(gameScript g) =>
        new(g.myID, g.myName, g.developerID, g.publisherID, g.weeksOnMarket,
            g.sellsTotal, g.umsatzTotal, g.costs_marketing, g.reviewTotal);
}
