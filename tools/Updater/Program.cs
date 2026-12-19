global using Mtsx.Updates;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Net;
using System.Web.Script.Serialization;

internal static partial class Program
{
    const string Managed = @"Mad Games Tycoon 2_Data\Managed";
    const string Player = Managed + @"\Mgs.Player.dll";
    static readonly string State = AppDomain.CurrentDomain.BaseDirectory;
    static readonly string Root = Path.GetFullPath(Path.Combine(State, ".."));
    static readonly JavaScriptSerializer Json = new();
    static string Local(string path) => Path.Combine(State, path);
    static string Game(string path) => Path.Combine(Root, path);
    static string Hash(string path) => Release.Hash(File.ReadAllBytes(path));
    static void Log(string text) => File.AppendAllText(Local("update.log"),
        DateTime.UtcNow.ToString("O") + " " + text + Environment.NewLine);
    static bool Disabled() => File.Exists(Local("offline.flag")) || File.Exists(Game(@"mods\safe-mode.flag"));

    static void ValidatePaths()
    {
        foreach (var path in new[] { Root, State, Game("Mad Games Tycoon 2_Data"), Game(Managed),
            Game(Player), Game(Managed + @"\Assembly-CSharp.dll"), Local("installed.json"),
            Local("update.log") })
            if ((File.Exists(path) || Directory.Exists(path)) &&
                (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Unexpected link");
    }
    static Dictionary<string,object> Verify()
    {
        ValidatePaths();
        var info = Json.Deserialize<Dictionary<string,object>>(File.ReadAllText(Local("installed.json")));
        var files = (Dictionary<string,object>)info["Files"];
        if ((string)info["Patched"] != Hash(Game(Managed + @"\Assembly-CSharp.dll")) ||
            (string)files[@"MgsNative\MTSX.Update.exe"] != Hash(Local("MTSX.Update.exe")) ||
            (string)files[Managed + @"\Mgs.ModApi.dll"] != Hash(Game(Managed + @"\Mgs.ModApi.dll")))
            throw new InvalidDataException("Local installation changed");
        return info;
    }

    internal static Version Installed(string path)
    {
        var file = FileVersionInfo.GetVersionInfo(path);
        return new Version(file.FileMajorPart, file.FileMinorPart, file.FileBuildPart);
    }

    static int Main(string[] args)
    {
        try
        {
            ValidatePaths();
            if (Disabled()) return 0;
            if (args.Length != 1 || !int.TryParse(args[0], out int pid)) return 1;
            using var game = Process.GetProcessById(pid);
            if (!string.Equals(game.MainModule.FileName, Game("Mad Games Tycoon 2.exe"),
                StringComparison.OrdinalIgnoreCase)) return 1;
            Verify();
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            File.WriteAllText(Local("update.log"), "");
            var catalog = Release.Catalog();
            CheckHelper(catalog);
            var updates = new List<Action>();
            foreach (var id in new[] { "MTSXLoader", "AutoAddons", "Countries", "CountryEras",
                "MarketEvents", "BetterSpeed", "Currencies", "PerkFilter", "EnginePort",
                "LiveMarket" })
            {
                try
                {
                    if (!Enabled(id)) continue;
                    var current = Installed(Game(Target(id)));
                    var next = Release.Check(catalog, id, current);
                    if (next == null) { Log(id + " current " + current); continue; }
                    VerifyTarget(id);
                    var bytes = next.Download();
                    Log(id + " verified " + next.Version + ". Waiting for game exit.");
                    updates.Add(() => Apply(next, bytes));
                }
                catch (Exception ex) { Log(id + " skipped " + ex.Message); }
            }
            if (updates.Count > 0)
            {
                game.WaitForExit();
                game.Dispose();
            }
            foreach (var update in updates)
            {
                try { update(); }
                catch (Exception ex) { Log("Skipped " + ex.Message); }
            }
            return 0;
        }
        catch (Exception ex)
        {
            try { ValidatePaths(); Log("Skipped " + ex.GetType().Name + " " + ex.Message); }
            catch { }
            return 1;
        }
    }

    static string Target(string id) => id == "MTSXLoader" ? Player :
        Path.Combine("mods", id, Release.Asset(id));
    static bool Enabled(string id)
    {
        var target = Game(Target(id));
        if (Disabled() || !File.Exists(target)) return false;
        if (id == "MTSXLoader") return true;
        var dir = Path.GetDirectoryName(target);
        return !File.Exists(target + ".disabled") &&
            !File.Exists(Path.Combine(dir, "safe-mode.flag")) &&
            !File.Exists(Path.Combine(dir, "disabled.flag")) &&
            !File.Exists(Path.Combine(dir, "offline.flag"));
    }
    static Dictionary<string,object> VerifyTarget(string id)
    {
        var info = Verify();
        string path = Target(id);
        foreach (var file in new[] { Game("mods"), Path.GetDirectoryName(Game(path)), Game(path),
            Local(id + ".previous.dll"), Local(id + ".previous.json") })
            if ((Directory.Exists(file) || File.Exists(file)) &&
                (File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Unexpected link");
        var files = (Dictionary<string,object>)info["Files"];
        if (id == "MarketEvents")
        {
            var dir = Local("MarketEvents");
            var record = Path.Combine(dir, "record.json");
            foreach (var file in new[] { dir, record })
                if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Unexpected MarketEvents link");
            var backup = Json.Deserialize<Dictionary<string,object>>(File.ReadAllText(record));
            if ((string)backup["Patched"] != (string)info["Patched"])
                throw new InvalidDataException("MarketEvents hook mismatch");
            // 1.0.0 tracked its original DLL only in the rollback record.
            if (!files.ContainsKey(path)) files[path] = (string)backup["Mod"];
        }
        if (!files.ContainsKey(path)) AdoptStandalone(id, files, path);
        if (!files.ContainsKey(path) || (string)files[path] != Hash(Game(path)))
            throw new InvalidDataException(id + " was modified or unmanaged");
        return info;
    }
    static bool Running()
    {
        foreach (var candidate in Process.GetProcessesByName("Mad Games Tycoon 2"))
        {
            using (candidate)
            {
                try
                {
                    if (!candidate.HasExited && string.Equals(candidate.MainModule.FileName,
                        Game("Mad Games Tycoon 2.exe"), StringComparison.OrdinalIgnoreCase)) return true;
                }
                catch (InvalidOperationException) { } // Exited during enumeration.
            }
        }
        return false;
    }

    internal static void Apply(Release next, byte[] bytes)
    {
        var info = VerifyTarget(next.Id);
        var path = Target(next.Id);
        if (Release.Hash(bytes) != next.Digest || Installed(Game(path)) >= next.Version)
            throw new InvalidDataException("Invalid update");
        var files = (Dictionary<string,object>)info["Files"];
        files[path] = next.Digest;
        string tmp = Local(Guid.NewGuid().ToString("N"));
        string manifest = Local("installed.json");
        bool replaced = false, recorded = false;
        try
        {
            File.WriteAllBytes(tmp, bytes);
            if (Installed(tmp) != next.Version || Hash(tmp) != next.Digest)
                throw new InvalidDataException("Wrong version");
            File.WriteAllText(tmp + ".json", Json.Serialize(info));
            if (!SpinWait.SpinUntil(() => !Running(), 1000) || !Enabled(next.Id))
                throw new IOException("Game running or update disabled");
            VerifyTarget(next.Id);
            File.Replace(tmp, Game(path), Local(next.Id + ".previous.dll"));
            replaced = true;
            File.Replace(tmp + ".json", manifest, Local(next.Id + ".previous.json"));
            recorded = true;
            VerifyTarget(next.Id);
            Log(next.Id + " installed " + next.Version);
        }
        catch
        {
            if (recorded) File.Replace(Local(next.Id + ".previous.json"), manifest, null);
            if (replaced) File.Replace(Local(next.Id + ".previous.dll"), Game(path), null);
            throw;
        }
        finally
        {
            File.Delete(tmp);
            File.Delete(tmp + ".json");
        }
    }
}
