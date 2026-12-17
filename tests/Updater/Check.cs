using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;

internal static class Check
{
    static void Main(string[] args)
    {
        var current = new Version(0, 20, 0);
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        if (args.Length == 0)
        {
            var remote = Release.Latest(current);
            Console.WriteLine("GitHub " + remote.Version + " bytes=" + remote.Download().Length);
            return;
        }
        var json = File.ReadAllText(args[0]);
        var release = Release.Check(json, current);
        var bytes = File.ReadAllBytes(args[1]);
        if (release.Digest != Release.Hash(bytes) ||
            Program.Installed(args[1]) != release.Version ||
            Release.Check(json, release.Version) != null ||
            Release.Check(json, new Version(99,0,0)) != null)
            throw new Exception("Invalid release comparison");
        try
        {
            Release.Check(json.Replace(release.Digest, new string('0',64)), current);
            throw new Exception("Accepted altered digest");
        }
        catch (CryptographicException) { }
        Console.WriteLine("PASS signature, tampering, equal and older versions");
        if (args.Length == 3 && args[2] == "apply")
        {
            if (Path.GetFileName(Path.GetDirectoryName(AppDomain.CurrentDomain.BaseDirectory.TrimEnd(
                Path.DirectorySeparatorChar))) != "MTSX-test") throw new Exception("Test folder only");
            var changed = (byte[])bytes.Clone();
            changed[0] ^= 1;
            try
            {
                Program.Apply(release, changed);
                throw new Exception("Accepted altered DLL");
            }
            catch (InvalidDataException) { }
            Program.Apply(release, bytes);
            Console.WriteLine("PASS apply");
        }
    }
}
