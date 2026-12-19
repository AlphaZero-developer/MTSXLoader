using System;
using System.Linq;
using Mgs.ModApi;

namespace MoreEvents;

public sealed partial class MoreEventsMod
{
    string Project(int id)
    {
        var g = Pick(projects);
        if (!g) return null;
        string title = $"«{g.myName}». ";
        switch (id)
        {
            case 20:
                g.points_bugs += 6;
                return title + "Сломалась загрузка сохранений. Ошибки +6";
            case 21:
                g.points_bugsInvis += 4;
                return title + "Редкий сбой памяти. Скрытые ошибки +4";
            case 22:
                if (g.points_bugs < 5) return null;
                g.points_bugs -= 5;
                return title + "Нашли общую причину пяти ошибок. Ошибки -5";
            case 23:
                if (g.hype < 12) return null;
                g.AddHype(-12);
                return title + "Негативное превью. Ажиотаж -12";
            case 24:
                if (g.hype > 90) return null;
                g.AddHype(10);
                g.points_bugs += 3;
                return title + "Демо в спешке. Ажиотаж +10, ошибки +3";
            case 25:
                if (g.points_grafik < 20) return null;
                g.points_grafik *= .9f;
                return title + "Пропали исходники текстур. Графика -10%";
            case 26:
                if (g.points_sound < 10) return null;
                g.points_sound *= .8f;
                return title + "Спор об авторских правах. Звук -20%";
            case 27:
                g.points_gameplay += 8;
                return title + "Плейтест подсказал новую механику. Геймплей +8";
            case 28:
                if (g.points_technik < 20) return null;
                g.points_technik *= .85f;
                g.points_bugs += 2;
                return title + "Откат движка. Технологии -15%, ошибки +2";
            case 29:
                if (g.hype < 5 || g.points_bugsInvis < 3) return null;
                g.AddHype(-5);
                g.points_bugsInvis -= 3;
                return title + "Публичная бета. Ажиотаж -5, скрытые ошибки -3";
            default: return null;
        }
    }

    static void Shift(publisherScript p, int delta)
    {
        p.newGameInWeeks += delta;
        p.newGameInWeeksORG = Math.Max(p.newGameInWeeks, p.newGameInWeeksORG + delta);
    }

    string Market(int id)
    {
        if (id >= 36) return Audience(id);
        var p = Pick(rivals);
        if (!p) return null;
        string name = p.GetName();
        switch (id)
        {
            case 30:
                if (p.newGameInWeeks <= 3) return null;
                Shift(p, -3);
                return $"{name} покупает готовый движок. Релиз на 3 нед. раньше";
            case 31:
                if (p.newGameInWeeks <= 0 || p.newGameInWeeks > 515) return null;
                Shift(p, 5);
                return $"{name} меняет концепцию. Релиз на 5 нед. позже";
            case 32:
                if (p.relation < 10) return null;
                p.relation -= 10;
                return $"Сорвались переговоры с {name}. Отношения -10";
            case 33:
                if (p.relation > 92) return null;
                p.relation += 8;
                return $"Обмен опытом с {name}. Отношения +8";
            case 34:
                if (p.newGameInWeeks <= 2 || p.relation > 95) return null;
                p.relation += 5;
                Shift(p, -2);
                return $"Помощь {name}. Отношения +5, их релиз на 2 нед. раньше";
            case 35:
                if (p.newGameInWeeks <= 0 || p.newGameInWeeks > 518 || p.relation < 6) return null;
                p.relation -= 6;
                Shift(p, 2);
                return $"Спор за название с {name}. Отношения -6, их релиз на 2 нед. позже";
            default: return null;
        }
    }

    string Audience(int id)
    {
        var fans = game.genres_.genres_FANS;
        if (fans == null || fans.Length == 0) return null;
        int genre = Array.IndexOf(fans, fans.Max());
        int count = fans[genre];
        if (count < 100) return null;
        int amount;
        string reason;
        switch (id)
        {
            case 36: amount = -count / 20; reason = "Бойкот из-за цен"; break;
            case 37: amount = count / 25; reason = "Фанатская выставка"; break;
            case 38:
                if (team.Length == 0) return null;
                foreach (var c in team) c.AddMotivation(-5);
                amount = -count / 50;
                reason = "Скандал в фан-клубе. Мотивация -5";
                break;
            case 39:
                amount = count / 15;
                reason = Pace("Команда проводит турнир", -25, 2);
                break;
            default: return null;
        }
        game.AddFans(amount, genre);
        int delta = fans[genre] - count;
        return delta == 0 ? (id == 39 ? reason : null) :
            $"{reason}. Поклонники {delta:+0;-0}";
    }
}
