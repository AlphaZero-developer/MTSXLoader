using Mgs.ModApi;

namespace Mgs.Host;

public sealed partial class Plugin
{
    static bool Independent(mainScript main, int id, publisherScript company)
    {
        if (id < 0 || id >= 100000 || id == main.myID) return false;
        if (!company || company.myID != id || company.mS_ != main)
        {
            company = null;
            if (main.arrayPublisherScripts != null)
                foreach (var p in main.arrayPublisherScripts)
                    if (p && p.myID == id && p.mS_ == main) { company = p; break; }
        }
        return company && !company.isPlayer && company.ownerID == -1 && !company.tf_geschlossen;
    }

    public static void PriceGame(gameScript __instance)
    {
        var g = __instance;
        var main = g.mS_;
        if (!Solo(main) || !Mods.HasPricing || g.verkaufspreis == null || g.verkaufspreis.Length < 4 ||
            g.gameTyp < 0 || g.gameTyp > 1 || g.freeware || g.auftragsspiel || g.pubAngebot ||
            g.typ_contractGame || g.typ_budget || g.typ_goty || g.typ_bundle || g.typ_bundleAddon ||
            g.ownerID != g.developerID || !Independent(main, g.developerID, g.devS_) ||
            !Independent(main, g.publisherID, g.pS_)) return;
        var catalog = main.genres_;
        if (!catalog) return;
        var market = new GenreMarket(catalog.genres_UNLOCK, catalog.genres_BELIEBTHEIT, catalog.genres_MARKT);
        if (!market.TryGet(g.maingenre, out float demand, out int supply)) return;
        var format = g.arcade ? GameFormat.Arcade : g.handy ? GameFormat.Mobile : GameFormat.Standard;
        var game = new PriceContext(g.myID, g.developerID, g.publisherID, g.maingenre,
            g.reviewTotal, g.gameSize, g.hype, demand, supply, format);
        int before = g.verkaufspreis[0];
        int price = Mods.Price(game, before);
        if (price == before) return;
        g.verkaufspreis[0] = price;
        if (format == GameFormat.Standard)
            for (int i = 1; i < 4; i++)
                if (g.verkaufspreis[i] == before) g.verkaufspreis[i] = price;
    }
}
