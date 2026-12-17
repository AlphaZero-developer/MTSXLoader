using System;
using Mgs.Content;
using Mgs.ModApi.AI;

namespace Mgs.ModApi;

public sealed partial class ProductionPolicy
{
    readonly ContentPack.Strategy spec;
    readonly DensePolicy policy;
    readonly float[] input = new float[5], hidden, scores;
    public int Genre => spec.ProductionGenre;
    public int Cap => spec.Cap;

    internal ProductionPolicy(ContentPack.Strategy strategy)
    {
        spec = strategy;
        policy = new DensePolicy(5, spec.Hidden.ToArray(), spec.Bias.ToArray(),
            spec.Output.ToArray(), spec.Scores.ToArray());
        hidden = new float[policy.Hidden];
        scores = new float[policy.Outputs];
    }

    public static ProductionPolicy Load(string file) =>
        new(ContentPack.Read(file).Production ?? throw new ArgumentException("Expected Production"));

    internal static int Encode(ContentPack.Strategy spec, float[] features, ProductionContext studio)
    {
        features[0] = studio.MaxSize / 5f;
        features[1] = studio.Stars / 5f;
        features[2] = studio.Speed / 2f;
        features[3] = studio.Mode == PlatformMode.Mobile ? 1 : 0;
        features[4] = studio.Mode == PlatformMode.Arcade ? 1 : 0;
        int mask = 0;
        for (int i = 0; i < spec.Projects.Count; i++)
        {
            var p = spec.Projects[i];
            if (p.Size <= studio.MaxSize && (long)studio.SizeCost(p.Size) + p.Marketing <= spec.Cap)
                mask |= 1 << i;
        }
        return mask;
    }

    public (int Tier, ProductionPlan Plan)? Decide(ProductionContext studio)
    {
        if (!studio.Valid) throw new ArgumentException("Invalid production inputs");
        if (Genre != -1 && Genre != studio.Genre) return null;
        int mask = Encode(spec, input, studio);
        if (mask == 0) return null;
        policy.Decide(input, hidden, scores);
        int best = -1;
        for (int i = 0; i < scores.Length; i++)
            if ((mask & (1 << i)) != 0 && (best < 0 || scores[i] > scores[best])) best = i;
        var p = spec.Projects[best];
        return (spec.Choices[best], new ProductionPlan(p.Size, p.Marketing));
    }

    internal void Attach(Context c)
    {
        var advisor = new ProductionAdvisor(c, this, spec.Interval);
        c.OnEvent += notice => advisor.Tick(notice.Signal);
        c.PlanProduction = (studio, current) =>
        {
            if (advisor.Decide(studio) is not { } choice) return current;
            c.Recording?.Production(c.Id, spec, studio, choice.Tier);
            return choice.Plan;
        };
    }
}
