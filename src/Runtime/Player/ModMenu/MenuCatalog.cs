using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Mtsx.Updates;

namespace Mgs.Host;

internal static class MenuCatalog
{
    internal static Task<Dictionary<string, Version>> Current { get; private set; }

    internal static void Start(string state, string root, bool preview)
    {
        if (Current != null) return;
        using var game = Process.GetCurrentProcess();
        var child = Process.Start(new ProcessStartInfo
        {
            FileName = Path.Combine(state, "MTSX.Update.exe"),
            WorkingDirectory = state,
            Arguments = game.Id + (preview ? " --check-only" : ""),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            CreateNoWindow = true
        });
        // The helper can wait for game exit. Read just the catalog line, never wait for exit.
        Current = Task.Run(() =>
        {
            using (child)
            using (var output = child.StandardOutput)
            {
                string line = output.ReadLine();
                if (string.IsNullOrEmpty(line)) throw new IOException("Missing updater catalog");
                var catalog = Encoding.UTF8.GetString(Convert.FromBase64String(line));
                return Compare(catalog, MenuMod.Scan(root, true));
            }
        });
    }

    internal static void Refresh(List<MenuMod> mods)
    {
        if (Current != null && !Current.IsCompleted) return;
        Current = Task.Run(() => Compare(Release.Catalog(), mods));
    }

    static Dictionary<string, Version> Compare(string catalog, List<MenuMod> mods)
    {
        if (string.IsNullOrWhiteSpace(catalog)) throw new InvalidDataException("Empty catalog");
        var result = new Dictionary<string, Version>();
        foreach (var mod in mods)
        {
            try
            {
                var version = mod.Published(catalog);
                if (version != null) result.Add(mod.Key, version);
            }
            catch (Exception) { /* Unsupported or unsigned release. */ }
        }
        return result;
    }
}
