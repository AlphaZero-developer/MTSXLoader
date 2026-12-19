using System;
using System.Reflection;

namespace Currencies;

internal static class StudioCurrency
{
    // Native publisher IDs, independent of the order of the translated picker.
    static readonly string[] Native = ("us jp gb cn kr de fr ca ru es it pl se au at fi " +
        "ch tr nl ua cz sk mx hu br pt ar ro th ph bg dk eg gr in il nz no pk ge ie za " +
        "ir my is id co be lu bd vn pe ve cl et ng ke ee lv lt am az si hr").Split(' ');
    static string[] extended;

    internal static int Country(mainScript main)
    {
        var studio = main.myPubS_;
        if (!studio || studio.myID != main.myID) return -1;
        int id = studio.country;
        if (id == 53 && main.tS_ && main.tS_.country_EN?.Length == 64 &&
            main.tS_.country_EN[53]?.Trim() == "Казахстан") return 65;
        return id;
    }

    static string[] Countries()
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.GetName().Name is not ("Countries" or "Mgs.Player")) continue;
            var type = assembly.GetType("Mgs.Host.WorldCountries");
            var field = type?.GetField("Codes", BindingFlags.Static | BindingFlags.NonPublic);
            if (field?.GetValue(null) is string[] codes && codes.Length > 65 &&
                codes[8] == "ru" && codes[65] == "kz") return codes;
        }
        return Native;
    }

    internal static string Resolve(int id, int year)
    {
        var table = id < Native.Length ? Native : extended ??= Countries();
        string code = id >= 0 && id < table.Length ? table[id] : "";
        if (year <= 1991 && code is "ua" or "by" or "kz" or "kg" or "uz" or "tm" or
            "tj" or "az" or "am" or "ge" or "md" or "ee" or "lv" or "lt") return "RUB";

        return code switch
        {
            "ru" or "su" => "RUB",
            "gb" or "im" or "je" or "gg" => "GBP",
            _ => "USD"
        };
    }
}
