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
        [39] = new("Грузия", "Georgia", "Грузинская ССР", "Georgian SSR", "ge"),
        [53] = new("Казахстан", "Kazakhstan", "Казахская ССР", "Kazakh SSR", "kz"),
        [57] = new("Эстония", "Estonia", "Эстонская ССР", "Estonian SSR", "ee"),
        [58] = new("Латвия", "Latvia", "Латвийская ССР", "Latvian SSR", "lv"),
        [59] = new("Литва", "Lithuania", "Литовская ССР", "Lithuanian SSR", "lt"),
        [60] = new("Армения", "Armenia", "Армянская ССР", "Armenian SSR", "am"),
        [61] = new("Азербайджан", "Azerbaijan", "Азербайджанская ССР", "Azerbaijan SSR", "az")
    };

    internal static readonly CountryNames[] Additional =
    {
        new("Беларусь", "Belarus", "Белорусская ССР", "Byelorussian SSR", "by"),
        new("Кыргызстан", "Kyrgyzstan", "Киргизская ССР", "Kirghiz SSR", "kg"),
        new("Молдова", "Moldova", "Молдавская ССР", "Moldavian SSR", "md"),
        new("Таджикистан", "Tajikistan", "Таджикская ССР", "Tajik SSR", "tj"),
        new("Туркменистан", "Turkmenistan", "Туркменская ССР", "Turkmen SSR", "tm"),
        new("Узбекистан", "Uzbekistan", "Узбекская ССР", "Uzbek SSR", "uz"),
        Native[53]
    };

    internal readonly string Code;
    readonly string ru, en, oldRu, oldEn;

    CountryNames(string ru, string en, string oldRu, string oldEn, string code = null)
    {
        this.ru = ru;
        this.en = en;
        this.oldRu = oldRu;
        this.oldEn = oldEn;
        Code = code;
    }

    internal string Historical(string current, int year)
    {
        if (year < 1976 || year >= (Code == null ? 1990 : 1991)) return null;
        string name = current?.Trim();
        return name == ru ? oldRu : name == en ? oldEn : null;
    }
}
