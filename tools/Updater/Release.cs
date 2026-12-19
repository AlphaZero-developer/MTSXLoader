using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Mtsx.Updates;

internal sealed class Release
{
    const string Repo = "AlphaZero-developer/MTSXLoader";
    internal string Id, Digest, SignedLine;
    internal Version Version;
    internal static string Asset(string id) => id switch
    {
        "MTSXLoader" => "Mgs.Player.dll",
        "MTSXUpdater" => "MTSX.Update.exe",
        "CountryEras" or "MarketEvents" or "BetterSpeed" or "Currencies" or
            "PerkFilter" or "EnginePort" or "LiveMarket" or "Competition" => id + ".mgs.dll",
        "AutoAddons" or "Countries" => id + ".dll",
        _ => throw new InvalidDataException("Unknown component")
    };
    internal string FileName => Asset(Id);
    internal string Tag => Id == "MTSXLoader" ? "v" + Version : Id + "-v" + Version;

    internal static Release Check(string catalog, string id, Version installed)
    {
        Asset(id);
        var line = Array.Find(catalog.Split('\n'),
            s => s.StartsWith("MTSX2 " + id + " ", StringComparison.Ordinal));
        if (line == null) return null;
        var fields = line.Trim().Split(' ');
        if (fields.Length != 5 || !Version.TryParse(fields[2], out var next) ||
            next.Build < 0 || next.Revision >= 0 || next.ToString() != fields[2] ||
            fields[3].Length != 64) throw new InvalidDataException();
        if (next <= installed) return null;
        using var key = new RSACryptoServiceProvider();
        using var xml = new StreamReader(typeof(Release).Assembly.GetManifestResourceStream("PublicKey"));
        key.FromXmlString(xml.ReadToEnd());
        var bytes = Encoding.ASCII.GetBytes(string.Join(" ", fields, 0, 4));
        using var sha = SHA256.Create();
        if (!key.VerifyData(bytes, sha, Convert.FromBase64String(fields[4])))
            throw new CryptographicException();
        return new Release { Id = id, Digest = fields[3], Version = next, SignedLine = line.Trim() };
    }

    internal static string Catalog() => Encoding.UTF8.GetString(Get(
        "https://raw.githubusercontent.com/" + Repo + "/main/updates.txt", 16384, false));

    internal byte[] Download()
    {
        var bytes = Get("https://github.com/" + Repo + "/releases/download/" + Tag +
            "/" + FileName, 16 * 1024 * 1024, true);
        if (Hash(bytes) != Digest) throw new InvalidDataException("Package hash mismatch");
        return bytes;
    }

    internal static string Hash(byte[] bytes)
    {
        using var sha = SHA256.Create();
        return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
    }

    static byte[] Get(string url, int limit, bool asset)
    {
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.UserAgent = "MTSXLoader";
        req.AllowAutoRedirect = asset;
        req.MaximumAutomaticRedirections = 3;
        req.Timeout = req.ReadWriteTimeout = asset ? 30000 : 12000;
        using var response = (HttpWebResponse)req.GetResponse();
        if (response.ResponseUri.Scheme != "https" || response.ContentLength > limit ||
            response.StatusCode != HttpStatusCode.OK) throw new InvalidDataException();
        using var input = response.GetResponseStream();
        using var output = new MemoryStream();
        var buffer = new byte[16384];
        int n;
        while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
        {
            if (output.Length + n > limit) throw new InvalidDataException();
            output.Write(buffer, 0, n);
        }
        return output.ToArray();
    }
}
