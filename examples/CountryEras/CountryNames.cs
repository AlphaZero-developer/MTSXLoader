using System.Collections.Generic;

namespace CountryEras;

internal sealed class CountryNames
{
    internal static readonly Dictionary<int, CountryNames> Native = new()
    {
        [5] = new("Германия", "Germany", "ФРГ", "West Germany"),
        [11] = new("Польша", "Poland", "ПНР", "Polish People's Republic"),
        [23] = new("Венгрия", "Hungary", "ВНР", "Hungarian People's Republic"),
        [8] = new("Россия", "Russia", "СССР", "USSR", "su"),
        [19] = new("Украина", "Ukraine", "Украинская ССР", "Ukrainian SSR", "ua"),
        [20] = new("Чехия", "Czech Republic", "cz",
            (1990, "Чешская СР", "Czech Socialist Republic", "cs-flag"),
            (1993, "Чешская Республика", "Czech Republic", "cs-cz")),
        [21] = new("Словакия", "Slovakia", "sk",
            (1990, "Словацкая СР", "Slovak Socialist Republic", "cs-sk"),
            (1993, "Словацкая Республика", "Slovak Republic", "cs-sk")),
        [39] = new("Грузия", "Georgia", "Грузинская ССР", "Georgian SSR", "ge"),
        [53] = new("Казахстан", "Kazakhstan", "Казахская ССР", "Kazakh SSR", "kz"),
        [57] = new("Эстония", "Estonia", "Эстонская ССР", "Estonian SSR", "ee"),
        [58] = new("Латвия", "Latvia", "Латвийская ССР", "Latvian SSR", "lv"),
        [59] = new("Литва", "Lithuania", "Литовская ССР", "Lithuanian SSR", "lt"),
        [60] = new("Армения", "Armenia", "Армянская ССР", "Armenian SSR", "am"),
        [61] = new("Азербайджан", "Azerbaijan", "Азербайджанская ССР", "Azerbaijan SSR", "az"),
        [62] = new("Словения", "Slovenia", "si",
            (1990, "СР Словения", "SR Slovenia", "yu-si"),
            (1991, "Республика Словения", "Republic of Slovenia", "yu-si")),
        [63] = new("Хорватия", "Croatia", "hr",
            (1990, "СР Хорватия", "SR Croatia", "yu-hr"),
            (1991, "Республика Хорватия", "Republic of Croatia", "hr-1990"))
    };

    internal static readonly CountryNames[] Additional =
    {
        new("Беларусь", "Belarus", "Белорусская ССР", "Byelorussian SSR", "by"),
        new("Кыргызстан", "Kyrgyzstan", "Киргизская ССР", "Kirghiz SSR", "kg"),
        new("Молдова", "Moldova", "Молдавская ССР", "Moldavian SSR", "md"),
        new("Таджикистан", "Tajikistan", "Таджикская ССР", "Tajik SSR", "tj"),
        new("Туркменистан", "Turkmenistan", "Туркменская ССР", "Turkmen SSR", "tm"),
        new("Узбекистан", "Uzbekistan", "Узбекская ССР", "Uzbek SSR", "uz"),
        new("Босния и Герцеговина", "Bosnia & Herzegovina", "ba",
            (1992, "СР Босния и Герцеговина", "SR Bosnia and Herzegovina", "yu-ba")),
        new("Северная Македония", "North Macedonia", "mk",
            (1991, "СР Македония", "SR Macedonia", "yu-mk")),
        new("Сербия", "Serbia", "rs",
            (1990, "СР Сербия", "SR Serbia", "yu-rs-me"),
            (1992, "Республика Сербия", "Republic of Serbia", "yu-rs-me"),
            (2004, "Республика Сербия", "Republic of Serbia", "rs-1992"),
            (2006, "Республика Сербия", "Republic of Serbia", "rs-2004")),
        new("Черногория", "Montenegro", "me",
            (1991, "СР Черногория", "SR Montenegro", "yu-rs-me"),
            (1993, "Республика Черногория", "Republic of Montenegro", "yu-rs-me"),
            (2004, "Республика Черногория", "Republic of Montenegro", "me-1993"),
            (2006, "Республика Черногория", "Republic of Montenegro", null)),
        Native[53]
    };

    internal readonly string Code;
    readonly string ru, en;
    readonly (int Until, string Ru, string En, string Flag)[] periods;

    CountryNames(string ru, string en, string oldRu, string oldEn, string code = null)
        : this(ru, en, code, (code == null ? 1990 : 1991, oldRu, oldEn, code)) { }

    // Until is exclusive. A null flag keeps the game's own image during that period.
    CountryNames(string ru, string en, string code,
        params (int Until, string Ru, string En, string Flag)[] periods)
    {
        this.ru = ru;
        this.en = en;
        this.periods = periods;
        Code = code;
    }

    internal string Historical(string current, int year, out string flag)
    {
        flag = null;
        if (year < 1976) return null;
        string name = current?.Trim();
        if (name != ru && name != en) return null;
        foreach (var period in periods)
        {
            if (year >= period.Until) continue;
            flag = period.Flag;
            return name == ru ? period.Ru : period.En;
        }
        return null;
    }
}
