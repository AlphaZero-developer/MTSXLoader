using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Currencies;

internal static class RateCalendar
{
    static readonly Dictionary<(string, int), decimal> rates = Read();

    static Dictionary<(string, int), decimal> Read()
    {
        var result = new Dictionary<(string, int), decimal>();
        using var reader = new StreamReader(typeof(RateCalendar).Assembly
            .GetManifestResourceStream("Currencies.Rates"));
        string line;
        while ((line = reader.ReadLine()) != null)
        {
            var fields = line.Split(' ');
            int start = int.Parse(fields[1], CultureInfo.InvariantCulture);
            for (int i = 2; i < fields.Length; i++)
            {
                decimal rate = decimal.Parse(fields[i], CultureInfo.InvariantCulture);
                if (rate <= 0) throw new InvalidDataException("Invalid rate for " + fields[0]);
                result.Add((fields[0], start + i - 2), rate);
            }
        }
        return result;
    }

    internal static int Date(mainScript main)
    {
        int date = main.year * 100 + Math.Max(1, Math.Min(12, main.month));
        return Math.Max(197601, Math.Min(202512, date));
    }

    internal static decimal Get(string code, int date)
    {
        if ((code == "BRL" && date < 199407) || (code == "UAH" && date < 199609)
            || (code == "BYN" && date < 201607)) return 0;
        if (rates.TryGetValue((code, date), out var month)) return month;
        return rates.TryGetValue((code, date / 100), out var year) ? year : 0;
    }
}
