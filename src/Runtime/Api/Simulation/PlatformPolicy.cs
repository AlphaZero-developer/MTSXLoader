using System;
using Mgs.Content;
using Mgs.ModApi.AI;

namespace Mgs.ModApi;

public enum PlatformMode { Standard = 0, Exclusive = 1, Retro = 3, Arcade = 4, Mobile = 5 }

public readonly struct PlatformContext
{
    public readonly int Studio, Genre, Year, Speed;
    public readonly float Stars;
    public readonly bool Publisher, MobileUnlocked;

    public PlatformContext(int studio, int genre, int year, float stars, int speed,
        bool publisher, bool mobileUnlocked)
    {
        Studio = studio;
        Genre = genre;
        Year = year;
        Stars = stars;
        Speed = speed;
        Publisher = publisher;
        MobileUnlocked = mobileUnlocked;
    }

    public bool Valid => Genre >= 0 && Genre <= 65535 && Year >= 1 && Year <= 9999 &&
        Stars >= 0 && Stars <= 5 && Speed >= 0 && Speed <= 2;

    public bool Allows(PlatformMode mode) => mode switch
    {
        PlatformMode.Standard or PlatformMode.Exclusive => true,
        PlatformMode.Retro => Year > 1995,
        PlatformMode.Arcade => Publisher,
        PlatformMode.Mobile => Publisher && MobileUnlocked,
        _ => false
    };
}

public sealed partial class Context
{
    public Func<PlatformContext, PlatformMode, PlatformMode> ChoosePlatform { get; set; }
    internal readonly Timing PlatformTime = new();
}

public sealed partial class Runtime
{
    public bool HasPlatforms
    {
        get
        {
            foreach (var c in contexts) if (c.ChoosePlatform != null) return true;
            return false;
        }
    }

    public PlatformMode PickPlatform(PlatformContext studio, PlatformMode current)
    {
        if (!studio.Valid || !studio.Allows(current)) return current;
        foreach (var c in contexts)
        {
            if (c.ChoosePlatform == null) continue;
            long start = Profiling ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            try
            {
                var next = c.ChoosePlatform(studio, current);
                if (!studio.Allows(next)) throw new ArgumentOutOfRangeException("mode");
                current = next;
            }
            catch (Exception ex) { c.ChoosePlatform = null; Fault(c, "ChoosePlatform", ex); }
            if (Profiling) c.PlatformTime.Sample(start);
        }
        return current;
    }
}

public sealed class PlatformPolicy
{
    readonly ContentPack.Strategy spec;
    readonly DensePolicy policy;
    readonly float[] input = new float[5], hidden, scores;
    public int Genre => spec.PlatformGenre;

    internal PlatformPolicy(ContentPack.Strategy strategy)
    {
        spec = strategy;
        policy = new DensePolicy(5, spec.Hidden.ToArray(), spec.Bias.ToArray(),
            spec.Output.ToArray(), spec.Scores.ToArray());
        hidden = new float[policy.Hidden];
        scores = new float[policy.Outputs];
    }

    public static PlatformPolicy Load(string file) =>
        new(ContentPack.Read(file).Platforms ?? throw new ArgumentException("Expected Platforms"));

    internal static int Encode(ContentPack.Strategy spec, float[] features, PlatformContext studio)
    {
        features[0] = Math.Max(0, Math.Min(1, (studio.Year - 1970) / 100f));
        features[1] = studio.Stars / 5f;
        features[2] = studio.Speed / 2f;
        features[3] = studio.Publisher ? 1 : 0;
        features[4] = studio.MobileUnlocked ? 1 : 0;
        int mask = 0;
        for (int i = 0; i < spec.Choices.Count; i++)
            if (studio.Allows((PlatformMode)spec.Choices[i])) mask |= 1 << i;
        return mask;
    }

    public PlatformMode? Decide(PlatformContext studio)
    {
        if (!studio.Valid) throw new ArgumentException("Invalid studio");
        if (Genre != -1 && Genre != studio.Genre) return null;
        int mask = Encode(spec, input, studio);
        policy.Decide(input, hidden, scores);
        int best = -1;
        for (int i = 0; i < scores.Length; i++)
            if ((mask & (1 << i)) != 0 && (best < 0 || scores[i] > scores[best])) best = i;
        return (PlatformMode)spec.Choices[best];
    }

    internal void Attach(Context c) => c.ChoosePlatform = (studio, current) =>
    {
        if (Decide(studio) is not PlatformMode mode) return current;
        c.Recording?.Platforms(c.Id, spec, studio, mode);
        return mode;
    };
}
