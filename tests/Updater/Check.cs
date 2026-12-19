using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;

internal static class Check
{
    static void Main(string[] args)
    {
        if (args.Length == 3 && args[0] == "--live-market")
        {
            Program.TestLiveMarket(args[1], args[2]);
            return;
        }
        if (args.Length == 4 && args[0] == "--stage")
        {
            var next = Release.Check(File.ReadAllText(args[1]), "MTSXUpdater", new Version(1,0,0));
            Program.StageHelper(args[3], next, File.ReadAllBytes(args[2]));
            Console.WriteLine("PASS staged " + next.Tag);
            return;
        }
        if (args.Length == 3 && (args[0] == "--market" || args[0] == "--speed" ||
            args[0] == "--currency"))
        {
            string root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".."));
            bool speed = args[0] == "--speed";
            bool currency = args[0] == "--currency";
            var flag = currency ? "currency-upgrade-test.flag" : speed ? "speed-upgrade-test.flag" : "market-upgrade-test.flag";
            if (!File.Exists(Path.Combine(root, flag)))
                throw new InvalidOperationException("Requires an isolated test installation");
            var next = Release.Check(File.ReadAllText(args[1]),
                currency ? "Currencies" : speed ? "BetterSpeed" : "MarketEvents", new Version(1,0,0));
            Program.Apply(next, File.ReadAllBytes(args[2]));
            Console.WriteLine("PASS applied " + next.Tag);
            return;
        }
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        var catalog = args.Length == 0 ? Release.Catalog() : File.ReadAllText(args[0]);
        foreach (var id in new[] { "AutoAddons", "Countries", "CountryEras", "MarketEvents",
            "BetterSpeed", "Currencies", "PerkFilter", "EnginePort", "LiveMarket",
            "MTSXLoader", "MTSXUpdater" })
        {
            var old = new Version(0,0,0);
            var release = Release.Check(catalog, id, old) ?? throw new Exception(id);
            if (Release.Check(catalog, id, release.Version) != null ||
                Release.Check(catalog, id, new Version(99,0,0)) != null)
                throw new Exception("Invalid release comparison");
            var file = release.FileName;
            if (args.Length == 0) release.Download();
            else
            {
                string path = Path.Combine(args[1], file);
                if (release.Digest != Release.Hash(File.ReadAllBytes(path)) ||
                    Program.Installed(path) != release.Version) throw new Exception(file);
            }
            void Reject(string tampered)
            {
                try
                {
                    Release.Check(tampered, id, old);
                    throw new Exception("Accepted altered package for " + id);
                }
                catch (CryptographicException) { }
            }
            Reject(catalog.Replace(release.Digest, new string('0',64)));
            if (id == "AutoAddons")
                Reject(catalog.Replace("AutoAddons", "Off").Replace("Countries", "AutoAddons"));
            Console.WriteLine("PASS " + file + " " + release.Version);
        }
    }
}
