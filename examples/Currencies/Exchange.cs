using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Currencies;

internal sealed class Exchange
{
    const string Number = @"[+-]?[0-9]+(?:[.,][0-9]{3})*(?:[.,][0-9]{1,2})?";
    static readonly Regex Price = new Regex(
        @"\$\s*(?<prefix>" + Number + @")|(?<suffix>" + Number + @")\s*\$");
    static readonly Regex Balance = new Regex(@"^(?:<color=[^>]+>)?(?<amount>" + Number + ")");
    readonly decimal rate;
    readonly string unit;
    readonly NumberFormatInfo format;
    internal bool Dollars => unit == "$";

    internal Exchange(decimal rate, string unit, bool comma)
    {
        this.rate = rate;
        this.unit = unit.Trim();
        format = new NumberFormatInfo
        {
            NumberGroupSeparator = comma ? "," : ".",
            NumberDecimalSeparator = comma ? "." : ","
        };
    }

    string ConvertNumber(string value)
    {
        int point = Math.Max(value.LastIndexOf('.'), value.LastIndexOf(','));
        bool fraction = point >= 0 && value.Length - point <= 3;
        var raw = value.Replace(".", "").Replace(",", "");
        if (fraction) raw = raw.Insert(raw.Length - (value.Length - point - 1), ".");
        if (!decimal.TryParse(raw, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var amount) || amount > long.MaxValue ||
            amount < long.MinValue) return null;
        return (value[0] == '+' ? "+" : "") + (amount * rate).ToString("#,0.##", format);
    }

    internal string Format(string source, bool hud)
    {
        if (Dollars || string.IsNullOrEmpty(source)) return source;
        if (hud)
        {
            var number = Balance.Match(source).Groups["amount"];
            if (!number.Success) return source;
            var result = ConvertNumber(number.Value);
            return result == null ? source :
                source.Remove(number.Index, number.Length).Insert(number.Index, result);
        }
        if (source.IndexOf('$') < 0) return source;
        return Price.Replace(source, match =>
        {
            bool prefix = match.Groups["prefix"].Success;
            string amount = ConvertNumber(match.Groups[prefix ? "prefix" : "suffix"].Value);
            if (amount == null) return match.Value;
            string space = unit.Length > 1 ? " " : "";
            return prefix ? unit + space + amount : amount + space + unit;
        });
    }
}
