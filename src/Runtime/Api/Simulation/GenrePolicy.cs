using System;
using Mgs.Content;
using Mgs.ModApi.AI;

namespace Mgs.ModApi;

// A read-only view over the live market for the duration of a callback.
public readonly struct GenreMarket
{
    readonly bool[] unlocked;
    readonly float[] popularity;
    readonly int[] saturation;
    public int Count => unlocked?.Length ?? 0;

    public GenreMarket(bool[] unlocked, float[] popularity, int[] saturation)
    {
        this.unlocked = unlocked;
        this.popularity = popularity;
        this.saturation = saturation;
    }

    public bool TryGet(int id, out float demand, out int supply)
    {
        demand = 0;
        supply = 0;
        if (id < 0 || id >= Count || !unlocked[id] || popularity == null || saturation == null ||
            id >= popularity.Length || id >= saturation.Length || saturation[id] < 0 ||
            !(popularity[id] >= 0 && popularity[id] <= 100)) return false;
        demand = popularity[id];
        supply = saturation[id];
        return true;
    }
}

public sealed partial class Context
{
    public Func<Rival, GenreMarket, int, int> ChooseGenre { get; set; }
    internal readonly Timing GenreTime = new();
}

public sealed partial class Runtime
{
    public int PickGenre(Rival npc, GenreMarket market, int original)
    {
        if (!npc.Developer || npc.Owner != -1 || !market.TryGet(original, out _, out _))
            return original;
        int choice = original;
        foreach (var c in contexts)
        {
            if (c.ChooseGenre == null) continue;
            long start = Profiling ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            try
            {
                int next = c.ChooseGenre(npc, market, choice);
                if (!market.TryGet(next, out _, out _))
                    throw new ArgumentException("Unavailable genre");
                choice = next;
            }
            catch (Exception ex) { c.ChooseGenre = null; Fault(c, "ChooseGenre", ex); }
            if (Profiling) c.GenreTime.Sample(start);
        }
        return choice;
    }
}

public sealed class GenrePolicy
{
    readonly ContentPack.Strategy spec;
    readonly DensePolicy policy;
    readonly float[] input = new float[5], hidden, scores = new float[2];
    readonly int accept;
    public int Favorite => spec.Favorite;
    public int[] Candidates => spec.Candidates.ToArray();

    internal GenrePolicy(ContentPack.Strategy strategy)
    {
        spec = strategy;
        policy = new DensePolicy(5, spec.Hidden.ToArray(), spec.Bias.ToArray(),
            spec.Output.ToArray(), spec.Scores.ToArray());
        hidden = new float[policy.Hidden];
        accept = spec.Choices.IndexOf(1);
    }

    public static GenrePolicy Load(string file) =>
        new(ContentPack.Read(file).Market ?? throw new ArgumentException("Expected Market"));

    internal static void Encode(float[] features, float popularity, int saturation,
        bool favorite, bool current, bool mobile)
    {
        features[0] = popularity / 100f;
        features[1] = Math.Min(1, saturation / 10f);
        features[2] = favorite ? 1 : 0;
        features[3] = current ? 1 : 0;
        features[4] = mobile ? 1 : 0;
    }

    internal float Margin(float[] features)
    {
        policy.Decide(features, hidden, scores);
        return scores[accept] - scores[1 - accept];
    }

    public float Rate(float popularity, int saturation, bool favorite, bool current, bool mobile)
    {
        if (!(popularity >= 0 && popularity <= 100) || saturation < 0)
            throw new ArgumentException("Invalid market");
        Encode(input, popularity, saturation, favorite, current, mobile);
        return Margin(input);
    }

    public int Choose(int favorite, int current, bool mobile, GenreMarket market) =>
        Select(favorite, current, mobile, market, null);

    int Select(int favorite, int current, bool mobile, GenreMarket market, Context c)
    {
        if ((Favorite >= 0 && Favorite != favorite) || !market.TryGet(current, out _, out _))
            return current;
        float best = 0;
        int result = current;
        foreach (int id in spec.Candidates)
        {
            if (!market.TryGet(id, out float pop, out int saturation)) continue;
            float margin = Rate(pop, saturation, id == favorite, id == current, mobile);
            c?.Recording?.Candidate(c.Id, input, pop, saturation, margin > 0);
            if (margin > best || (id == current && margin == best))
            {
                result = id;
                best = margin;
            }
        }
        return result;
    }

    internal void Attach(Context c) => c.ChooseGenre = (npc, market, current) =>
        Select(npc.Genre, current, npc.MobileOnly, market, c);
}
