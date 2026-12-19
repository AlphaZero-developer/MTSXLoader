using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Mgs.Player")]
[assembly: InternalsVisibleTo("CompetitionTests")]

namespace Mgs.Economy;

[Flags]
public enum Product
{
    Paid = 0, Service = 1, Arcade = 2, Mobile = 4, Bundle = 8, Expansion = 16,
    Standalone = 32, Contract = 64, Port = 128, Remaster = 256, Reissue = 512,
    Pending = 1024, Free = 2048, Sequel = 4096, SpinOff = 8192, Retro = 16384,
    Subscription = 32768, Purchases = 65536, Multiplayer = 131072
}

public readonly struct Device
{
    public readonly int Id;
    public readonly long Active, Units;
    public Device(int id, long active, long units) { Id = id; Active = active; Units = units; }
}

// Value-only rows. Indexing the read-only market returns an independent copy.
public struct Listing
{
    public int Id, Developer, Publisher, Country, Genre, Subgenre, Theme, Secondary, Target;
    public int Rating, Positive, Negative, Age, Price, DigitalPrice, Ip, Parent, Previous;
    public int Languages, Release, Orders;
    public long Sold, Stock;
    public float Hype, Fame, Base, Power;
    public bool Local, SelfPublished, Exclusive, Retail, Digital, Successor;
    public string Name, Studio;
    public Product Type;
    public Device A, B, C, D;
    public Device Platform(int i) => i switch
    {
        0 => A, 1 => B, 2 => C, 3 => D, _ => throw new ArgumentOutOfRangeException(nameof(i))
    };
}

public sealed class Market
{
    public readonly int Year, Month, Week, Difficulty, Competition, Genres, Themes;
    public readonly bool Multiplayer;
    public readonly IReadOnlyList<Listing> Games;
    public Market(int year, int month, int week, int difficulty, int competition,
        int genres, int themes, bool multiplayer, Listing[] games)
    {
        Year = year; Month = month; Week = week; Difficulty = difficulty;
        Competition = competition; Genres = genres; Themes = themes; Multiplayer = multiplayer;
        Games = Array.AsReadOnly((Listing[])games.Clone());
    }
}

public readonly struct Quote
{
    public readonly int Id, Year, Country, Developer, Release;
    public readonly bool Multiplayer;
    public Quote(int id, int year, int country, int developer, int release, bool multiplayer)
    {
        Id = id; Year = year; Country = country; Developer = developer;
        Release = release; Multiplayer = multiplayer;
    }
}

public struct Sale
{
    public int Id, Copies, Orders, Fans;
    public long Revenue;
    public float OriginalBase, AppliedBase, OriginalPenalty, AppliedPenalty, BeforePrice, Demand;
    public bool Removed, StockLimited, Pending, Charged;
}
