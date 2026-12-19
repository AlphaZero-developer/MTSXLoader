using Mono.Cecil;
using System.Security.Cryptography;

var game = Path.GetFullPath(args[0]);

const string managed = @"Mad Games Tycoon 2_Data\Managed";
const string assembly = managed + @"\Assembly-CSharp.dll";
var root = Path.Combine(Path.GetTempPath(), "mgs-test-" + Guid.NewGuid().ToString("N"));
string PathOf(string name) => Path.Combine(root, name);
void Assert(bool value, string test)
{
    if (!value) throw new Exception(test);
    Console.WriteLine("PASS " + test);
}
void Reject(Action action, string test)
{
    try { action(); }
    catch (IOException) { Console.WriteLine("PASS " + test); return; }
    catch (InvalidDataException) { Console.WriteLine("PASS " + test); return; }
    throw new Exception(test);
}
string Snapshot()
{
    using var sha = SHA256.Create();
    return string.Join("\n", Directory.GetFiles(root, "*", SearchOption.AllDirectories)
        .OrderBy(x => x).Select(x => x + BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(x)))));
}
Directory.CreateDirectory(PathOf(managed));
try
{
    var preview = new InstallPlan(game, false);
    Console.WriteLine("Read only: " + preview.Summary);
    foreach (var name in new[] { "Mad Games Tycoon 2.exe", "UnityPlayer.dll", "steam_appid.txt",
        managed + @"\mscorlib.dll", @"Mad Games Tycoon 2_Data\globalgamemanagers" })
        File.Copy(Path.Combine(game, name), PathOf(name));
    Directory.CreateDirectory(PathOf("MonoBleedingEdge"));
    var original = Path.Combine(game, @"MgsNative\original.bin");
    if (!File.Exists(original)) original = Path.Combine(game, assembly);
    File.Copy(original, PathOf(assembly));
    string initial = Snapshot();
    var plan = new InstallPlan(root, false);
    Assert(plan.HasChanges && Snapshot() == initial, "read-only preview");
    Reject(() => plan.Apply(n => { if (n == 4) throw new IOException("test"); }), "interruption");
    Assert(Snapshot() == initial && !Directory.Exists(PathOf("MgsNative")), "rollback on failure");
    var collision = PathOf(managed + @"\Mgs.Player.dll");
    File.WriteAllText(collision, "other");
    Reject(() => plan.Apply(), "concurrent change");
    Reject(() => new InstallPlan(root, false), "existing file");
    File.Delete(collision);
    new InstallPlan(root, false).Apply();
    Assert(!new InstallPlan(root, false).HasChanges, "idempotent install");
    var installed = File.ReadAllBytes(collision);
    File.WriteAllText(collision, "other");
    Reject(() => new InstallPlan(root, true), "retain external change");
    File.WriteAllBytes(collision, installed);
    new InstallPlan(root, true).Apply();
    Assert(initial == Snapshot() && !Directory.Exists(PathOf("mods")), "exact restore");

    void Alternate(bool broken)
    {
        using var module = ModuleDefinition.ReadModule(original);
        module.Mvid = Guid.NewGuid();
        if (broken) module.GetType("mainScript").Methods.Single(m => m.Name == "Pay").Name = "Other";
        module.Write(PathOf(assembly));
    }
    Alternate(false);
    var variant = Snapshot();
    var compatible = new InstallPlan(root, false);
    Assert(compatible.Experimental, "different assembly identified");
    compatible.Apply();
    new InstallPlan(root, true).Apply();
    Assert(variant == Snapshot(), "alternate build rollback");
    Alternate(true);
    Reject(() => new InstallPlan(root, false), "missing Pay hook");
}
finally { Directory.Delete(root, true); }
