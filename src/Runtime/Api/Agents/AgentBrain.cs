using System;
using Mgs.ModApi.AI;

namespace Mgs.ModApi;

// Shared ReLU network. Personality and recent outcomes condition every forward pass.
internal sealed class AgentBrain
{
    const int Width = 12;
    readonly float[] x = new float[Width], hidden = new float[Width], y = new float[8];
    readonly DensePolicy net;
    internal AgentBrain()
    {
        // Risk, loyalty, ambition, pace, stars, confidence, demand, supply,
        // franchise affinity, genre results, competitors, new opportunities.
        var w = new float[Width * Width];
        for (int i = 0; i < Width; i++) w[i * Width + i] = 1;
        w[2 * Width + 5] = .42f;
        w[3 * Width + 5] = -.28f;
        w[6 * Width + 7] = -.38f;
        w[8 * Width + 1] = 1;
        w[9 * Width + 6] = .22f;
        w[10 * Width + 0] = -.6f;
        w[11 * Width] = 1;
        net = new DensePolicy(Width, w, new float[] {0,0,-.21f,.14f,0,0,0,0,-1,-.35f,-.1f,-1},
            new float[] {
                0,0,0,0,0,0,1.4f,-.42f,1.1f,1.7f,.65f,.55f,
                .2f,0,.53f,-.22f,.22f,.25f,0,0,0,0,0,0,
                0,0,.41f,-.75f,.15f,.12f,0,0,0,0,0,0,
                -.1f,.75f,0,0,0,.55f,0,0,0,.35f,0,0,
                .25f,0,.25f,0,.4f,.12f,.26f,0,0,0,0,0,
                -.55f,0,-.28f,.35f,.2f,0,0,0,0,0,0,0,
                .75f,0,-.4f,.4f,0,0,0,0,0,0,0,0,
                .1f,0,.14f,0,.42f,.17f,.3f,-.23f,0,0,0,0
            }, new float[] {0,.02f,.52f,-.2f,-.1f,.45f,.13f,.04f});
    }

    internal float[] Think(AgentMemory memory, float stars, float demand = 50, int supply = 0,
        int genre = -1, bool favorite = false, float competitor = 0, bool fresh = false)
    {
        var t = memory.Traits;
        x[0] = t.Risk * .01f;
        x[1] = t.Loyalty * .01f;
        x[2] = t.Scale * .01f;
        x[3] = t.Pace * .01f;
        x[4] = Unit(stars / 5);
        x[5] = .5f + memory.Experience() * .5f;
        x[6] = Unit(demand / 100);
        x[7] = Unit(supply / 10f);
        x[8] = favorite ? 1 : 0;
        x[9] = .5f + memory.Experience(genre) * .5f;
        x[10] = competitor;
        x[11] = fresh ? 1 : 0;
        net.Decide(x, hidden, y);
        return y;
    }

    internal static float Unit(float value) => value >= 0 ? Math.Min(value, 1) : 0;
}
