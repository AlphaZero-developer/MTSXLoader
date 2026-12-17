using System;
using Mgs.Content;

namespace Mgs.ModApi;

public sealed class RivalPolicy
{
    readonly PlatformPolicy platforms;
    readonly ProductionPolicy production;
    readonly PricingPolicy prices;

    RivalPolicy(ContentPack pack)
    {
        platforms = new PlatformPolicy(pack.Platforms ?? throw new ArgumentException("Missing Platforms"));
        production = new ProductionPolicy(pack.Production ?? throw new ArgumentException("Missing Production"));
        prices = new PricingPolicy(pack.Pricing ?? throw new ArgumentException("Missing Pricing"));
    }

    public static RivalPolicy Load(string file) => new(ContentPack.Read(file));

    public (PlatformMode Mode, ProductionPlan Plan, long Total, int Price) Preview(
        PlatformContext studio, int[] costs, int review, float popularity, int saturation)
    {
        var mode = platforms.Decide(studio) ?? throw new ArgumentException("Platforms excludes this genre");
        var project = new ProductionContext(studio.Studio, studio.Genre, studio.Year, studio.Stars,
            studio.Speed, mode, costs);
        var choice = production.Decide(project) ?? throw new ArgumentException("No plan for this genre and budget");
        var plan = choice.Plan;
        var format = mode == PlatformMode.Mobile ? GameFormat.Mobile :
            mode == PlatformMode.Arcade ? GameFormat.Arcade : GameFormat.Standard;
        var game = new PriceContext(0, studio.Studio, studio.Studio, studio.Genre, review,
            plan.Size, plan.Hype, popularity, saturation, format);
        var tier = prices.Decide(game) ?? throw new ArgumentException("Pricing excludes this genre");
        return (mode, plan, project.Total(plan), tier.For(format));
    }
}
