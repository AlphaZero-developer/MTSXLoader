using System;
using System.Collections.Generic;
using Mgs.Economy;
using UnityEngine;

namespace Mgs.Host;

internal sealed class MarketReader
{
    readonly Dictionary<int,gameScript> games = new();
    readonly Dictionary<int,Device> devices = new();
    internal Market Read(mainScript m)
    {
        foreach (var g in m.games_.arrayGamesScripts)
            if (g && g.myID >= 0) games.Add(g.myID,g);
        foreach (var p in m.arrayPlatformsScripts)
        {
            if (!p) continue;
            bool available = p.IsVerfuegbar() || p.vomMarktGenommen && p.isUnlocked;
            devices[p.myID] = new Device(p.myID,available ? p.GetAktiveNutzer() : 0,
                available ? p.units : 0);
        }
        var rows = new List<Listing>();
        int themes = 0;
        foreach (var g in m.games_.arrayGamesScripts)
        {
            if (!g || !g.isOnMarket || g.inDevelopment) continue;
            if (g.myID < 0) throw new InvalidOperationException("Unknown game ID");
            if (g.themes_) themes = g.themes_.themes_LEVEL.Length;
            rows.Add(Read(g));
        }
        return new Market(m.year,m.month,m.week,m.difficulty,m.settings_competition,
            m.genres_.genres_LEVEL.Length,themes,m.multiplayer,rows.ToArray());
    }
    Device Slot(gameScript g,int slot)
    {
        int id = At(g.gamePlatform,slot);
        return id >= 0 && devices.TryGetValue(id,out var device) ? device : new Device(-1,0,0);
    }
    static int At(int[] list,int slot) => list != null && slot < list.Length ? list[slot] : -1;
    internal static publisherScript Author(gameScript g)
    {
        var m = g.mS_;
        if (m.myPubS_ && m.myPubS_.myID == g.developerID) return m.myPubS_;
        if (g.devS_ && g.devS_.myID == g.developerID) return g.devS_;
        foreach (var studio in m.arrayPublisherScripts)
            if (studio && studio.myID == g.developerID) return studio;
        return null;
    }
    Listing Read(gameScript g)
    {
        var p = Author(g);
        games.TryGetValue(g.mainIP,out var root);
        games.TryGetValue(g.originalGameID,out var parent);
        int languages = 0;
        for (int i=0; g.gameLanguage != null && i < Math.Min(31,g.gameLanguage.Length); i++)
            if (g.gameLanguage[i]) languages |= 1 << i;
        return new Listing
        {
            Id = g.myID, Developer = g.developerID, Publisher = g.publisherID,
            Local = g.IsMyGame(), SelfPublished = g.publisherID == g.mS_.myID,
            Country = p ? p.country : -1, Studio = p ? p.name_EN : "",
            Name = g.myName ?? "", Type = Kind(g), Genre = g.maingenre, Subgenre = g.subgenre,
            Theme = g.gameMainTheme, Secondary = g.gameSubTheme, Target = g.gameZielgruppe,
            Languages = languages, Age = g.weeksOnMarket, Hype = g.hype, Ip = g.mainIP,
            Parent = g.originalGameID, Successor = parent && parent.isOnMarket,
            Fame = root ? Mathf.Clamp01(root.ipPunkte / 1000f) : 0,
            Rating = g.reviewTotal, Positive = g.userPositiv, Negative = g.userNegativ,
            Sold = g.sellsTotal, Previous = At(g.sellsPerWeek,0), Base = Initial(g),
            Price = At(g.verkaufspreis,0), DigitalPrice = At(g.verkaufspreis,3),
            Digital = g.digitalVersion, Retail = g.retailVersion, Power = g.realsticPower,
            Orders = g.vorbestellungen, Release = g.releaseDate,
            Stock = g.lagerbestand?.Length > 0 ? g.lagerbestand[0] : 0,
            Exclusive = g.exklusiv || g.herstellerExklusiv,
            A = Slot(g,0), B = Slot(g,1), C = Slot(g,2), D = Slot(g,3)
        };
    }

    static Product Kind(gameScript g)
    {
        Product type = Product.Paid;
        if (g.gameTyp != 0) type |= Product.Service;
        if (g.arcade) type |= Product.Arcade;
        if (g.handy) type |= Product.Mobile;
        if (g.typ_bundle || g.typ_bundleAddon) type |= Product.Bundle;
        if (g.typ_addon || g.typ_mmoaddon) type |= Product.Expansion;
        if (g.typ_addonStandalone) type |= Product.Standalone;
        if (g.typ_contractGame || g.auftragsspiel || g.pubAngebot) type |= Product.Contract;
        if (g.portID >= 0) type |= Product.Port;
        if (g.typ_remaster) type |= Product.Remaster;
        if (g.typ_budget || g.typ_goty) type |= Product.Reissue;
        if (g.releaseDate > 0) type |= Product.Pending;
        if (g.freeware) type |= Product.Free;
        if (g.typ_nachfolger) type |= Product.Sequel;
        if (g.typ_spinoff) type |= Product.SpinOff;
        if (g.retro) type |= Product.Retro;
        if (g.inGamePass) type |= Product.Subscription;
        if (g.inAppPurchase != null && Array.IndexOf(g.inAppPurchase,true) >= 0)
            type |= Product.Purchases;
        return type;
    }

    static readonly int[] baseline =
    {
        0,5,10,30,60,200,210,220,235,260,
        300,315,330,345,360,375,390,410,430,450,
        500,530,560,600,630,660,700,750,800,850,
        1000,1050,1100,1150,1200,1250,1300,1350,1400,1500,
        2000,2150,2300,2450,2600,2750,2900,3000,3200,3500,
        5000,5100,5200,5300,5400,5500,5600,5700,5800,6000,
        8000,8200,8400,8600,8800,9000,9200,9400,9600,10000,
        13000,13200,13400,13600,13800,14000,14500,15000,15500,16000,
        19000,19200,19400,19600,19800,20000,20500,21000,21500,22000,
        25000,26000,27000,28000,31000,40000,45000,50000,55000,60000,
        100000
    };
    static float Initial(gameScript g)
    {
        float d = baseline[Mathf.Clamp(g.reviewTotal,0,100)] *
            (1f + g.GetUserReviewPercent() * .01f) * .5f;
        float q = g.reviewTotal * .01f;
        d += g.points_gameplay * q;
        d += g.points_grafik * q;
        d += g.points_sound * q;
        return d + g.points_technik * q;
    }
}
