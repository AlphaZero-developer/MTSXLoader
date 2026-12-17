using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Mgs.ModApi;

static class Sidecar
{
    internal const string Extension = ".mgs.xml";
    static readonly UTF8Encoding Utf8 = new(false, true);

    internal static string Hash(string file)
    {
        using var sha = SHA256.Create();
        using var input = File.OpenRead(file);
        return BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "");
    }

    public static void Write(string file, Dictionary<string, string> data)
    {
        var hash = Hash(file);
        var root = new XElement("mods", new XAttribute("version", 1), new XAttribute("hash", hash));
        foreach (var pair in data)
            root.Add(new XElement("entry", new XAttribute("key", pair.Key),
                Convert.ToBase64String(Utf8.GetBytes(pair.Value))));
        var target = file + Extension;
        var temp = target + "." + Guid.NewGuid().ToString("N");
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
            {
                root.Save(stream);
                stream.Flush(true);
            }
            Parse(temp, hash);
            if (!File.Exists(target)) File.Move(temp, target);
            else
            {
                string backup = target + ".bak";
                try { Parse(target, null); }
                catch (Exception ex) when (Invalid(ex))
                {
                    backup = target + ".invalid-" + Guid.NewGuid().ToString("N");
                }
                File.Replace(temp, target, backup);
            }
        }
        finally { File.Delete(temp); }
    }

    static bool Invalid(Exception ex) => ex is InvalidDataException || ex is XmlException
        || ex is FormatException || ex is ArgumentException;

    internal static Dictionary<string, string> Parse(string path, string expected)
    {
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null, MaxCharactersInDocument = 16777216 };
        using var reader = XmlReader.Create(path, settings);
        var root = XDocument.Load(reader).Root;
        if (root?.Name == "mods" && int.TryParse((string)root.Attribute("version"), out int v) && v > 1)
            throw new NotSupportedException("Newer save format");
        if (root == null || root.Name != "mods" || (string)root.Attribute("version") != "1")
            throw new InvalidDataException("Unknown save format");
        string hash = (string)root.Attribute("hash");
        if (hash == null || hash.Length != 64 || !hash.All(Uri.IsHexDigit)
            || (expected != null && expected != hash))
            throw new InvalidDataException("Save hash mismatch");
        var data = new Dictionary<string, string>();
        foreach (var entry in root.Elements())
        {
            string key = (string)entry.Attribute("key");
            if (entry.Name != "entry" || entry.HasElements || string.IsNullOrEmpty(key)
                || data.ContainsKey(key)) throw new InvalidDataException("Invalid save entry");
            data.Add(key, Utf8.GetString(Convert.FromBase64String(entry.Value)));
        }
        return data;
    }

    public static Dictionary<string, string> Read(string file, out string source)
    {
        source = file + Extension;
        if (!File.Exists(source))
        {
            if (File.Exists(source + ".bak"))
            {
                string backup = source + ".bak";
                try
                {
                    var recovered = Parse(backup, Hash(file));
                    source = backup;
                    return recovered;
                }
                catch (Exception ex) when (Invalid(ex)) { }
            }
            return new Dictionary<string, string>();
        }
        string hash = Hash(file);
        try { return Parse(source, hash); }
        catch (Exception ex) when (Invalid(ex) && File.Exists(source + ".bak"))
        {
            source += ".bak";
            return Parse(source, hash);
        }
    }
}
