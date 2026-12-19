using System;
using System.Linq;
using Mgs.ModApi;

namespace MoreEvents;

public sealed partial class MoreEventsMod
{
    string Staff(int id)
    {
        var c = Pick(team);
        if (!c) return null;
        var tired = team.OrderBy(x => x.s_motivation).First();
        switch (id)
        {
            case 0:
                if (team.Length < 3 || protection > 0) return null;
                var hire = team.Where(x => !x.perks[4] && x.legend == -1)
                    .OrderBy(x => x.s_motivation).FirstOrDefault();
                var rival = Pick(rivals.Where(p => p.newGameInWeeks >= 5).ToArray());
                if (!hire || !rival) return null;
                int lead = Math.Min(6, rival.newGameInWeeks / 3);
                string news = $"{hire.myName} переходит в {rival.GetName()}. " +
                    $"Их игра выйдет на {lead} нед. раньше";
                if (hire.objectUsingID >= 0 || hire.objectBelegtID >= 0) hire.RemoveObjectUsing();
                hire.Entlassen(false);
                Shift(rival, -lead);
                protection = 52;
                api.Set("transfer", $"{rival.myID},{hire.myID},{hire.myName}");
                return news;
            case 1:
                var sick = team.Where(x => !x.perks[10]).OrderBy(_ => Roll(999)).Take(2).ToArray();
                if (sick.Length != 2 || team.Length < 3) return null;
                foreach (var x in sick) x.krank = 3;
                return $"Грипп в офисе. На больничном {sick[0].myName} и {sick[1].myName}";
            case 2:
                if (tired.s_motivation > 80) return null;
                tired.AddMotivation(10);
                return Pace($"Отгулы для {tired.myName}. Мотивация +10", -70, 2, tired.myID);
            case 3:
                var best = team.OrderByDescending(x => x.gehalt).First();
                if (best.gehalt < 1 || best.gehalt > 10000000) return null;
                int raise = Math.Max(1, best.gehalt / 10);
                best.gehalt += raise;
                return $"{best.myName} требует пересмотра договора. Оклад +{raise}";
            case 4:
                if (team.Length < 2 || team.All(x => x.s_motivation <= 0)) return null;
                foreach (var x in team) x.AddMotivation(-8);
                return "Спор о премиях. Мотивация сотрудников -8";
            case 5:
                if (c.s_gametests >= 98) return null;
                c.s_gametests += 2;
                return Pace($"Курсы QA. {c.myName}, тестирование +2", -40, 3, c.myID);
            case 6:
                if (c.s_programmieren >= 97) return null;
                c.s_programmieren += 3;
                return $"Личный проект приносит опыт. {c.myName}, программирование +3";
            case 7:
                if (c.perks[10]) return null;
                c.krank = 5;
                return $"Травма руки. {c.myName} на больничном";
            case 8:
                if (c.s_motivation < 20) return null;
                c.AddMotivation(-15);
                return Pace($"Сверхурочные. {c.myName}, мотивация -15", 35, 3, c.myID);
            case 9:
                if (tired.s_motivation > 85) return null;
                tired.AddMotivation(15);
                return $"Письмо от поклонника. {tired.myName}, мотивация +15";
            default: return null;
        }
    }

    string Pace(string text, int change, int duration, int worker = -1, int department = -1)
    {
        (percent, weeks, person, room) = (change, duration, worker, department);
        var target = worker >= 0 ? "Личная скорость" : department >= 0 ?
            "Скорость в комнате" : "Скорость студии";
        string unit = duration == 1 ? "неделю" : duration == 5 ? "недель" : "недели";
        return $"{text}. {target} {change:+0;-0}% на {duration} {unit}";
    }

    string Office(int id)
    {
        var c = Pick(team.Where(x => x.roomID >= 0).ToArray());
        switch (id)
        {
            case 10: return Pace("Перебои с электричеством", -50, 1);
            case 11: return Pace("Переезд архива на новую систему", -15, 5);
            case 12: return Pace("Новая система сборки", 20, 4);
            case 13: return Pace("Проверка пожарной службы", -35, 2);
            case 14: return Pace("Неделя без совещаний", 45, 1);
            case 15: return c ? Pace($"Протечка у места {c.myName}", -60, 2, -1, c.roomID) : null;
            case 16: return c ? Pace($"Новая мебель у {c.myName}", 25, 4, -1, c.roomID) : null;
            case 17: return c ? Pace($"Поломка компьютера у {c.myName}", -80, 2, c.myID) : null;
            case 18: return c ? Pace($"Интервью для прессы с {c.myName}", -30, 1, c.myID) : null;
            case 19: return c ? Pace($"Творческий подъём у {c.myName}", 50, 3, c.myID) : null;
            default: return null;
        }
    }
}
