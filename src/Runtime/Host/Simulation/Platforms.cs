using Mgs.ModApi;

namespace Mgs.Host;

public sealed partial class Plugin
{
    public static void Platform(publisherScript __instance, gameScript __0, bool __1, ref int __result)
    {
        var npc = __instance;
        var g = __0;
        var main = npc.mS_;
        if (__1 || !Solo(main) || !Mods.HasPlatforms || !g || g.mS_ != main ||
            !Independent(main, npc.myID, npc) || !npc.developer || npc.onlyMobile ||
            !g.typ_standard || g.sonderIP || g.herstellerExklusiv || g.auftragsspiel || g.pubAngebot ||
            g.gamePlatform == null || g.gamePlatform.Length == 0 || g.gamePlatformScript == null ||
            g.gamePlatform.Length != g.gamePlatformScript.Length) return;
        for (int i = 0; i < g.gamePlatform.Length; i++)
            if (g.gamePlatform[i] > 0 || g.gamePlatformScript[i]) return;
        var unlock = npc.unlock_;
        if (!unlock || unlock.unlock == null || unlock.unlock.Length <= 65) return;
        var studio = new PlatformContext(npc.myID, g.maingenre, main.year, npc.stars,
            npc.developmentSpeed, npc.publisher, unlock.Get(65));
        var mode = Mods.PickPlatform(studio, (PlatformMode)__result);
        if ((int)mode == __result) return;
        __result = (int)mode;
        g.exklusiv = mode == PlatformMode.Exclusive;
        g.retro = mode == PlatformMode.Retro;
        g.handy = mode == PlatformMode.Mobile;
        g.arcade = mode == PlatformMode.Arcade;
    }
}
