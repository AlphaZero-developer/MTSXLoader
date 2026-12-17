using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mgs.Host;

public sealed partial class Plugin
{
    static partial void AddonState(mainScript main, string file, bool save)
    {
        if (!AddonsEnabled) return;
        try { AddonQueue.Transfer(main, file, save); }
        catch (Exception ex)
        {
            if (!save) AddonQueue.Clear();
            Debug.LogWarning("Addon queue transfer failed: " + ex.GetType().Name);
        }
    }
}

internal sealed partial class AddonQueue
{
    internal static void Transfer(mainScript owner, string file, bool save)
    {
        string path = file + ".addons";
        if (!File.Exists(file) || (!File.Exists(path) && (!save || orders.Count == 0))) return;
        using var sha = SHA256.Create();
        using var source = File.OpenRead(file);
        var hash = sha.ComputeHash(source);
        if (save)
        {
            string temp = path + "." + Guid.NewGuid().ToString("N");
            try
            {
                using (var w = new BinaryWriter(File.Create(temp)))
                {
                    w.Write(2);
                    w.Write(hash);
                    w.Write(orders.Count);
                    foreach (var q in orders)
                    {
                        w.Write(q.total);
                        w.Write(q.started);
                        w.Write(q.last.myID);
                        w.Write(q.preferSelf);
                        q.template.Write(w);
                    }
                }
                if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
            return;
        }
        if (new FileInfo(path).Length > 4194304) throw new InvalidDataException();
        using var r = new BinaryReader(File.OpenRead(path));
        int version = r.ReadInt32();
        if (version is not (1 or 2) || !hash.SequenceEqual(r.ReadBytes(32))) throw new InvalidDataException();
        int count = r.ReadInt32();
        if (count < 0 || count > 512) throw new InvalidDataException();
        if (count == 0) return;
        T Resolve<T>() where T : Component
        {
            var obj = Resources.FindObjectsOfTypeAll<T>().First(t => t.gameObject.scene.IsValid());
            typeof(T).GetMethod("FindScripts", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(obj,null);
            return obj;
        }
        var editor = Resolve<Menu_Dev_AddonDo>();
        var selector = Resolve<Menu_Dev_AddonSelectGame>();
        var games = Object.FindObjectsOfType<gameScript>().ToDictionary(g => g.myID);
        for (int i = 0; i < count; i++)
        {
            int amount = r.ReadInt32(), number = r.ReadInt32(), id = r.ReadInt32();
            bool prefer = version >= 2 && r.ReadBoolean();
            var plan = new AddonTemplate(editor, r, games);
            if (!games.TryGetValue(id, out var current) || !plan.Room || !plan.Base ||
                current.originalGameID != plan.Base.myID || current.ownerID != owner.myID ||
                !(current.typ_addon || current.typ_addonStandalone) || number < 1 ||
                amount < number || amount > 99 || orders.Any(x => x.template.Room == plan.Room)) continue;
            orders.Add(new AddonQueue { main = owner, template = plan, menu = editor, preferSelf = prefer,
                picker = selector, original = plan.Base, last = current, total = amount, started = number });
        }
        Debug.Log("ADDON restored=" + orders.Count);
    }
}

internal sealed partial class AddonTemplate
{
    internal readonly gameScript Base;

    internal void Write(BinaryWriter w)
    {
        w.Write(title);
        w.Write(mode);
        foreach (float f in priorities) w.Write(f);
        for (int i = 0; i < Fields.Length; i++)
        {
            w.Write(Fields[i].Name);
            object value = data[i];
            if (value is Object obj && !obj) value = null;
            if (Fields[i].FieldType == typeof(bool[]))
            {
                var a = (bool[])value ?? Array.Empty<bool>();
                w.Write(a.Length);
                foreach (bool b in a) w.Write(b);
            }
            else if (Fields[i].FieldType == typeof(string)) w.Write((string)value ?? "");
            else w.Write(value switch {
                int n => n, gameScript g => g.myID, roomScript room => room.myID,
                characterScript c => c.myID, copyProtectScript cp => cp.myID,
                antiCheatScript ac => ac.myID, _ => -1 });
        }
    }

    internal AddonTemplate(Menu_Dev_AddonDo editor, BinaryReader r,
        System.Collections.Generic.Dictionary<int, gameScript> games) : this(editor)
    {
        title = r.ReadString();
        mode = r.ReadInt32();
        if (mode < 0 || mode > 1 || title.Length > 512) throw new InvalidDataException();
        for (int i = 0; i < 4; i++) priorities[i] = r.ReadSingle();
        for (int i = 0; i < Fields.Length; i++)
        {
            if (r.ReadString() != Fields[i].Name) throw new InvalidDataException();
            var t = Fields[i].FieldType;
            if (t == typeof(bool[]))
            {
                int length = r.ReadInt32();
                if (length < 0 || length > 65536) throw new InvalidDataException();
                var a = new bool[length];
                for (int j = 0; j < length; j++) a[j] = r.ReadBoolean();
                data[i] = a;
            }
            else if (t == typeof(string)) data[i] = r.ReadString();
            else
            {
                int id = r.ReadInt32();
                if (t == typeof(int)) data[i] = id;
                else if (t == typeof(gameScript)) data[i] = Base = games.TryGetValue(id, out var g) ? g : null;
                else if (t == typeof(roomScript))
                    data[i] = Room = Object.FindObjectsOfType<roomScript>().FirstOrDefault(x => x.myID == id);
                else data[i] = id < 0 ? null : Object.FindObjectsOfType(t)
                    .FirstOrDefault(x => (int)t.GetField("myID").GetValue(x) == id);
            }
        }
    }
}
