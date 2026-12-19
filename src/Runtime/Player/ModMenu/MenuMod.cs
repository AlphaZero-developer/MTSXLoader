using System;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using Mtsx.Updates;

namespace Mgs.Host;

internal sealed class MenuMod
{
    internal readonly string Name;
    internal readonly Version Version;
    readonly string root, dir, file, marker;
    readonly bool legacy;
    internal readonly bool Initial;
    internal string Key => file;
    internal bool Disabled => File.Exists(marker);
    internal bool Blocked => File.Exists(Path.Combine(root, "safe-mode.flag")) ||
        (!legacy && dir != root && (File.Exists(Path.Combine(dir, "disabled.flag")) ||
            File.Exists(Path.Combine(dir, "safe-mode.flag"))));

    static bool Regular(string path) =>
        (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0;

    MenuMod(string root, string file, bool legacy)
    {
        this.root = root;
        this.file = file;
        this.legacy = legacy;
        dir = Path.GetDirectoryName(file);
        marker = legacy ? Path.Combine(dir, "disabled.flag") : file + ".disabled";
        Initial = Disabled;
        string stem = Path.GetFileNameWithoutExtension(file);
        Name = legacy ? stem : Path.GetFileNameWithoutExtension(stem);
        if (!file.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) return;
        try
        {
            var v = FileVersionInfo.GetVersionInfo(file);
            Version = new Version(v.FileMajorPart, v.FileMinorPart, v.FileBuildPart);
        }
        catch (BadImageFormatException) { }
        catch (FileLoadException) { }
    }

    internal static List<MenuMod> Scan(string root, bool nested)
    {
        var result = new List<MenuMod>();
        if (!Regular(root)) throw new IOException("Unexpected mods link");
        var dirs = new List<string> { root };
        if (nested) dirs.AddRange(Directory.GetDirectories(root));
        foreach (var id in new[] { "AutoAddons", "Countries" })
        {
            var folder = Path.Combine(root, id);
            var path = Path.Combine(folder, id + ".dll");
            if (Directory.Exists(folder) && Regular(folder) && File.Exists(path) && Regular(path))
                result.Add(new MenuMod(root, path, true));
        }
        foreach (var dir in dirs)
        {
            if (!Regular(dir)) continue;
            foreach (var path in Directory.GetFiles(dir))
            {
                bool Ends(string suffix) => path.EndsWith(suffix, StringComparison.OrdinalIgnoreCase);
                if ((Ends(".mgs.dll") || Ends(".mgs.xml")) && !Ends(".sav.mgs.xml") &&
                    Regular(path)) result.Add(new MenuMod(root, path, false));
            }
        }
        result.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name));
        return result;
    }

    internal void Toggle(bool wasDisabled)
    {
        if (!Regular(root) || !Regular(dir) || !Regular(file) || Blocked || Disabled != wasDisabled)
            throw new IOException("Mod state changed");
        if (!wasDisabled)
        {
            using var stream = new FileStream(marker, FileMode.CreateNew, FileAccess.Write);
            return;
        }
        if (!Regular(marker) || new FileInfo(marker).Length != 0)
            throw new IOException("Unexpected disable marker");
        File.Delete(marker);
    }

    internal Version Published(string catalog)
    {
        if (Version == null || File.Exists(Path.Combine(dir, "offline.flag"))) return null;
        if (Release.Asset(Name) != Path.GetFileName(file)) return null;
        return Release.Check(catalog, Name, new Version(0, 0, 0))?.Version;
    }
}
