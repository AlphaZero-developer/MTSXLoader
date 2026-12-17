using System;
using System.Collections.Generic;
using System.IO;
using Mtsx.Updates;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Mgs.Host;

// The 0.21 updater saves the monolithic loader as previous.dll. Restore only its two
// built-in modules, never a module removed from a later, modular installation.
internal static class LegacyModules
{
    const string Original = "BD49B4C8425C6C22035633A5A24DF3CF105D48C1A50A4148B7D98E0122AF7C86";
    const string Player = @"Mad Games Tycoon 2_Data\Managed\Mgs.Player.dll";

    static bool Regular(string path) => (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0;

    internal static void Migrate(string root, Action<string> log)
    {
        var state = Path.Combine(root, "MgsNative");
        var old = Path.Combine(state, "previous.dll");
        if (!File.Exists(old)) return;
        try
        {
            var manifest = Path.Combine(state, "installed.json");
            if (!Regular(root) || !Regular(state) || !Regular(old) || !Regular(manifest)) return;
            var raw = File.ReadAllText(manifest);
            var info = JObject.Parse(raw);
            var files = (JObject)info["Files"];
            if (files[@"mods\AutoAddons\AutoAddons.dll"] != null ||
                files[@"mods\Countries\Countries.dll"] != null ||
                Release.Hash(File.ReadAllBytes(old)) != Original ||
                Release.Hash(File.ReadAllBytes(Path.Combine(root, Player))) != (string)files[Player])
                return;
            var targets = new Dictionary<string, byte[]>();
            foreach (var id in new[] { "AutoAddons", "Countries" })
            {
                string dir = @"mods\" + id;
                string marker = Path.Combine(dir, "enabled.flag");
                string key = Path.Combine(dir, id + ".dll");
                string path = Path.Combine(root, key);
                if (files[marker] == null || !File.Exists(Path.Combine(root, marker)) ||
                    !Regular(Path.Combine(root, dir)) || File.Exists(path)) return;
                using var resource = typeof(LegacyModules).Assembly.GetManifestResourceStream("MTSX." + id);
                if (resource == null) throw new InvalidDataException("Missing bundle: " + id);
                using var reader = new BinaryReader(resource);
                var bytes = reader.ReadBytes(checked((int)resource.Length));
                files[key] = Release.Hash(bytes);
                targets.Add(path, bytes);
            }
            var tmp = Path.Combine(state, Guid.NewGuid().ToString("N"));
            var added = new List<string>();
            try
            {
                File.WriteAllText(tmp, info.ToString(Formatting.None));
                foreach (var pair in targets)
                {
                    using var output = new FileStream(pair.Key, FileMode.CreateNew, FileAccess.Write);
                    added.Add(pair.Key);
                    output.Write(pair.Value, 0, pair.Value.Length);
                }
                if (File.ReadAllText(manifest) != raw) throw new IOException("Installation changed");
                File.Replace(tmp, manifest, null);
            }
            catch
            {
                foreach (var path in added) File.Delete(path);
                throw;
            }
            finally { File.Delete(tmp); }
            log("Migrated 0.21 bundled mods");
        }
        catch (Exception ex) { log("0.21 migration skipped: " + ex.Message); }
    }
}
