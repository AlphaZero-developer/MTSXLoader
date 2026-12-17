using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Mgs.ModApi;

public sealed partial class Runtime
{
    readonly HashSet<string> loaded = new(StringComparer.OrdinalIgnoreCase);
    public int Errors { get; private set; }

    void Fault(Context c, string stage, Exception ex)
    {
        Errors++;
        log($"DISABLED mod={c.Id} callback={stage} error={ex.GetType().Name}");
    }

    public void LoadFolder(string path) => Scan(path, false);

    /// <summary>Loads SDK packs in the root and its immediate mod directories as one dependency graph.
    /// Throws IOException or UnauthorizedAccessException if the root cannot be opened.</summary>
    public void LoadModDirectories(string path) => Scan(path, true);

    static bool Regular(string path) => (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0;

    void Scan(string path, bool nested)
    {
        Directory.CreateDirectory(path);
        Profiling |= File.Exists(Path.Combine(path, "profile.flag"));
        if (File.Exists(Path.Combine(path, "safe-mode.flag")))
        {
            log("SAFE_MODE no mods loaded");
            return;
        }
        var folders = new List<string> { path };
        if (nested)
            foreach (var dir in Directory.GetDirectories(path).OrderBy(x => x, StringComparer.Ordinal))
            {
                if (!Regular(dir) || File.Exists(Path.Combine(dir, "disabled.flag")) ||
                    File.Exists(Path.Combine(dir, "safe-mode.flag"))) continue;
                folders.Add(dir);
            }
        IEnumerable<string> Files(string pattern)
        {
            foreach (var folder in folders)
            {
                string[] files;
                try { files = Directory.GetFiles(folder, pattern); }
                catch (Exception ex) { Reject(Path.GetFileName(folder), ex); continue; }
                foreach (var file in files.OrderBy(x => x, StringComparer.Ordinal))
                    if (!nested || Regular(file)) yield return file;
            }
        }
        var audit = new Mgs.Content.PolicyAudit();
        var candidates = new List<(Mod Mod, string Id, string[] Needs)>();
        var ids = new HashSet<string>(instances.Keys, StringComparer.OrdinalIgnoreCase);
        foreach (var file in Files("*.mgs.dll"))
        {
            var name = Path.GetFileName(file);
            if (File.Exists(file + ".disabled")) { log("SKIP " + name); continue; }
            try
            {
                var timer = Stopwatch.StartNew();
                var identity = AssemblyName.GetAssemblyName(file).Name;
                if (!loaded.Add(identity)) { log("DUPLICATE " + identity); continue; }
                var assembly = Assembly.LoadFrom(Path.GetFullPath(file));
                var reference = assembly.GetReferencedAssemblies()
                    .FirstOrDefault(a => a.Name == typeof(Mod).Assembly.GetName().Name);
                if (reference != null && reference.Version > typeof(Mod).Assembly.GetName().Version)
                    throw new NotSupportedException("Newer API required " + reference.Version);
                int before = candidates.Count;
                foreach (var t in assembly.GetExportedTypes().OrderBy(t => t.FullName))
                {
                    if (t.IsAbstract || !typeof(Mod).IsAssignableFrom(t)) continue;
                    try
                    {
                        var mod = (Mod)Activator.CreateInstance(t);
                        var id = Context.Key(mod.Id);
                        var needs = mod.Requires.Select(Context.Key).ToArray();
                        if (!ids.Add(id)) throw new InvalidOperationException("Duplicate ID " + id);
                        candidates.Add((mod, id, needs));
                    }
                    catch (Exception ex) { Reject(name + "/" + t.FullName, ex); }
                }
                log($"SCAN file={name} mods={candidates.Count-before} ms={timer.ElapsedMilliseconds}");
            }
            catch (Exception ex) { Reject(name, ex); }
        }
        foreach (var file in Files("*.mgs.xml"))
        {
            var name = Path.GetFileName(file);
            if (name.EndsWith(".sav.mgs.xml", StringComparison.OrdinalIgnoreCase))
            {
                log("SKIP " + name + " save data");
                continue;
            }
            if (File.Exists(file + ".disabled")) { log("SKIP " + name); continue; }
            try
            {
                var pack = Mgs.Content.ContentPack.Read(file);
                if (!ids.Add(pack.Id)) throw new InvalidOperationException("Duplicate ID " + pack.Id);
                candidates.Add((new PackMod(pack), pack.Id, pack.Needs.ToArray()));
                audit.Inspect(pack, warning => log("POLICY_OVERLAP " + warning));
                log($"PACK file={name} id={pack.Summary}");
            }
            catch (Exception ex) { Reject(name, ex); }
        }
        LoadOrdered(candidates);
    }

    void LoadOrdered(List<(Mod Mod, string Id, string[] Needs)> candidates)
    {
        while (candidates.Count != 0)
        {
            int index = candidates.FindIndex(item => item.Needs.All(instances.ContainsKey));
            if (index < 0)
            {
                foreach (var item in candidates)
                {
                    var missing = item.Needs.Where(x => !instances.ContainsKey(x));
                    Reject(item.Id, new InvalidOperationException(
                        "Unresolved or circular dependencies: " + string.Join(", ", missing)));
                }
                break;
            }
            var next = candidates[index];
            candidates.RemoveAt(index);
            var timer = Stopwatch.StartNew();
            try
            {
                Register(next.Mod);
                log($"INIT mod={next.Id} ms={timer.ElapsedMilliseconds}");
            }
            catch (Exception ex) { Reject(next.Id, ex); }
        }
    }

    void Reject(string name, Exception ex)
    {
        Errors++;
        var cause = ex.GetBaseException();
        log($"REJECT file={name} error={cause.GetType().Name} reason={cause.Message}");
        if (ex is ReflectionTypeLoadException types)
            foreach (var e in types.LoaderExceptions.Where(x => x != null).Take(5))
                log("DEPENDENCY " + e.Message);
    }
}
