using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Web.Script.Serialization;

internal static class Program
{
    const string Managed = @"Mad Games Tycoon 2_Data\Managed";
    const string Player = Managed + @"\Mgs.Player.dll";
    static readonly string State = AppDomain.CurrentDomain.BaseDirectory;
    static readonly string Root = Path.GetFullPath(Path.Combine(State, ".."));
    static readonly JavaScriptSerializer Json = new();
    static string Local(string path) => Path.Combine(State, path);
    static string Game(string path) => Path.Combine(Root, path);
    static string Hash(string path) => Release.Hash(File.ReadAllBytes(path));
    static void Log(string text) => File.WriteAllText(Local("update.log"), DateTime.UtcNow.ToString("O") + " " + text);

    static bool Disabled() => File.Exists(Local("offline.flag")) ||
        File.Exists(Game(@"mods\safe-mode.flag"));

    static void ValidatePaths()
    {
        foreach (var path in new[] { Root, State, Game("Mad Games Tycoon 2_Data"), Game(Managed),
            Game(Player), Game(Managed + @"\Assembly-CSharp.dll"), Local("installed.json"),
            Local("update.log"), Local("previous.dll"), Local("previous.json") })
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
            (string)files[Player] != Hash(Game(Player)) ||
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
            if (args.Length != 1 || !int.TryParse(args[0], out int id)) return 1;
            using var game = Process.GetProcessById(id);
            if (!string.Equals(game.MainModule.FileName, Game("Mad Games Tycoon 2.exe"),
                StringComparison.OrdinalIgnoreCase)) return 1;
            Verify();
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var current = Installed(Game(Player));
            Log("Checking " + current);
            var next = Release.Latest(current);
            if (next == null) { Log("Current " + current); return 0; }
            var bytes = next.Download();
            Log("Verified " + next.Version + ". Waiting for game exit.");
            game.WaitForExit();
            if (!Disabled()) Apply(next, bytes);
            return 0;
        }
        catch (Exception ex)
        {
            try { ValidatePaths(); Log("Skipped " + ex.GetType().Name + " " + ex.Message); }
            catch { }
            return 1;
        }
    }

    internal static void Apply(Release next, byte[] bytes)
    {
        var info = Verify();
        if (Release.Hash(bytes) != next.Digest || Installed(Game(Player)) >= next.Version)
            throw new InvalidDataException("Invalid update");
        var files = (Dictionary<string,object>)info["Files"];
        files[Player] = next.Digest;
        string tmp = Local(Guid.NewGuid().ToString("N"));
        string manifest = Local("installed.json");
        bool replaced = false, recorded = false;
        try
        {
            File.WriteAllBytes(tmp, bytes);
            if (Installed(tmp) != next.Version || Hash(tmp) != next.Digest)
                throw new InvalidDataException("Wrong version");
            File.WriteAllText(tmp + ".json", Json.Serialize(info));
            if (Process.GetProcessesByName("Mad Games Tycoon 2").Any() || Disabled()) return;
            Verify();
            File.Replace(tmp, Game(Player), Local("previous.dll"));
            replaced = true;
            File.Replace(tmp + ".json", manifest, Local("previous.json"));
            recorded = true;
            Verify();
            Log("Installed " + next.Version);
        }
        catch
        {
            if (recorded) File.Replace(Local("previous.json"), manifest, null);
            if (replaced) File.Replace(Local("previous.dll"), Game(Player), null);
            throw;
        }
        finally
        {
            File.Delete(tmp);
            File.Delete(tmp + ".json");
        }
    }
}
