using Mgs.ModApi;
using UnityEngine;

namespace Mgs.Host;

public sealed partial class Plugin
{
    static AgentLeague AgentFor(publisherScript npc, gameScript game)
    {
        if (!Solo(npc.mS_) || Mods.Agents is not AgentLeague agents || !game ||
            !npc.developer || !Independent(npc.mS_, npc.myID, npc) || game.sonderIP ||
            game.auftragsspiel || game.pubAngebot || game.typ_contractGame ||
            game.ownerID != npc.myID || game.developerID != npc.myID) return null;
        return agents;
    }

    public static void AgentDesign(publisherScript __instance, gameScript __0)
    {
        var agents = AgentFor(__instance, __0);
        if (agents == null || !__instance.genres_) return;
        agents.Design(Company.Read(__instance), __0.maingenre, __0.Designschwerpunkt,
            __0.Designausrichtung, __instance.genres_.genres_FOCUS);
    }

    public static int AgentRoll(int min, int max, publisherScript npc, gameScript game, int rule, int index)
    {
        var agents = AgentFor(npc, game);
        if (agents == null || min != 0 || max <= 0) return Random.Range(min, max);
        float spend = agents.Investment(Company.Read(npc), game.maingenre);
        switch (rule)
        {
            case 1:
                return index > 0 && index <= Mathf.RoundToInt((game.gameLanguage.Length - 1) * spend) ? 99 : 0;
            case 2:
                return spend >= .72f && npc.licences_ && npc.licences_.licence_QUALITY?.Length > 0 ? 0 : 99;
            case 3:
                int best = 0;
                var quality = npc.licences_.licence_QUALITY;
                for (int i = 1; i < max; i++) if (quality[i] > quality[best]) best = i;
                return best;
            case 4:
                return (index * 37 + npc.myID % 100) % 100 < 25 + spend * 75 ? 99 : 0;
            case 9: return spend < .25f ? 0 : 99;
            case 10: return 0;
            case 11: return max - 1;
            case 12: return Mathf.FloorToInt((max - 1) * (.95f - spend * .3f));
            case 13: return Mathf.Clamp((int)((max - 1) * (double)spend), 0, max - 1);
            default: return Random.Range(min, max);
        }
    }

    public static float AgentFloat(float min, float max, publisherScript npc, gameScript game, int rule, int index)
    {
        var agents = AgentFor(npc, game);
        if (agents == null || min >= max) return Random.Range(min, max);
        float spend = agents.Investment(Company.Read(npc), game.maingenre);
        if (rule == 14) return Mathf.Lerp(min, max, spend);
        float priority = ((index * 37 + rule * 17 + npc.myID) % 100) / 100f;
        return priority < spend ? max : min;
    }
}
