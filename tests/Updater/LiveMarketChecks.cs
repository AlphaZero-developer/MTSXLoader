using System;
using System.IO;

internal static partial class Program
{
    internal static void TestLiveMarket(string catalog, string dll)
    {
        const string id = "LiveMarket";
        if (!File.Exists(Local("live-market-test.flag")) || File.Exists(Game("Mad Games Tycoon 2.exe")))
            throw new InvalidOperationException("Requires an isolated test folder");
        var target = Game(Target(id));
        var folder = Path.GetDirectoryName(target);
        var games = Path.Combine(folder, "games.txt");
        var series = Path.Combine(folder, "series.txt");
        string before = Hash(games) + Hash(series);
        var next = Release.Check(File.ReadAllText(catalog), id, Installed(target));
        if (next == null || !Enabled(id)) throw new Exception("No test update");
        var bytes = File.ReadAllBytes(dll);
        var flag = Path.Combine(folder, "offline.flag");
        using (new FileStream(flag, FileMode.CreateNew)) { }
        try
        {
            if (Enabled(id)) throw new Exception("Ignored offline flag");
        }
        finally { File.Delete(flag); }
        Apply(next, bytes);
        var files = new System.Collections.Generic.Dictionary<string, object>();
        AdoptStandalone(id, files, Target(id));
        if ((string)files[Target(id)] != next.Digest) throw new Exception("Standalone adoption failed");
        if (Hash(target) != next.Digest || before != Hash(games) + Hash(series))
            throw new Exception("Update failed or changed catalogs");
        Console.WriteLine("PASS signed LiveMarket update, offline flag and custom catalogs");
    }
}
