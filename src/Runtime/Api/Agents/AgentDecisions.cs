using System;

namespace Mgs.ModApi;

public sealed partial class AgentLeague
{
    public PlatformMode Platform(PlatformContext studio, PlatformMode current)
    {
        if (!studio.Valid || !Eligible(studio.Studio)) return current;
        var m = Memory(studio.Studio);
        var y = brain.Think(m, studio.Stars, genre: studio.Genre);
        if (studio.Allows(PlatformMode.Mobile) && y[6] > .62f) return PlatformMode.Mobile;
        if (studio.Allows(PlatformMode.Arcade) && y[5] > .65f) return PlatformMode.Arcade;
        if (studio.Allows(PlatformMode.Retro) && y[1] < .24f && m.Count > 0) return PlatformMode.Retro;
        return y[4] > .69f ? PlatformMode.Exclusive : PlatformMode.Standard;
    }

    public ProductionPlan Production(ProductionContext studio, ProductionPlan current)
    {
        if (!studio.Valid || !Eligible(studio.Studio)) return current;
        var m = Memory(studio.Studio);
        var y = brain.Think(m, studio.Stars, genre: studio.Genre);
        float scale = AgentBrain.Unit(y[1] - (studio.Mode == PlatformMode.Mobile ? .18f : 0));
        int size = (int)Math.Round(studio.MaxSize * scale);
        int ads = (int)Math.Round(AgentBrain.Unit(y[4]) * 15) * 7500;
        for (; size >= 0; size--)
        {
            int available = Cap - studio.SizeCost(size);
            if (available >= 0) return new ProductionPlan(size, Math.Min(ads, available));
        }
        return current;
    }

    public int Price(PriceContext game, int current)
    {
        if (!game.Valid || !Eligible(game.Developer) || !Eligible(game.Publisher)) return current;
        float Score(int id) => brain.Think(Memory(id), game.Review / 20f, game.Popularity,
            game.Saturation, game.Genre)[7];
        float score = Score(game.Developer);
        if (game.Publisher != game.Developer) score = .35f * score + .65f * Score(game.Publisher);
        score = AgentBrain.Unit(score + .1f * game.Size / 5 + .08f * game.Hype / 100);
        return game.Format switch
        {
            GameFormat.Arcade => 500 + 50 * (int)Math.Round(score * 20),
            GameFormat.Mobile => 1 + (int)Math.Round(score * 4),
            _ => 9 + (int)Math.Round(score * 50)
        };
    }

    public int BusinessModel(Rival npc, int original)
    {
        if (!Eligible(npc)) return original;
        var y = brain.Think(Memory(npc.Id), npc.Stars);
        if (npc.Publisher && (npc.MobileOnly || y[6] > .73f)) return 1;
        if (y[1] > .88f && y[4] > .7f) return 0;
        return 2;
    }

    public int Theme(Rival npc, int genre, bool[,] fits, int current)
    {
        if (!Eligible(npc) || fits == null || genre < 0 || genre >= fits.GetLength(1)) return current;
        var m = Memory(npc.Id);
        float best = float.NegativeInfinity;
        for (int i = 0; i < fits.GetLength(0); i++)
        {
            if (!fits[i, genre]) continue;
            bool known = false;
            float quality = .5f;
            for (int j = 0; j < m.Count; j++)
                if (m.Games[j].Topic == i)
                {
                    known = true;
                    quality = AgentBrain.Unit(.5f + .5f * m.Games[j].Reward);
                    break;
                }
            float score = brain.Think(m, npc.Stars, quality * 100, 0, genre, known, 0, !known)[0] + .4f * m.Predict(genre, i);
            uint salt = unchecked((uint)(i * 1103515245 + npc.Id * 2654435761L + config.Seed + (m.Count == 0 ? 0 : m.Games[0].Game) * 73939133));
            score += ((salt ^ (salt >> 16)) % 1000) * .0001f;
            if (score > best) { best = score; current = i; }
        }
        return current;
    }
}

public sealed partial class Context
{
    internal AgentLeague League;
}

public sealed partial class Runtime
{
    public AgentLeague Agents
    {
        get
        {
            foreach (var c in contexts) if (c.League != null) return c.League;
            return null;
        }
    }
}
