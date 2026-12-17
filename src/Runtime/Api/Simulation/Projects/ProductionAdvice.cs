using System;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Mgs.ModApi.AI;

namespace Mgs.ModApi;

public sealed partial class ProductionPolicy
{
    internal int Options(ProductionContext studio)
    {
        if (!studio.Valid) throw new ArgumentException("Invalid production inputs");
        if (Genre != -1 && Genre != studio.Genre) return 0;
        return Encode(spec, input, studio);
    }

    internal string Prompt(ProductionContext studio, int mask)
    {
        var b = new StringBuilder();
        b.Append(FormattableString.Invariant(
            $"Plan production. Year {studio.Year}. Cap {Cap}. Available tier:size:marketing:total:"));
        for (int i = 0; i < spec.Choices.Count; i++)
        {
            if ((mask & (1 << i)) == 0) continue;
            var p = spec.Projects[i];
            long total = (long)studio.SizeCost(p.Size) + p.Marketing;
            b.Append(FormattableString.Invariant($" {spec.Choices[i]}:{p.Size}:{p.Marketing}:{total}"));
        }
        b.Append(". Choose affordable project tiers, balancing scale and marketing against studio reputation.");
        b.Append(" Return exactly nine comma-separated tier IDs, no prose. Order: standard, mobile, arcade.");
        b.Append(" Within each format: stars below 2, 2 to below 4, 4 or more. Use -1 to defer to local AI.");
        return b.ToString();
    }

    internal int[] ParseAdvice(string reply, int mask)
    {
        if (reply == null || reply.Length > 128) return null;
        var parts = reply.Split(',');
        if (parts.Length != 9) return null;
        int[] indexes = new int[9];
        for (int i = 0; i < parts.Length; i++)
        {
            string word = parts[i].Trim();
            if (word == "-1") { indexes[i] = -1; continue; }
            if (!int.TryParse(word, NumberStyles.None, CultureInfo.InvariantCulture, out int id)) return null;
            int index = spec.Choices.IndexOf(id);
            if (index < 0 || (mask & (1 << index)) == 0) return null;
            indexes[i] = index;
        }
        return indexes;
    }

    internal (int Tier, ProductionPlan Plan)? Suggested(ProductionContext studio, int[] indexes)
    {
        if (indexes == null || (Genre != -1 && Genre != studio.Genre)) return null;
        int offset = studio.Mode == PlatformMode.Mobile ? 3 : studio.Mode == PlatformMode.Arcade ? 6 : 0;
        int i = indexes[offset + (studio.Stars < 2 ? 0 : studio.Stars < 4 ? 1 : 2)];
        if (i < 0) return null;
        var p = spec.Projects[i];
        var plan = new ProductionPlan(p.Size, p.Marketing);
        if (!studio.Allows(plan) || studio.Total(plan) > Cap) return null;
        return (spec.Choices[i], plan);
    }

    public (string Prompt, int Tier, ProductionPlan Plan, string Source) PreviewAdvice(
        ProductionContext studio, string reply = null)
    {
        int mask = Options(studio);
        if (mask == 0) throw new ArgumentException("No plan for this genre and budget");
        bool multiple = (mask & (mask - 1)) != 0;
        var prompt = multiple ? Prompt(studio, mask) : "";
        var advice = multiple ? ParseAdvice(reply, mask) : null;
        var pick = Suggested(studio, advice);
        if (pick.HasValue) return (prompt, pick.Value.Tier, pick.Value.Plan, "model");
        var local = Decide(studio).Value;
        string source = multiple && reply != null && advice == null ? "fallback" : "local";
        return (prompt, local.Tier, local.Plan, source);
    }

    public async Task<(int Tier, ProductionPlan Plan, string Source)> PreviewAdviceAsync(
        ProductionContext studio, ITextModel model, CancellationToken token)
    {
        if (model == null) throw new ArgumentNullException(nameof(model));
        token.ThrowIfCancellationRequested();
        var local = PreviewAdvice(studio);
        if (local.Prompt.Length == 0) return (local.Tier, local.Plan, local.Source);
        string reply = await model.CompleteAsync(local.Prompt, token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        var result = PreviewAdvice(studio, reply ?? "");
        return (result.Tier, result.Plan, result.Source);
    }
}
