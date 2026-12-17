using System;
using Mgs.Content;
using Mgs.ModApi.AI;

namespace Mgs.ModApi;

public enum GameFormat { Standard, Mobile, Arcade }

public readonly struct PriceContext
{
    public readonly int Game, Developer, Publisher, Genre, Review, Size, Saturation;
    public readonly float Hype, Popularity;
    public readonly GameFormat Format;

    public PriceContext(int game, int developer, int publisher, int genre, int review, int size,
        float hype, float popularity, int saturation, GameFormat format)
    {
        Game = game;
        Developer = developer;
        Publisher = publisher;
        Genre = genre;
        Review = review;
        Size = size;
        Hype = hype;
        Popularity = popularity;
        Saturation = saturation;
        Format = format;
    }

    public bool Valid => Genre >= 0 && Genre <= 65535 && Review >= 0 && Review <= 100 &&
        Size >= 0 && Size <= 255 && Hype >= 0 && Hype <= 100 &&
        Popularity >= 0 && Popularity <= 100 && Saturation >= 0 &&
        Format >= GameFormat.Standard && Format <= GameFormat.Arcade;

    public bool Allows(int price) => Format switch
    {
        GameFormat.Standard => price >= 1 && price <= 99,
        GameFormat.Mobile => price >= 1 && price <= 5,
        GameFormat.Arcade => price >= 500 && price <= 1500,
        _ => false
    };
}

public readonly struct PriceTier
{
    public readonly int Id, Standard, Mobile, Arcade;

    internal PriceTier(int id, (int Standard, int Mobile, int Arcade) row)
    {
        Id = id;
        Standard = row.Standard;
        Mobile = row.Mobile;
        Arcade = row.Arcade;
    }

    public int For(GameFormat format) => format switch
    {
        GameFormat.Standard => Standard,
        GameFormat.Mobile => Mobile,
        GameFormat.Arcade => Arcade,
        _ => throw new ArgumentOutOfRangeException(nameof(format))
    };
}

public sealed partial class Context
{
    public Func<PriceContext, int, int> SetPrice { get; set; }
    internal readonly Timing PriceTime = new();
}

public sealed partial class Runtime
{
    public bool HasPricing
    {
        get
        {
            foreach (var c in contexts) if (c.SetPrice != null) return true;
            return false;
        }
    }

    public int Price(PriceContext game, int original)
    {
        if (!game.Valid || !game.Allows(original)) return original;
        int price = original;
        foreach (var c in contexts)
        {
            if (c.SetPrice == null) continue;
            long start = Profiling ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            try
            {
                int next = c.SetPrice(game, price);
                if (!game.Allows(next)) throw new ArgumentOutOfRangeException("price");
                price = next;
            }
            catch (Exception ex) { c.SetPrice = null; Fault(c, "SetPrice", ex); }
            if (Profiling) c.PriceTime.Sample(start);
        }
        return price;
    }
}

public sealed class PricingPolicy
{
    readonly ContentPack.Strategy spec;
    readonly DensePolicy policy;
    readonly float[] input = new float[5], hidden, scores;
    public int Genre => spec.PriceGenre;

    internal PricingPolicy(ContentPack.Strategy strategy)
    {
        spec = strategy;
        policy = new DensePolicy(5, spec.Hidden.ToArray(), spec.Bias.ToArray(),
            spec.Output.ToArray(), spec.Scores.ToArray());
        hidden = new float[policy.Hidden];
        scores = new float[policy.Outputs];
    }

    public static PricingPolicy Load(string file) =>
        new(ContentPack.Read(file).Pricing ?? throw new ArgumentException("Expected Pricing"));

    internal static void Encode(float[] features, PriceContext game)
    {
        features[0] = game.Review / 100f;
        features[1] = Math.Min(1, game.Size / 5f);
        features[2] = game.Hype / 100f;
        features[3] = game.Popularity / 100f;
        features[4] = Math.Min(1, game.Saturation / 10f);
    }

    public PriceTier? Decide(PriceContext game)
    {
        if (!game.Valid) throw new ArgumentException("Invalid game data");
        if (Genre != -1 && Genre != game.Genre) return null;
        Encode(input, game);
        int i = policy.Decide(input, hidden, scores);
        return new PriceTier(spec.Choices[i], spec.Prices[i]);
    }

    internal void Attach(Context c) => c.SetPrice = (game, current) =>
    {
        if (Decide(game) is not PriceTier tier) return current;
        c.Recording?.Pricing(c.Id, input, game, tier.Id);
        return tier.For(game.Format);
    };
}
