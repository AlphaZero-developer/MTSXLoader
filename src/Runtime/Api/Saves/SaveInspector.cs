using System;
using System.IO;
using System.Linq;

namespace Mgs.ModApi;

public static class SaveInspector
{
    static string Require(string file)
    {
        file = Path.GetFullPath(file);
        if (!file.EndsWith(".sav", StringComparison.OrdinalIgnoreCase) || !File.Exists(file))
            throw new FileNotFoundException("Expected existing .sav file");
        if (!File.Exists(file + Sidecar.Extension) && !File.Exists(file + Sidecar.Extension + ".bak"))
            throw new FileNotFoundException("Missing .sav.mgs.xml");
        return file;
    }

    public static string Inspect(string file)
    {
        file = Require(file);
        var data = Sidecar.Read(file, out var source);
        if (!File.Exists(source)) throw new InvalidDataException("No matching mod data");
        bool backup = source.EndsWith(".bak", StringComparison.Ordinal);
        var schemas = data.Where(p => p.Key.StartsWith("#schema:", StringComparison.Ordinal))
            .OrderBy(p => p.Key).Select(p => Context.Key(p.Key.Substring(8)) + "=" +
                (int.TryParse(p.Value, out int n) && n >= 1 ? n.ToString()
                    : throw new InvalidDataException("Invalid schema")));
        return $"matching={(backup ? "backup" : "primary")} entries={data.Count} schemas={string.Join(",", schemas)}";
    }

    public static string Snapshot(string file, string destination)
    {
        file = Require(file);
        destination = Path.GetFullPath(destination);
        if (Directory.Exists(destination) || File.Exists(destination))
            throw new IOException("New destination required");
        using var guard = File.OpenRead(file);
        Sidecar.Read(file, out var source);
        if (!File.Exists(source)) throw new InvalidDataException("No matching mod data");
        using var stateGuard = File.OpenRead(source);
        Inspect(file);
        Directory.CreateDirectory(destination);
        string copy = Path.Combine(destination, Path.GetFileName(file));
        File.Copy(file, copy);
        File.Copy(source, copy + Sidecar.Extension);
        return Inspect(copy);
    }
}
