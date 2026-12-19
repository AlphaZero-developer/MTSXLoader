namespace LiveMarket;

internal static class Franchise
{
    internal static void Connect(gameScript game, Catalog item, gameScript parent)
    {
        game.myNameTeil1 = game.ipName = item.Brand ?? item.Title;
        game.typ_standard = !parent;
        game.typ_nachfolger = parent;
        game.mainIP = parent ? parent.mainIP : game.myID;
        game.script_mainIP = parent ? parent.FindMainIpScript() : game;
        game.originalGameID = parent ? parent.myID : -1;
        game.script_vorgaenger = parent;
        game.teile = parent ? parent.teile + 1 : 1;
    }

    internal static void Archive(gameScript game, int year)
    {
        // Historical estimates must not trigger current sales or new-release news.
        game.inDevelopment = false;
        game.isOnMarket = false;
        game.date_year = game.date_start_year = year;
        game.date_month = game.date_start_month = 1;
        game.weeksOnMarket = 12 + game.reviewTotal / 4;
        game.sellsTotal = game.sellsTotalStandard =
            (long)(game.reviewTotal + 10) * game.weeksOnMarket * (2 + game.gameSize * 6);
        game.umsatzTotal = game.sellsTotal * game.verkaufspreis[0];
        game.AddIpPointsRelease();
    }
}
