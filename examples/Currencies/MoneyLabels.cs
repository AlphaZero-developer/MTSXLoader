using System.Collections.Generic;
using System.Reflection;

namespace Currencies;

internal sealed class MoneyLabels
{
    const int Unit = 7;
    readonly List<(string[] table, int index, string before, string after)> edits = new();

    internal void Restore()
    {
        foreach (var e in edits)
            if (e.table[e.index] == e.after) e.table[e.index] = e.before;
        edits.Clear();
    }

    internal void Apply(textScript words, string unit)
    {
        Restore();
        if (unit == "$") return;
        // GetMoney reads entry 7. A few cost descriptions contain literal amounts.
        foreach (var field in typeof(textScript).GetFields(BindingFlags.Instance | BindingFlags.Public))
        {
            if (!field.Name.StartsWith("text_") || field.FieldType != typeof(string[])) continue;
            var table = (string[])field.GetValue(words);
            if (table == null || table.Length <= Unit || table[Unit]?.Trim() != "$") continue;
            for (int i = 0; i < table.Length; i++)
            {
                string before = table[i];
                if (before == null || before.IndexOf('$') < 0) continue;
                string after = i == Unit ? unit : ReplaceAmounts(before, unit.Trim());
                if (after == before) continue;
                edits.Add((table, i, before, after));
                table[i] = after;
            }
        }
    }

    static string ReplaceAmounts(string value, string unit)
    {
        for (int i = value.Length - 1; i >= 0; i--)
        {
            if (value[i] != '$') continue;
            bool prefix = i + 1 < value.Length && char.IsDigit(value[i + 1]);
            bool suffix = i > 0 && char.IsDigit(value[i - 1]);
            if (prefix || suffix)
                value = value.Remove(i, 1).Insert(i, unit.Length == 1 ? unit :
                    prefix ? unit + " " : " " + unit);
        }
        return value;
    }
}
