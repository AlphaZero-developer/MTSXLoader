using System;
using System.IO;
using System.Linq;
using Mgs.ModApi;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    void TestSaves(mainScript main)
    {
        string path = Path.Combine(Plugin.Root, "npc-probe.sav");
        var settings = new ES3Settings(path);
        Check(Path.GetFullPath(settings.FullPath).Equals(path, StringComparison.OrdinalIgnoreCase),
            "ES3 path inside test player");
        var save = main.gameObject.AddComponent<savegameScript>();
        var type = typeof(savegameScript);
        type.GetField("tS_", Flags).SetValue(save, main.tS_);
        type.GetField("key_npcGameNameInUse", Flags).SetValue(save, true);
        var names = main.tS_.npcGames.ToArray();
        var used = main.tS_.npcGameNameInUse.ToArray();
        using (var writer = ES3Writer.Create(settings))
        {
            type.GetMethod("SaveNPCGameNames", Flags).Invoke(save, new object[] { writer });
            writer.Save();
        }
        var runtime = Plugin.Mods;
        runtime.Save(path, 8);
        runtime.Save(path, 8);
        main.tS_.npcGames = Array.Empty<string>();
        main.tS_.npcGameNameInUse = Array.Empty<bool>();
        using (var reader = ES3Reader.Create(settings))
            type.GetMethod("LoadNPCGameNames", Flags).Invoke(save, new object[] { reader, path });
        runtime.Load(path, 8);
        Plugin.ApplyContent(main);
        Check(names.SequenceEqual(main.tS_.npcGames) && used.SequenceEqual(main.tS_.npcGameNameInUse),
            "native NPC names and flags restored through ES3");
        var xml = path + ".mgs.xml";
        File.WriteAllText(xml, "<invalid");
        Check(SaveInspector.Inspect(path).Contains("matching=backup"), "verified ES3 backup");
        runtime.Load(path, 8);
        Check(runtime.ActiveCount == 10 && runtime.Errors == 0, "matching backup restored");
        runtime.Save(path, 8);
        Check(SaveInspector.Inspect(path).Contains("matching=primary"), "repaired XML on save");
        TestMigration(path);
    }

    void TestMigration(string original)
    {
        string folder = Path.Combine(Plugin.Root, "schema-fixture");
        SaveInspector.Snapshot(original, folder);
        string file = Path.Combine(folder, Path.GetFileName(original));
        string pack = Path.Combine(folder, "lab.mgs.xml");
        File.WriteAllText(pack, "<Pack id='lab' version='1'>" +
            "<Room id='v1' base='1' name='Old' price='1' factor='1.1'/></Pack>");
        using var old = new Runtime(_ => {});
        old.LoadFolder(folder);
        old.Load(file, 8);
        Check(old.Convert("lab:v1", 999, 1, _ => true), "old variant assigned");
        old.Save(file, 8);
        File.WriteAllText(pack, "<Pack id='lab' version='1' schema='2'>" +
            "<Rename from='1' kind='Variant' old='v1' new='v2'/>" +
            "<Room id='v2' base='1' name='New' price='2' factor='1.2'/></Pack>");
        using var current = new Runtime(_ => {});
        current.LoadFolder(folder);
        current.Load(file, 8);
        Check(current.Assigned(Kind.Room, 999)?.Id == "lab:v2", "XML migration on ES3 snapshot");
        current.Save(file, 8);
        old.Load(file, 8);
        Check(old.ActiveCount == 0 && old.Errors == 1, "older mod suspended");
        old.Save(file, 8);
        current.Load(file, 8);
        Check(current.Assigned(Kind.Room, 999)?.Id == "lab:v2"
            && SaveInspector.Inspect(file).Contains("examples.coach=1"), "downgrade preserved state");
    }
}
