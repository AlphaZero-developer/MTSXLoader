using System.Diagnostics;
using System.Text;

internal sealed partial class InstallPlan
{
    sealed class Change
    {
        public string Key { get; set; }
        public string Previous { get; set; }
        public string After { get; set; }
        internal byte[] Next;
        internal byte[] Before => Previous == null ? null : Convert.FromBase64String(Previous);
    }

    string undoPath;
    string[] cleanup = Array.Empty<string>();
    static readonly string[] Folders = { "MgsNative", "mods", @"mods\AutoAddons",
        @"mods\Countries", @"mods\CountryEras" };
    sealed class Receipt
    {
        public Change[] Files { get; set; }
        public string[] Created { get; set; }
    }

    void Add(string key, byte[] before, byte[] after)
    {
        expected[key] = Hash(before);
        changes.Add(new Change { Key = key, Next = after, After = Hash(after),
            Previous = before == null ? null : Convert.ToBase64String(before) });
    }

    void PlanUndo()
    {
        Summary = "Откат последней операции MGS Setup";
        string state = Local("MgsNative");
        if (!Directory.Exists(state)) return;
        var last = Directory.GetFiles(state, "setup-*.undo").OrderByDescending(x => x).FirstOrDefault();
        if (last == null) return;
        undoPath = @"MgsNative\" + Path.GetFileName(last);
        var record = Json.Deserialize<Receipt>(Encoding.UTF8.GetString(Read(undoPath)));
        cleanup = record.Created.Where(x => Folders.Contains(x)).ToArray();
        var allowed = new HashSet<string>(Core.Concat(Modules).Concat(new[] {
            Game, Manifest, Backup, Stamp }));
        foreach (var c in record.Files.Reverse())
        {
            if (!allowed.Remove(c.Key) || c.After == null) throw new InvalidDataException(c.Key);
            byte[] current = Read(c.Key);
            if (Hash(current) != c.After)
                throw new IOException("Изменён после установки: " + c.Key);
            Add(c.Key, current, c.Before);
        }
    }

    void CheckIdle()
    {
        foreach (var name in new[] { "Mad Games Tycoon 2", "MTSX.Update" })
            if (Process.GetProcessesByName(name).Length != 0)
                throw new IOException("Закрой игру и дождись завершения обновлений.");
    }

    static void Write(string file, byte[] data, string previous)
    {
        if (previous != (File.Exists(file) ? Hash(File.ReadAllBytes(file)) : null))
            throw new IOException("Файл изменился: " + file);
        if (data == null) { File.Delete(file); return; }
        string temp = file + "." + Guid.NewGuid().ToString("N");
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
            {
                stream.Write(data, 0, data.Length);
                stream.Flush(true);
            }
            if (previous == null) File.Move(temp, file);
            else File.Replace(temp, file, null);
        }
        finally { File.Delete(temp); }
    }

    internal void Apply(Action<int> progress = null)
    {
        if (!HasChanges) return;
        CheckIdle();
        foreach (var pair in expected)
        {
            var path = Local(pair.Key);
            if ((File.Exists(path) ? Hash(File.ReadAllBytes(path)) : null) != pair.Value)
                throw new IOException("Повтори проверку: " + path);
        }
        var dirs = new Stack<string>();
        var done = new Stack<Change>();
        string receipt = null;
        try
        {
            if (undoPath == null)
            {
                foreach (string dir in Folders)
                {
                    if (dir != "MgsNative" && !changes.Any(c => c.Key.StartsWith(dir + "\\"))) continue;
                    string path = Local(dir);
                    if (Directory.Exists(path)) continue;
                    Directory.CreateDirectory(path);
                    dirs.Push(dir);
                }
                string key = @"MgsNative\setup-" + DateTime.UtcNow.Ticks + ".undo";
                var record = new Receipt { Files = changes.ToArray(), Created = dirs.ToArray() };
                Write(Local(key), Encoding.UTF8.GetBytes(Json.Serialize(record)), null);
                receipt = key;
            }
            foreach (var c in changes)
            {
                CheckIdle();
                var path = Local(c.Key);
                Write(path, c.Next, expected[c.Key]);
                done.Push(c);
                if ((File.Exists(path) ? Hash(File.ReadAllBytes(path)) : null) != c.After)
                    throw new IOException("Ошибка проверки: " + c.Key);
                progress?.Invoke(done.Count);
            }
            if (undoPath != null) Write(Local(undoPath), null, expected[undoPath]);
        }
        catch
        {
            foreach (var c in done) Write(Local(c.Key), c.Before, c.After);
            if (receipt != null) File.Delete(Local(receipt));
            Clean(dirs);
            throw;
        }
        Clean(cleanup);
    }

    void Clean(IEnumerable<string> dirs)
    {
        foreach (var dir in dirs)
        {
            var path = Local(dir);
            if (Directory.Exists(path) && !Directory.EnumerateFileSystemEntries(path).Any())
                Directory.Delete(path);
        }
    }
}
