using System.Linq;
using Mgs.ModApi;
using UnityEngine;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    void TestModel(mainScript main, string path)
    {
        var mods = Plugin.Mods;
        var v = mods.Variants.Single(x => x.Id == "examples.meridian:terminal");
        var other = mods.Variants.Single(x => x.Id == "examples.orbit:station");
        objectScript Create(int id)
        {
            var root = new GameObject("Test desk");
            root.SetActive(false);
            root.transform.SetParent(main.transform, false);
            var original = new GameObject("Visual");
            original.transform.SetParent(root.transform, false);
            original.AddComponent<MeshRenderer>();
            var desk = root.AddComponent<objectScript>();
            desk.mS_ = main;
            desk.myID = id;
            desk.preis = 500;
            desk.isArbeitsplatz = true;
            return desk;
        }
        var a = Create(651);
        var visual = a.transform.GetChild(0);
        var original = visual.GetComponent<MeshRenderer>();
        Selection.Preview(a, v);
        Check(a.preis == 2700 && original.forceRenderingOff && visual.childCount == 1, "OBJ preview");
        var mesh = visual.GetChild(0).GetComponent<MeshFilter>().sharedMesh;
        Check(mesh.vertexCount == v.Model.Vertices && mesh.triangles.Length == v.Model.Triangles * 3
            && mesh.subMeshCount == 8 && mesh.bounds.size.x > 1.5f, "Unity mesh dimensions and colors");
        Selection.Preview(a, other);
        Check(a.preis == 1400 && !original.forceRenderingOff && visual.childCount == 0,
            "preview switch without extra cost");
        Selection.Preview(a, v);
        Selection.Reset();
        Check(a.preis == 500 && !original.forceRenderingOff, "preview rollback");
        Selection.Preview(a, v);
        a.gekauft = true;
        Selection.Placed(a);
        Check(mods.Assigned(Kind.Desk, 651) == v && visual.childCount == 1, "model assigned");
        mods.Save(path, 0);
        mods.Start();
        mods.Load(path, 0);
        var b = Create(651);
        b.gekauft = true;
        Selection.DeskStarted(b);
        Selection.DeskStarted(b);
        var loaded = b.transform.GetChild(0);
        Check(loaded.childCount == 1 && loaded.GetChild(0).GetComponent<MeshFilter>().sharedMesh == mesh
            && loaded.GetChild(0).GetComponent<MeshRenderer>().sharedMaterials.Length == 8,
            "model restored once with shared mesh");
        typeof(objectScript).GetMethod("SetLayer", Flags).Invoke(b, new object[] { 11, loaded });
        Check(loaded.GetChild(0).gameObject.layer == 11, "native selection layer");
    }
}
