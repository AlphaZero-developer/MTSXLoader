using System.Linq;
using Mgs.ModApi;

public sealed class WeeklyReport : Mod
{
    public override string Id => "examples.weekly";

    public override void Load(Context c)
    {
        c.OnStudioWeek = studio =>
        {
            var games = studio.Games.Where(g => g.Developer == studio.CompanyId);
            long revenue = games.Sum(g => g.Revenue);
            c.Log($"year={studio.Date.Year} games={games.Count()} revenue={revenue}");
        };
        c.OnSales = game =>
        {
            if (game.Developer != c.Company?.Id || game.Sales < 10000) return;
            string key = "milestone." + game.Id;
            if (c.Get(key) == "1") return;
            c.Set(key, "1");
            c.Log($"game={game.Id} sales>=10000");
        };
    }
}
