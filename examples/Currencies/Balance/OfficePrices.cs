using System;
using System.Collections.Generic;
using UnityEngine;

namespace Currencies;

internal sealed class OfficePrices
{
    readonly Dictionary<int, (objectScript template, int original, int adjusted)> prices = new();
    GameObject[] catalog;
    int country, date, level;
    string region;

    // RealismMod furniture IDs. Never price from a translated label or a display preference.
    static int Percent(int id, string region) => id switch
    {
        >= 25 and <= 27 => region == "RUB" ? 9 : region == "GBP" ? 14 : 16,
        3 or 4 or 44 or 49 or >= 7 and <= 9 or >= 12 and <= 16 or
            >= 170 and <= 174 => region == "RUB" ? 12 : region == "GBP" ? 20 : 22,
        >= 28 and <= 31 or >= 33 and <= 35 or >= 40 and <= 42 or 47 or
            >= 69 and <= 71 or 79 or 80 or >= 108 and <= 110 or
            >= 155 and <= 163 => region == "RUB" ? 24 : region == "GBP" ? 32 : 35,
        _ => 0
    };

    internal static int Price(int id, int original, string region, int difficulty, int date)
    {
        int percent = Percent(id, region);
        if (percent == 0 || original <= 0 || (uint)difficulty > 6) return original;
        // Level 2 is normal. Steps of five percent keep adjacent levels close.
        decimal scaled = original * (decimal)percent * (90 + difficulty * 5)
            * PriceCalendar.UnitCost(region, date) / (1200m * Percent(25, region) * 100m);
        return (int)Math.Max(1m, Math.Min(original, Math.Round(scaled, MidpointRounding.AwayFromZero)));
    }

    internal void Refresh(mainScript main)
    {
        if (!main.officeLoaded || main.multiplayer || !main.mapScript_ ||
            main.mapScript_.prefabsInventar == null)
        {
            if (catalog != null) Restore(main);
            return;
        }
        var items = main.mapScript_.prefabsInventar;
        int local = StudioCurrency.Country(main);
        int current = RateCalendar.Date(main);
        if (catalog == items && date == current && country == local &&
            level == main.difficulty) return;
        string next = StudioCurrency.Resolve(local, main.year);
        Restore(main);
        if (local < 0 || items.Length <= 27) return;
        catalog = items;
        country = local;
        date = current;
        level = main.difficulty;
        region = next;
        for (int id = 0; id < items.Length; id++)
        {
            if (!items[id] || Percent(id, region) == 0) continue;
            var obj = items[id].GetComponent<objectScript>();
            if (!obj || obj.preis <= 0) continue;
            int price = Price(id, obj.preis, region, level, date);
            prices.Add(id, (obj, obj.preis, price));
            obj.preis = price;
        }
        // Restored furniture must use the same resale basis as newly placed furniture.
        SyncPlaced(main, false);
    }

    void SyncPlaced(mainScript main, bool restore)
    {
        if (!main || main.arrayObjectScripts == null) return;
        foreach (var obj in main.arrayObjectScripts)
        {
            if (!obj || !prices.TryGetValue(obj.typ, out var item)) continue;
            if (obj.preis == (restore ? item.adjusted : item.original))
                obj.preis = restore ? item.original : item.adjusted;
        }
    }

    internal void Restore(mainScript main)
    {
        if (catalog == null) return;
        SyncPlaced(main, true);
        foreach (var item in prices.Values)
            if (item.template && item.template.preis == item.adjusted)
                item.template.preis = item.original;
        prices.Clear();
        catalog = null;
    }
}
