using System;

namespace Mgs.ModApi;

public sealed partial class AgentLeague
{
    public float Investment(Rival npc, int genre)
    {
        var y = brain.Think(Memory(npc.Id), npc.Stars, genre: genre);
        return AgentBrain.Unit(.6f * y[1] + .4f * y[4]);
    }

    public void Design(Rival npc, int genre, int[] focus, int[] direction, int[,] targets)
    {
        if (!Eligible(npc) || focus == null || direction == null || focus.Length < 4 ||
            focus.Length > 64 || targets == null || genre < 0 || genre >= targets.GetLength(0) ||
            focus.Length > targets.GetLength(1)) return;
        var m = Memory(npc.Id);
        float skill = Investment(npc, genre);
        float freedom = AgentBrain.Unit(brain.Think(m, npc.Stars, genre: genre)[6]);
        Array.Clear(focus, 0, focus.Length);
        for (int point = 0; point < 40; point++)
        {
            int best = 0;
            float top = float.NegativeInfinity;
            for (int i = 0; i < focus.Length; i++)
            {
                if (focus[i] >= 10) continue;
                float preference = ((m.Traits.Risk + i * 31 + m.Traits.Loyalty * 3) % 101) / 10f;
                float score = targets[genre, i] * (.5f + skill * .5f) + freedom * preference - focus[i];
                if (score > top) { top = score; best = i; }
            }
            focus[best]++;
        }
        for (int i = 0; i < direction.Length; i++)
            direction[i] = (int)Math.Round(10 * (i % 2 == 0 ? freedom : skill));
    }
}
