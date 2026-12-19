using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

internal sealed partial class InstallPlan
{
    const string Managed = @"Mad Games Tycoon 2_Data\Managed";
    const string Game = Managed + @"\Assembly-CSharp.dll";
    const string Player = Managed + @"\Mgs.Player.dll";
    const string Api = Managed + @"\Mgs.ModApi.dll";
    const string Helper = @"MgsNative\MTSX.Update.exe";
    const string Manifest = @"MgsNative\installed.json";
    const string Backup = @"MgsNative\original.bin";
    const string Stamp = @"MgsNative\patched.sha256";
    const string Known = "6E7245D178C4C3213B45E627E89BD4A2051A172357BB439EDC2680892D5CFD8C";
    static readonly string[] Core = { Api, Player, Helper };
    static readonly string[] Modules = { @"mods\AutoAddons\AutoAddons.dll",
        @"mods\Countries\Countries.dll", @"mods\CountryEras\CountryEras.mgs.dll",
        @"mods\AutoAddons\enabled.flag", @"mods\Countries\enabled.flag" };
    static readonly JavaScriptSerializer Json = new() { MaxJsonLength = 67108864 };
    readonly string root;
    readonly List<Change> changes = new();
    readonly Dictionary<string, string> expected = new();
    internal bool Experimental { get; private set; }
    internal string Summary { get; private set; }
    internal bool HasChanges => changes.Count > 0;

    static string Hash(byte[] bytes)
    {
        if (bytes == null) return null;
        using var sha = SHA256.Create();
        return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
    }

    string Local(string relative)
    {
        string path = root;
        foreach (var part in relative.Split('\\'))
        {
            if (part == "." || part == ".." || part.Contains('/') || part.Contains(':'))
                throw new IOException(relative);
            path = Path.Combine(path, part);
            if ((Directory.Exists(path) || File.Exists(path)) &&
                (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Ссылка в пути: " + path);
        }
        return path;
    }

    byte[] Read(string key)
    {
        var path = Local(key);
        if (Directory.Exists(path)) throw new IOException("Ожидался файл: " + path);
        var data = File.Exists(path) ? File.ReadAllBytes(path) : null;
        expected[key] = Hash(data);
        return data;
    }

    public InstallPlan(string directory, bool undo)
    {
        root = Path.GetFullPath(directory);
        if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0 ||
            !File.Exists(Local("Mad Games Tycoon 2.exe")) ||
            File.ReadAllText(Local("steam_appid.txt")).Trim() != "1342330" ||
            !Directory.Exists(Local(@"MonoBleedingEdge")) || !File.Exists(Local(Managed + @"\mscorlib.dll")))
            throw new IOException("Выбери папку Mad Games Tycoon 2 для Windows с Mono.");
        if (!undo) CheckPlatform();
        if (undo) PlanUndo();
        else PlanInstall();
        Summary += "\r\n" + root + "\r\n\r\n" + (HasChanges ?
            string.Join("\r\n", changes.Select(c => c.Key)) : "Изменений нет.");
    }

    void CheckPlatform()
    {
        foreach (var name in new[] { "Mad Games Tycoon 2.exe", "UnityPlayer.dll" })
        {
            using var file = new BinaryReader(File.OpenRead(Local(name)));
            file.BaseStream.Position = 60;
            file.BaseStream.Position = file.ReadUInt32();
            if (file.ReadUInt32() != 0x4550 || file.ReadUInt16() != 0x14c)
                throw new InvalidDataException("Требуется Windows x86: " + name);
        }
        using var data = File.OpenRead(Local(@"Mad Games Tycoon 2_Data\globalgamemanagers"));
        byte[] header = new byte[256];
        if (!Encoding.ASCII.GetString(header, 0, data.Read(header, 0, header.Length)).Contains("2022.3."))
            throw new InvalidDataException("Требуется Unity 2022.3.");
    }

    void PlanInstall()
    {
        var active = Read(Game) ?? throw new FileNotFoundException(Game);
        var record = Read(Manifest);
        bool fresh = record == null;
        var info = fresh ? new Dictionary<string, object>() :
            Json.Deserialize<Dictionary<string, object>>(Encoding.UTF8.GetString(record).TrimStart('\uFEFF'));
        var files = fresh ? new Dictionary<string, object>() : (Dictionary<string, object>)info["Files"];
        var original = fresh ? active : Read(Backup) ?? throw new FileNotFoundException(Backup);
        string digest = Hash(original);
        if (!fresh && ((string)info["Patched"] != Hash(active) || (string)info["Original"] != digest))
            throw new IOException("Сборка игры или резервная копия изменилась.");
        Experimental = digest != Known;
        Summary = (fresh ? "Установка" : "Обновление") + " MTSXLoader 0.29.0\r\n" +
            (Experimental ? "Другая сборка. Проверены сигнатуры, запуск не проверен." :
                "Проверенная сборка RealismMod, Steam 20855306.") + "\r\nSHA-256 " + digest;
        if (fresh)
            foreach (var item in new[] { "BepInEx", "winhttp.dll", "doorstop_config.ini", "MelonLoader",
                "MgsNative", @"mods\AutoAddons", @"mods\Countries", @"mods\CountryEras" })
                if (File.Exists(Local(item)) || Directory.Exists(Local(item)))
                    throw new IOException("Конфликт: " + item);

        var patched = Build(fresh ? Game : Backup);
        foreach (var key in fresh ? Core.Concat(Modules) : Core)
        {
            var current = Read(key);
            if (fresh ? current != null : current == null || !files.ContainsKey(key) ||
                (string)files[key] != Hash(current)) throw new IOException("Конфликт: " + key);
            string source = Path.Combine(AppContext.BaseDirectory, Path.GetFileName(key));
            if (!fresh)
            {
                Version Ver(string p) => new(FileVersionInfo.GetVersionInfo(p).FileVersion);
                if (Ver(source) < Ver(Local(key))) throw new IOException("Уже установлена новая версия: " + key);
                if (Ver(source) == Ver(Local(key)) && key == Helper) continue;
            }
            byte[] data = key.EndsWith(".flag") ? Array.Empty<byte>() : File.ReadAllBytes(source);
            if (Hash(data) == Hash(current)) continue;
            Add(key, current, data);
            files[key] = Hash(data);
        }
        if (fresh)
        {
            Add(Backup, null, original);
            Add(Stamp, null, Encoding.ASCII.GetBytes(Hash(patched)));
            info["Original"] = digest;
            info["Patched"] = Hash(patched);
        }
        if (!HasChanges) return;
        info["Files"] = files;
        Add(Manifest, record, Encoding.UTF8.GetBytes(Json.Serialize(info)));
        if (fresh) Add(Game, active, patched);
    }

    byte[] Build(string source)
    {
        string temp = Path.Combine(Path.GetTempPath(), "mgs-" + Guid.NewGuid().ToString("N"));
        try
        {
            PatchBuilder.Write(new[] { Local(Managed), temp, "play", "agents", "world" },
                Local(source), true);
            return File.ReadAllBytes(Path.Combine(temp, "Assembly-CSharp.dll"));
        }
        finally
        {
            if (Directory.Exists(temp))
            {
                foreach (var name in new[] { "Mgs.ModApi.dll", "Mgs.Player.dll", "Assembly-CSharp.dll" })
                    File.Delete(Path.Combine(temp, name));
                Directory.Delete(temp);
            }
        }
    }
}
