using System;

namespace Currencies;

// Game balance anchors in local units for Bench I on normal difficulty.
internal static class PriceCalendar
{
    static readonly (int date, decimal price)[] Soviet =
    {
        (197601,82), (198001,85), (198501,90), (198801,96), (199001,108),
        (199101,126), (199201,165)
    };
    static readonly (int date, decimal price)[] Dollar =
    {
        (197601,192), (198501,218), (199501,254), (200501,302),
        (201501,362), (202001,405), (202512,470)
    };
    static readonly (int date, decimal price)[] Sterling =
    {
        (197601,94), (198501,119), (199501,154), (200501,188),
        (201501,223), (202001,251), (202512,290)
    };
    static readonly (int date, decimal price)[] Russia =
    {
        (199801,1200), (199901,2850), (200001,3600), (200501,4670),
        (201001,5650), (201501,8890), (202001,12300), (202512,18600)
    };

    static int Month(int date) => date / 100 * 12 + date % 100;
    static decimal At((int date, decimal price)[] curve, int date)
    {
        if (date <= curve[0].date) return curve[0].price;
        for (int i = 1; i < curve.Length; i++)
        {
            var end = curve[i];
            if (date > end.date) continue;
            var start = curve[i - 1];
            return start.price + (end.price - start.price) * (Month(date) - Month(start.date))
                / (Month(end.date) - Month(start.date));
        }
        return curve[curve.Length - 1].price;
    }

    internal static decimal UnitCost(string region, int date)
    {
        if (region == "USD") return At(Dollar, date);
        var rate = RateCalendar.Get(region, date);
        if (rate <= 0) return At(Dollar, date);
        if (region == "GBP") return At(Sterling, date) / rate;
        if (date <= 199201) return At(Soviet, date) / rate;
        if (date < 199207)
        {
            decimal first = 165m / RateCalendar.Get(region, 199201);
            return first + (165m - first) * (date - 199201) / 6m;
        }
        // The large monthly RUR movements are already in the exchange table.
        if (date < 199801)
            return 165m + 35m * (Month(date) - Month(199207)) / 65m;
        return At(Russia, date) / rate;
    }
}
