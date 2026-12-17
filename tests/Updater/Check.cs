using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;

internal static class Check
{
    static void Main(string[] args)
    {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        var catalog = args.Length == 0 ? Release.Catalog() : File.ReadAllText(args[0]);
        foreach (var id in new[] { "AutoAddons", "Countries", "CountryEras", "MTSXLoader" })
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
