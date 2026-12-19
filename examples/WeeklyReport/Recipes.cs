using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Mgs.ModApi;

// Independent examples. Call only the recipe needed by your mod during Load.
internal static class Recipes
{
    internal static void Staff(Context c)
    {
        c.RoomAction("Поддержать команду", room =>
        {
            var department = Department.Single(room);
            int changed = c.Departments?.Motivate(department, 5, below: 60) ?? 0;
            c.Log($"employees={changed}");
        });
    }

    internal static void Pricing(Context c)
    {
        c.SetPrice = (game, price) =>
        {
            int target = game.Review >= 90 ? price + 1 : price;
            return game.Allows(target) ? target : price;
        };
    }

    internal static void Saves(Context c)
    {
        c.SaveSchema(2, (from, state) =>
        {
            if (from == 1) state.Rename("hits", "releases");
        });
        c.OnRelease = game =>
        {
            if (game.Developer != c.Company?.Id) return;
            int.TryParse(c.Get("releases"), out var count);
            c.Set("releases", (count + 1).ToString());
        };
    }

    internal static void Budget(Context c)
    {
        c.OnTransaction = item =>
        {
            if (item.IsIncome && item.Code == (int)Income.GameSales)
                c.Log($"sales={item.Amount} balance={item.Balance}");
        };
    }

    internal static void Ranking(Context c)
    {
        c.OnStudioWeek = snapshot =>
        {
            bool queued = c.Background(token =>
            {
                token.ThrowIfCancellationRequested();
                var top = snapshot.Games.OrderByDescending(g => g.Sales).FirstOrDefault();
                return Task.FromResult(top.Name);
            }, name => c.Log(name ?? "No releases"));
            if (!queued) c.Log("Queue full");
        };
    }
}
