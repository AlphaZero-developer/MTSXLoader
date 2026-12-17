using System;
using Mgs.ModApi.AI;

namespace Mgs.ModApi;

// A linear head on the shared policy. Each row describes a target profile.
// Maximizing 2 * dot(x, target) - norm(target)^2 minimizes squared distance.
internal sealed class AgentProjects
{
    const int Width = 6;
    readonly float[] x = new float[Width], hidden = new float[Width], scores = new float[13];
    readonly DensePolicy policy;

    internal AgentProjects()
    {
        // Scale, attachment, marketing, arcade, mobile, latest outcome.
        float[] targets = {
            .38f, 1, .48f, .8f, .48f, 1,          // sequel
            .30f, .68f, .52f, .40f, .68f, .86f,   // remaster
            .67f, .78f, .64f, .42f, .48f, .86f,   // expansion
            1, .60f, .89f, 0, .51f, .86f,         // online expansion
            .05f, .56f, .37f, .73f, .52f, .15f,   // budget
            .48f, .41f, .64f, .29f, .87f, .86f,   // bundle
            .56f, .10f, .61f, .22f, .62f, .15f,   // original
            .80f, 1, .76f, .27f, .43f, .86f,      // spinoff
            .97f, 1, .91f, 0, .35f, .86f,         // game of the year
            .66f, .41f, .77f, .05f, 1, .86f,      // mobile port
            .38f, .48f, .46f, .75f, .31f, .86f,   // arcade port
            .80f, .50f, .63f, .30f, .13f, .86f,   // desktop port
            .60f, .97f, .68f, .22f, .88f, .86f    // expansion bundle
        };
        var identity = new float[Width * Width];
        for (int i = 0; i < Width; i++) identity[i * Width + i] = 1;
        var bias = new float[scores.Length];
        for (int i = 0; i < targets.Length; i++)
        {
            bias[i / Width] -= targets[i] * targets[i];
            targets[i] *= 2;
        }
        policy = new DensePolicy(Width, identity, new float[Width], targets, bias);
    }

    internal ProjectKind Select(Rival npc, AgentMemory m, float[] y)
    {
        if (m.Games[0].Reward < -.4f) return ProjectKind.Original;
        x[0] = AgentBrain.Unit(y[1]);
        x[1] = AgentBrain.Unit(y[3]);
        x[2] = AgentBrain.Unit(y[4]);
        x[3] = AgentBrain.Unit(y[5]);
        x[4] = AgentBrain.Unit(y[6]);
        x[5] = AgentBrain.Unit(.5f + .5f * m.Games[0].Reward);
        policy.Decide(x, hidden, scores);
        int best = (int)ProjectKind.Original;
        for (int i = 0; i < scores.Length; i++)
        {
            var kind = (ProjectKind)i;
            if (kind is ProjectKind.Bundle or ProjectKind.AddonBundle && m.Count < 3) continue;
            if (!npc.Publisher && kind is ProjectKind.Bundle or ProjectKind.AddonBundle or ProjectKind.Budget
                or ProjectKind.GameOfTheYear or ProjectKind.MobilePort or ProjectKind.ArcadePort or ProjectKind.DesktopPort)
                continue;
            if (kind == ProjectKind.OnlineAddon && y[1] < .88f) continue;
            if (scores[i] > scores[best]) best = i;
        }
        return (ProjectKind)best;
    }
}
