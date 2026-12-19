using Mgs.Economy;

namespace MarketEvents;

internal static class CrisisRule
{
    internal static float Apply(Quote item, float demand) =>
        item.Release <= 0 && item.Year == 1991 && item.Developer >= 0 &&
        item.Country == 8 && demand > 0 ? demand * .3f : demand;
}
