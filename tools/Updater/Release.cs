using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

internal sealed class Release
{
    const string Repo = "AlphaZero-developer/MTSXLoader";
    public string tag_name { get; set; }
    public string body { get; set; }
    public bool draft { get; set; }
    public bool prerelease { get; set; }
    internal string Digest;
    internal Version Version;

    internal static Release Check(string json, Version installed)
    {
        var release = new JavaScriptSerializer().Deserialize<Release>(json);
        if (release.draft || release.prerelease || release.tag_name == null ||
            !release.tag_name.StartsWith("v") ||
            !Version.TryParse(release.tag_name.Substring(1), out var next) ||
            next.Build < 0 || next.Revision >= 0 || release.tag_name != "v" + next ||
            next <= installed) return null;
        var line = Array.Find((release.body ?? "").Split('\n'),
            s => s.StartsWith("MTSX1 ", StringComparison.Ordinal));
        var fields = (line ?? "").Trim().Split(' ');
        if (fields.Length != 4 || fields[1] != next.ToString() || fields[2].Length != 64) throw new InvalidDataException();
        using var key = new RSACryptoServiceProvider();
        using var xml = new StreamReader(typeof(Release).Assembly.GetManifestResourceStream("PublicKey"));
        key.FromXmlString(xml.ReadToEnd());
        var bytes = Encoding.ASCII.GetBytes("MTSX1 " + next + " " + fields[2]);
        if (!key.VerifyData(bytes, SHA256.Create(), Convert.FromBase64String(fields[3])))
            throw new CryptographicException();
        release.Digest = fields[2];
        release.Version = next;
        return release;
    }

    internal static Release Latest(Version installed) =>
        Check(Encoding.UTF8.GetString(Get("https://api.github.com/repos/" + Repo +
            "/releases/latest", 256 * 1024, false)), installed);

    internal byte[] Download()
    {
        var bytes = Get("https://github.com/" + Repo + "/releases/download/" + tag_name +
            "/Mgs.Player.dll", 16 * 1024 * 1024, true);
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
