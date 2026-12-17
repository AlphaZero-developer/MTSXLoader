using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace CountryEras;

// Countries resolves additional IDs and slot 53 from its own language table.
// In RealismMod the original country_EN[53] is also the SDK's profile marker.
internal sealed class SdkCountries
{
    const BindingFlags Fields = BindingFlags.Static | BindingFlags.NonPublic;
    readonly Dictionary<string, string[]> names;
    internal readonly Dictionary<int, CountryNames> Rules = new(CountryNames.Native);
    internal readonly Dictionary<int, byte[]> Modern = new();
    internal readonly int Kazakhstan;

    internal SdkCountries(int count, Action<string> log)
    {
        if (count <= 64) return;
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.GetName().Name is not ("Mgs.Player" or "Countries")) continue;
            var type = assembly.GetType("Mgs.Host.WorldCountries");
            if (type?.GetField("Codes", Fields)?.GetValue(null) is not string[] codes ||
                codes.Length != count || codes[53] != "cl" ||
                type.GetField("Names", Fields)?.GetValue(null) is not
                    Dictionary<string, string[]> table) continue;
            names = table;
            foreach (var rule in CountryNames.Additional)
            {
                int id = Array.IndexOf(codes, rule.Code);
                if (id >= 64 && names.ContainsKey(rule.Code)) Rules.Add(id, rule);
            }
            Kazakhstan = Array.IndexOf(codes, "kz");
            ReadIcons(assembly, codes);
            return;
        }
        log("Extended countries unavailable: WorldCountries.Codes or Names not found");
    }

    // The SDK packs the original 48 x 36 PNGs in ordinal code order.
    void ReadIcons(Assembly assembly, string[] codes)
    {
        using var stream = assembly.GetManifestResourceStream("Mgs.CountryFlags");
        if (stream == null) return;
        using var reader = new BinaryReader(stream);
        foreach (var code in names.Keys.OrderBy(x => x, StringComparer.Ordinal))
        {
            int length = reader.ReadInt32();
            if (length <= 0 || length > stream.Length - stream.Position) return;
            int id = Array.IndexOf(codes, code, 64);
            if (id >= 64 && Rules.ContainsKey(id)) Modern[id] = reader.ReadBytes(length);
            else stream.Position += length;
        }
    }

    internal static bool IsKazakhstan(textScript text) =>
        text.country_EN?.Length == 64 && text.country_EN[53]?.Trim() == "Казахстан";

    internal void Apply(textScript text, int language, int year, List<Action> undo,
        Action<int, string> replaceFlag)
    {
        var local = language == 0 ? text.country_EN : text.country_RU;
        bool russian = language == 9 || (local?.Length >= 2 &&
            local[0]?.Trim() == "США" && local[1]?.Trim() == "Япония");
        foreach (var pair in Rules)
        {
            int id = pair.Key;
            var rule = pair.Value;
            if (id == 53 && names != null) continue;
            var values = id < 64 ? local : names[rule.Code];
            int index = id < 64 ? id : russian ? 10 : 1;
            if (values == null || index >= values.Length) continue;
            var original = values[index];
            var alias = rule.Historical(original, year, out var flag);
            if (alias == null) continue;
            values[index] = alias;
            undo.Add(() => { if (values[index] == alias) values[index] = original; });
            if (flag != null) replaceFlag(id, flag);
        }
    }
}
