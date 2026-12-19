using System;
using Mgs.Economy;

namespace Competition;

internal static class PeriodAudience
{
    // Game balance estimates per platform, not historical shipment counts.
    internal static void Prepare(Entry e,CommercialMarket market,CompetitionConfig c,double year,
        double load)
    {
        if (!e.CanTrade || load<=0 || year>=1990 || c.PeriodCap<=0) return;
        double age=Math.Max(0,year-1976);
        double total=0,largest=0,hardware=0;
        for (int i=0;i<4;i++)
        {
            Device d=e.Game.Platform(i);
            if (e.Platforms.Id(i)<0) continue;
            if (d.Active<=0 || !market.Types.TryGetValue(d.Id,out int type) ||
                type<0 || type>2) return;
            bool pc=type==0;
            double installed=(pc ? 100000 : 400000)*Math.Pow(pc ? 1.85 : 1.55,age);
            double share=pc ? Math.Min(.70,c.ComputerShare+.035*age) : c.ConsoleShare;
            double devices=Math.Min(d.Active,installed);
            hardware+=devices;
            double players=share*devices;
            total+=players;
            largest=Math.Max(largest,players);
        }
        // Discount ownership across several devices. Never add duplicate slots.
        e.PeriodPlayers=largest+.6*(total-largest);
        e.WeeklyReach=e.PeriodPlayers*c.WeeklyBuyerShare;
        double fade=Math.Min(1,(1990-year)/6);
        double excess=Math.Max(0,1-hardware/e.Platforms.Total);
        e.PeriodExposure=c.PeriodCap*fade*excess*load/(load+5000);
    }
}
