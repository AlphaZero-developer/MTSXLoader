using System;
using System.Collections.Generic;
using Mgs.Economy;
using Bus = Mgs.Economy.Economy;

namespace Mgs.Host;

public static class EconomyBridge
{
    static Bus.Week current;
    static readonly Dictionary<int, Listing> rows = new();
    static Sale sale;
    static int warnings, fans;
    static long money;
    static bool selling;
    internal static void Init(Action<string> log)
    {
        Bus.Log = log;
        Bus.Available = typeof(gameScript).GetField("MgsEconomyVersion") != null;
    }
    static void Warn(string message)
    {
        if (warnings++ < 6) try { Bus.Log?.Invoke("Economy: " + message); } catch { }
    }
    public static void Begin(mainScript main)
    {
        Reset();
        if (!Bus.Active || !main || main.multiplayer) return;
        try
        {
            var market = new MarketReader().Read(main);
            foreach (var row in market.Games) rows.Add(row.Id,row);
            current = new Bus.Week(market);
        }
        catch (Exception e) { Reset(); Warn(e.Message); }
    }

    public static float Base(float value, gameScript game)
    {
        selling = false;
        if (current == null || !rows.TryGetValue(game.myID,out var row)) return value;
        float applied = current.Plan.Demand(row.Id);
        if (value != row.Base)
        {
            if (Math.Abs(value-row.Base) > 1e-6f*Math.Max(1f,Math.Abs(value)))
                Warn("base mismatch " + row.Id + " " + row.Base + " / " + value);
            applied = applied == row.Base ? value : Math.Max(0,value + (applied - row.Base));
        }
        sale = new Sale { Id = row.Id, OriginalBase = value, AppliedBase = applied };
        money = game.umsatzTotal;
        fans = game.genres_ ? game.genres_.GetAmountFans() : 0;
        selling = true;
        return applied;
    }

    public static float Pressure(float original, gameScript game)
    {
        if (!selling || sale.Id != game.myID || current == null) return original;
        sale.OriginalPenalty = sale.AppliedPenalty = original;
        if (original <= 0 || !current.Plan.Groups.ContainsKey(game.myID)) return original;
        var market = current.Plan.Snapshot;
        float a = game.genres_.genres_LEVEL.Length * .00055555557f;
        float b = game.themes_.themes_LEVEL.Length * 3.3333334e-5f;
        int x=0,y=0,z=0,w=0;
        foreach (var g in game.games_.arrayGamesScripts)
        {
            if (!g || !g.isOnMarket || g.myID == game.myID || g.typ_addon || g.typ_bundle ||
                g.typ_mmoaddon || current.Plan.Replaces(game.myID,g.myID)) continue;
            bool genre = g.maingenre == game.maingenre, theme = g.gameMainTheme == game.gameMainTheme;
            if (!genre && !theme) continue;
            if (genre) x++;
            if (theme) y++;
            for (int i=0;i<4;i++)
            {
                int id = g.gamePlatform[i];
                if (id == -1 || Array.IndexOf(game.gamePlatform,id) < 0) continue;
                if (genre) z++;
                if (theme) w++;
            }
        }
        int k = market.Competition == 2 ? 3 : market.Competition == 1 ? 2 : 1;
        return sale.AppliedPenalty = Math.Min(original,k*(x*a+y*b+z*a*2.5f+w*b*2.5f));
    }

    public static float Late(float value, gameScript game)
    {
        if (!Bus.Active && current == null) return value;
        try
        {
            var author = MarketReader.Author(game);
            var item = new Quote(game.myID,game.mS_.year,author ? author.country : -1,
                game.developerID,game.releaseDate,game.mS_.multiplayer);
            float result = current == null ? Bus.Outside(item,value) : current.Apply(item,value);
            if (selling && game.myID == sale.Id)
            {
                sale.BeforePrice = value;
                sale.Demand = result;
                sale.Charged = true;
            }
            return result;
        }
        catch (Exception e) { Warn(e.Message); return value; }
    }

    public static void Sold(gameScript game)
    {
        if (!selling || current == null || game.myID != sale.Id) return;
        selling = false;
        try
        {
            sale.Pending = game.releaseDate > 0;
            sale.Copies = sale.Pending ? 0 : game.sellsPerWeek[0];
            sale.Revenue = game.umsatzTotal - money;
            sale.Fans = game.genres_ ? game.genres_.GetAmountFans() - fans : 0;
            sale.Removed = !game.isOnMarket;
            sale.Orders = game.vorbestellungen;
            var row = rows[sale.Id];
            sale.StockLimited = row.SelfPublished && row.Retail && !sale.Pending &&
                sale.Orders > 0 && game.lagerbestand[0] == 0;
            current.Sold(sale);
        }
        catch (Exception e) { Warn(e.Message); }
    }

    public static void End()
    {
        var week = current;
        Reset();
        week?.Finish();
    }

    internal static void Reset()
    {
        selling = false;
        current = null;
        rows.Clear();
    }
}
