using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

internal static class UpdaterProbe
{
    static string Hash(byte[] bytes)
    {
        using var sha = SHA256.Create();
        return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
    }

    internal static void Run(string root, Assembly player, Action<string> log)
    {
        var test = Path.Combine(root, "updater-test");
        var method = player.GetType("Mgs.Host.UpdaterInstall").GetMethod("Prepare",
            BindingFlags.Static | BindingFlags.NonPublic);
        var old = File.ReadAllBytes(Path.Combine(test, "old.exe"));
        var next = File.ReadAllBytes(Path.Combine(test, "new.exe"));
        var package = File.ReadAllBytes(Path.Combine(test, "MTSXUpdater.pending"));
        const string relative = @"Mad Games Tycoon 2_Data\Managed\Mgs.Player.dll";
        var dll = File.ReadAllBytes(Path.Combine(root, relative));
        foreach (var mode in new[] { "embedded", "signed", "modified", "offline", "corrupt", "rollback", "recovery" })
        {
            string dir = Path.Combine(test, mode);
            string state = Directory.CreateDirectory(Path.Combine(dir, "MgsNative")).FullName;
            string exe = Path.Combine(state, "MTSX.Update.exe");
            string manifest = Path.Combine(state, "installed.json");
            string pending = Path.Combine(state, "MTSXUpdater.pending");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(dir, relative)));
            File.WriteAllBytes(Path.Combine(dir, relative), dll);
            var expected = old;
            string json = "{\"Files\":{\"MgsNative\\\\MTSX.Update.exe\":\"" + Hash(expected) +
                "\",\"" + relative.Replace("\\", "\\\\") + "\":\"" + Hash(dll) + "\"},\"Other\":7}";
            File.WriteAllText(manifest, json);
            File.WriteAllBytes(exe, mode == "modified" ? next : expected);
            if (mode == "recovery")
            {
                File.WriteAllBytes(Path.Combine(state, "MTSXUpdater.previous.exe"), old);
                File.WriteAllText(Path.Combine(state, "MTSXUpdater.transaction"), Hash(next));
                File.WriteAllBytes(exe, next);
            }
            if (mode == "signed") File.WriteAllBytes(pending, package);
            if (mode == "corrupt")
            {
                var invalid = (byte[])package.Clone();
                invalid[100] ^= 1;
                File.WriteAllBytes(pending, invalid);
            }
            if (mode == "offline") File.WriteAllText(Path.Combine(state, "offline.flag"), "");
            if (mode == "rollback") File.SetAttributes(manifest, FileAttributes.ReadOnly);
            bool rejected = false;
            void Write(string line)
            {
                if (line.Contains("rejected")) rejected = true;
                else log(mode + " " + line);
            }
            bool Prepare() => (bool)method.Invoke(null, new object[] { dir, (Action<string>)Write });
            bool ok;
            try { ok = Prepare(); }
            finally { File.SetAttributes(manifest, FileAttributes.Normal); }
            bool install = mode is "embedded" or "signed" or "corrupt" or "recovery";
            if (ok != install || rejected != (mode == "corrupt"))
                throw new Exception("Unexpected updater decision: " + mode);
            if (install)
            {
                if (!Prepare() || Hash(File.ReadAllBytes(exe)) != Hash(next) ||
                    Hash(File.ReadAllBytes(Path.Combine(state, "MTSXUpdater.previous.exe"))) != Hash(old)
                    || !File.ReadAllText(manifest).Contains(Hash(next)) || File.Exists(pending))
                    throw new Exception("Updater replacement failed: " + mode);
            }
            else if (Hash(File.ReadAllBytes(exe)) != Hash(mode == "modified" ? next : old) ||
                File.ReadAllText(manifest) != json) throw new Exception("Changed files: " + mode);
            log("PASS updater " + mode);
        }
    }
}
