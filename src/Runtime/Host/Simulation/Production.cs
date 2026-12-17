using Mgs.ModApi;
using UnityEngine;

namespace Mgs.Host;

public sealed partial class Plugin
{
    public static void Production(publisherScript __instance, gameScript __0)
    {
        var npc = __instance;
        var g = __0;
        var main = npc.mS_;
        if (!Solo(main) || !Mods.HasProduction || !g || g.mS_ != main ||
            !Independent(main, npc.myID, npc) || !npc.developer ||
            g.ownerID != npc.myID || g.developerID != npc.myID ||
            !g.typ_standard || g.sonderIP || g.auftragsspiel || g.pubAngebot || g.typ_contractGame ||
            !(g.hype >= 0 && g.hype <= 100) || g.costs_marketing != Mathf.RoundToInt(g.hype * 7500f)) return;
        var menu = npc.menuDevGame_;
        if (!menu || menu.costs_gameSize == null || menu.costs_gameSize.Length < 6 ||
            menu.maxFeatures_gameSize == null || menu.maxFeatures_gameSize.Length < 6 || main.difficulty < 0) return;
        var mode = g.handy ? PlatformMode.Mobile : g.arcade ? PlatformMode.Arcade :
            g.retro ? PlatformMode.Retro : g.exklusiv ? PlatformMode.Exclusive : PlatformMode.Standard;
        var studio = new ProductionContext(npc.myID, g.maingenre, main.year, npc.stars,
            npc.developmentSpeed, mode, menu.costs_gameSize, main.difficulty);
        var original = new ProductionPlan(g.gameSize, (int)g.costs_marketing);
        var plan = Mods.PlanProject(studio, original);
        g.gameSize = plan.Size;
        if (plan.Marketing == original.Marketing) return;
        g.hype = plan.Hype;
        g.costs_marketing = plan.Marketing;
    }
}
