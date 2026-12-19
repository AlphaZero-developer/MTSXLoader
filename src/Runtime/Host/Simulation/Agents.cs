using Mgs.ModApi;

namespace Mgs.Host;

public sealed partial class Plugin
{
    public static int AgentProject(publisherScript npc, int original, bool forced)
    {
        if (forced || !Solo(npc.mS_) || Mods.Agents is not AgentLeague agents ||
            !Independent(npc.mS_, npc.myID, npc)) return original;
        return (int)agents.Project(Company.Read(npc), (ProjectKind)original);
    }

    public static int AgentBusiness(publisherScript npc, int original, gameScript game)
    {
        var agents = AgentFor(npc, game);
        if (agents == null) return original;
        return agents.BusinessModel(Company.Read(npc), original);
    }

    public static void AgentTheme(publisherScript __instance, gameScript __0)
    {
        var npc = __instance;
        var game = __0;
        var agents = AgentFor(npc, game);
        if (agents == null || !npc.themes_) return;
        var fits = npc.themes_.themes_FITGENRE;
        if (fits == null || npc.themes_.themes_LEVEL == null ||
            fits.GetLength(0) != npc.themes_.themes_LEVEL.Length) return;
        game.gameMainTheme = agents.Theme(Company.Read(npc), game.maingenre, fits, game.gameMainTheme);
        if (game.gameSubTheme == game.gameMainTheme) game.gameSubTheme = -1;
    }

    public static void AgentSales(gameScript __instance)
    {
        var game = __instance;
        if (!game || !Solo(game.mS_) || !game.isOnMarket || game.pubOffer) return;
        Mods.ReportSales(Company.Sales(game));
        if (Mods.Agents is not AgentLeague agents || game.weeksOnMarket is not (4 or 12 or 26))
            return;
        agents.Sales(game.developerID, game.publisherID, new AgentResult(game.myID, game.maingenre,
            game.gameMainTheme, game.reviewTotal, game.weeksOnMarket, game.GetGesamtGewinn()));
    }
}
