using System;
using Mgs.Economy;

namespace MarketEvents;

internal sealed class Crisis : MarketHandler
{
    readonly SalesPatch news;
    mainScript world;

    internal Crisis(Action<string> log) => news = new SalesPatch(log);

    public override float DemandCalculating(Quote item, float demand)
    {
        if (item.Release > 0) return demand;
        if (!world) world = UnityEngine.Object.FindObjectOfType<mainScript>();
        if (world) news.Observe(world);
        return CrisisRule.Apply(item,demand);
    }
}
