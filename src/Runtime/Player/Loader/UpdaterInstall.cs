using Mtsx.Updates;
using System;
using System.IO;
using System.Reflection;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Mgs.Host;

internal sealed class UpdaterInstall
{
    const string Key = @"MgsNative\MTSX.Update.exe";
    const string Player = @"Mad Games Tycoon 2_Data\Managed\Mgs.Player.dll";
    readonly string state, exe, manifest, pending, backup, previous;
    readonly Action<string> log;

    UpdaterInstall(string root, Action<string> write)
    {
        log = write;
        state = Path.Combine(root, "MgsNative");
        exe = Path.Combine(state, "MTSX.Update.exe");
        manifest = Path.Combine(state, "installed.json");
        pending = Path.Combine(state, "MTSXUpdater.pending");
        backup = Path.Combine(state, "MTSXUpdater.previous.exe");
        previous = Path.Combine(state, "MTSXUpdater.previous.json");
    }

    static string Hash(string path) => Release.Hash(File.ReadAllBytes(path));
    static Version VersionOf(string file)
    {
        var v = AssemblyName.GetAssemblyName(file).Version;
        return new Version(v.Major, v.Minor, v.Build);
    }

    internal static bool Prepare(string root, Action<string> write)
    {
        try { return new UpdaterInstall(root, write).Run(root); }
        catch (Exception ex)
        {
            write("MTSXUpdater skipped: " + ex.Message);
            return false;
        }
    }

    bool Run(string root)
    {
        if (File.Exists(Path.Combine(state, "offline.flag")) ||
            File.Exists(Path.Combine(root, "mods", "safe-mode.flag"))) return false;
        var player = Path.Combine(root, Player);
        var managed = Path.GetDirectoryName(player);
        foreach (var path in new[] { root, state, exe, manifest, pending, backup, previous,
            Path.GetDirectoryName(managed), managed, player })
            if ((Directory.Exists(path) || File.Exists(path)) &&
                (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Unexpected link: " + Path.GetFileName(path));
        var json = File.ReadAllBytes(manifest);
        var info = JObject.Parse(Encoding.UTF8.GetString(json).TrimStart('\uFEFF'));
        var files = (JObject)info["Files"];
        var expected = (string)files[Key];
        if (Hash(player) != (string)files[Player]) throw new IOException("Untracked loader");
        Recover(expected);
        if (Hash(exe) != expected) throw new IOException("Untracked helper");

        var current = VersionOf(exe);
        var target = current;
        byte[] bytes = null;
        if (File.Exists(pending))
        {
            try { bytes = ReadPending(current, out target); }
            catch (Exception ex) { log("MTSXUpdater rejected: " + ex.Message); }
        }
        // Older helpers only understand loader DLLs. The signed DLL carries the first upgrade.
        if (target < BundledVersion)
        {
            using var stream = typeof(UpdaterInstall).Assembly.GetManifestResourceStream(
                "MTSX.BundledUpdater");
            using var reader = new BinaryReader(stream);
            bytes = reader.ReadBytes(checked((int)stream.Length));
            target = BundledVersion;
        }
        if (bytes == null) return true;
        Install(info, Release.Hash(json), expected, target, bytes);
        if (File.Exists(pending)) File.Delete(pending);
        log("MTSXUpdater installed " + target);
        return true;
    }

    static readonly Version BundledVersion = ReadBundledVersion();

    static Version ReadBundledVersion()
    {
        foreach (var tag in typeof(UpdaterInstall).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
            if (tag.Key == "UpdaterVersion") return Version.Parse(tag.Value);
        throw new InvalidDataException("Missing updater version");
    }

    byte[] ReadPending(Version current, out Version target)
    {
        target = current;
        using var reader = new BinaryReader(File.OpenRead(pending));
        int length = reader.ReadInt32();
        long remaining = reader.BaseStream.Length - 4 - length;
        if (length < 1 || length > 4096 || remaining < 1 || remaining > 16 * 1024 * 1024)
            throw new InvalidDataException("Invalid package size");
        var line = Encoding.ASCII.GetString(reader.ReadBytes(length));
        var next = Release.Check(line, "MTSXUpdater", current);
        if (next == null) return null;
        var bytes = reader.ReadBytes((int)remaining);
        if (Release.Hash(bytes) != next.Digest) throw new InvalidDataException("Invalid helper hash");
        target = next.Version;
        return bytes;
    }

    string Transaction => Path.Combine(state, "MTSXUpdater.transaction");

    // If the process stopped between the two replacements, only restore the tracked hash.
    void Recover(string expected)
    {
        if (!File.Exists(Transaction)) return;
        if ((File.GetAttributes(Transaction) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Unexpected transaction link");
        string live = Hash(exe);
        if (live != expected)
        {
            if (File.ReadAllText(Transaction) != live || Hash(backup) != expected)
                throw new IOException("Interrupted updater has changed");
            File.Replace(backup, exe, null);
            log("MTSXUpdater recovered interrupted update");
        }
        File.Delete(Transaction);
    }

    void Install(JObject info, string before, string expected, Version target, byte[] bytes)
    {
        var path = Path.Combine(state, Guid.NewGuid().ToString("N"));
        bool changed = false, recorded = false, owned = false;
        string digest = Release.Hash(bytes);
        try
        {
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                stream.Write(bytes, 0, bytes.Length);
            if (VersionOf(path) != target || Hash(path) != digest)
                throw new InvalidDataException("Unexpected helper version");
            info["Files"][Key] = digest;
            File.WriteAllText(path + ".json", info.ToString(Formatting.None), new UTF8Encoding(false));
            if (Hash(manifest) != before || Hash(exe) != expected)
                throw new IOException("Concurrent installation change");
            using (var transaction = new FileStream(Transaction, FileMode.CreateNew, FileAccess.Write))
            {
                owned = true;
                var data = Encoding.ASCII.GetBytes(digest);
                transaction.Write(data, 0, data.Length);
                transaction.Flush(true);
            }
            File.Replace(path, exe, backup);
            changed = true;
            File.Replace(path + ".json", manifest, previous);
            recorded = true;
            if (Hash(exe) != digest || Hash(backup) != expected || Hash(previous) != before ||
                (string)JObject.Parse(File.ReadAllText(manifest))["Files"][Key] != digest)
                throw new IOException("Failed updater verification");
        }
        catch
        {
            if (recorded) File.Replace(previous, manifest, null);
            if (changed) File.Replace(backup, exe, null);
            throw;
        }
        finally
        {
            if (owned && (Hash(exe) == expected || (recorded && Hash(manifest) != before)))
                File.Delete(Transaction);
            File.Delete(path);
            File.Delete(path + ".json");
        }
    }
}
