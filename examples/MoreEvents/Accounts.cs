using System;
using System.Linq;
using Mgs.ModApi;

namespace MoreEvents;

public sealed partial class MoreEventsMod
{
    string Accounts(int id)
    {
        long unit = Math.Min(250000, game.money / 200);
        if (unit < 50 && id != 49) return null;
        switch (id)
        {
            case 40: return Bill("Ремонт крыши", unit * 4, Expense.Room);
            case 41: return Bill("Замена проводки", unit * 2, Expense.Furniture);
            case 42: return Bill("Доплата за лицензии", unit * 3, Expense.EngineFeature);
            case 43:
                if (team.Length == 0 || team.Any(c => c.s_motivation > 94)) return null;
                foreach (var c in team) c.AddMotivation(6);
                return Bill("Внеплановая премия. Мотивация +6", unit * 2, Expense.Payroll);
            case 44:
                if (team.Length < 2) return null;
                return Bill("Компенсация за переработки",
                    Math.Min(unit * 5, team.Sum(c => (long)c.gehalt) / 4), Expense.Payroll);
            case 45:
                return Bill(Pace("Срочный ремонт вентиляции", -20, 2), unit, Expense.Room);
            case 46:
                return Bill(Pace("Аренда мощных рабочих станций", 30, 3),
                    unit * 3, Expense.Furniture);
            case 47:
                var g = Pick(projects.Where(x => x.points_bugs >= 8).ToArray());
                if (!g) return null;
                g.points_bugs -= 8;
                return Bill($"Внешние специалисты исправили 8 ошибок в «{g.myName}»",
                    unit * 2, Expense.Payroll);
            case 48:
                var p = Pick(rivals.Where(x => x.relation <= 88).ToArray());
                if (!p) return null;
                p.relation += 12;
                return Bill($"Совместный стенд с {p.GetName()}. Отношения +12", unit, Expense.Room);
            case 49:
                long amount = Math.Max(250, unit);
                game.Earn(amount, (int)Income.FurnitureSale);
                return $"Распродажа старых комплектующих. +{amount:N0}";
            default: return null;
        }
    }

    string Bill(string text, long amount, Expense category)
    {
        if (amount <= 0) return null;
        game.Pay(amount, (int)category);
        return $"{text}. Расходы {amount:N0}";
    }
}
