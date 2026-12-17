using System;
using System.Globalization;
using System.Text;
using Mgs.Content;

namespace Mgs.ModApi;

public readonly struct AgentTraits
{
    public readonly int Risk, Loyalty, Scale, Pace;
    internal AgentTraits(int risk, int loyalty, int scale, int pace)
    {
        Risk = risk;
        Loyalty = loyalty;
        Scale = scale;
        Pace = pace;
    }
}

public readonly struct AgentResult
{
    public readonly int Game, Genre, Topic, Review, Week;
    public readonly long Profit;
    public AgentResult(int game, int genre, int topic, int review, int week = 0, long profit = 0)
    {
        Game = game;
        Genre = genre;
        Topic = topic;
        Review = review;
        Week = week;
        Profit = profit;
    }
    internal bool Valid => Game >= 0 && Genre >= 0 && Genre <= 65535 && Review >= 0 && Review <= 100 && Week >= 0;
    internal float Reward => (Review - 60) / 50f + (Week > 0 ? Math.Sign(Profit) * .55f : 0);
}

internal sealed class AgentMemory
{
    internal readonly AgentTraits Traits;
    readonly AgentForecast forecast = new();
    bool stale;
    internal float Predict(int genre, int topic = -1)
    {
        if (stale) forecast.Fit(Games, Count);
        stale = false;
        return forecast.Predict(genre, topic);
    }
    internal readonly AgentResult[] Games;
    internal int Count, Attempts;
    internal bool Dirty;
    internal AgentMemory(ContentPack.AgentSpec config, int id)
    {
        Games = new AgentResult[config.Memory];
        if (config.Overrides.TryGetValue(id, out var t))
            Traits = new AgentTraits(t.Risk, t.Loyalty, t.Scale, t.Pace);
        else
        {
            uint state = unchecked((uint)(id * 1664525 + config.Seed + 1013904223));
            int Next()
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                return (int)(state % 101);
            }
            Traits = new AgentTraits(Next(), Next(), Next(), Next());
        }
    }

    internal void Remember(AgentResult item)
    {
        if (!item.Valid) return;
        for (int i = 0; i < Count; i++)
            if (Games[i].Game == item.Game)
            {
                if (item.Week > Games[i].Week) { Games[i] = item; Dirty = stale = true; }
                return;
            }
        if (item.Week > 0) return;
        if (Count < Games.Length) Count++;
        Array.Copy(Games, 0, Games, 1, Count - 1);
        Games[0] = item;
        Attempts = 0;
        Dirty = stale = true;
    }

    internal float Experience(int genre = -1)
    {
        float total = 0, weight = 1, divisor = 0;
        for (int i = 0; i < Count; i++)
        {
            if (genre < 0 || Games[i].Genre == genre)
            {
                total += weight * Games[i].Reward;
                divisor += weight;
            }
            weight *= .72f;
        }
        return divisor > 0 ? Math.Max(-1, Math.Min(1, total / divisor)) : 0;
    }

    internal string Encode()
    {
        var b = new StringBuilder("v1|").Append(Attempts.ToString(CultureInfo.InvariantCulture));
        for (int i = 0; i < Count; i++)
        {
            var r = Games[i];
            b.Append(FormattableString.Invariant($"|{r.Game},{r.Genre},{r.Topic},{r.Review},{r.Week},{r.Profit}"));
        }
        return b.ToString();
    }

    internal bool Restore(string raw)
    {
        if (raw.Length == 0) return true;
        if (raw.Length > 4096) return false;
        var rows = raw.Split('|');
        bool Int(string s, out int x) => int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out x);
        if (rows.Length < 2 || rows.Length > 34 || rows[0] != "v1" ||
            !Int(rows[1], out int attempts) || attempts < 0 || attempts > 1000000) return false;
        int n = Math.Min(Games.Length, rows.Length - 2);
        for (int i = 0; i < n; i++)
        {
            var parts = rows[i + 2].Split(',');
            if (parts.Length != 6 || !Int(parts[0], out int id) || !Int(parts[1], out int genre) ||
                !Int(parts[2], out int topic) || !Int(parts[3], out int review) || !Int(parts[4], out int week) ||
                !long.TryParse(parts[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out long profit)) return false;
            Games[i] = new AgentResult(id, genre, topic, review, week, profit);
            if (!Games[i].Valid) return false;
        }
        stale = true;
        Count = n;
        Attempts = attempts;
        return true;
    }
}
