using System;
using System.Collections.Generic;
using Mgs.ModApi;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mgs.Host;

internal sealed class DeskVisual : MonoBehaviour
{
    sealed class Geometry
    {
        internal readonly Mesh Mesh;
        internal readonly Material[] Materials;

        internal Geometry(DeskModel model)
        {
            var shader = Shader.Find("Standard") ?? Shader.Find("Unlit/Color")
                ?? Shader.Find("Sprites/Default");
            if (!shader) throw new InvalidOperationException("No compatible shader");
            Mesh = new Mesh { name = model.FileName };
            Materials = new Material[model.Parts];
            try
            {
                var points = new Vector3[model.Vertices];
                for (int i = 0; i < points.Length; i++)
                {
                    var p = model.Point(i);
                    points[i] = new Vector3(p.X, p.Y, p.Z);
                }
                Mesh.vertices = points;
                Mesh.subMeshCount = model.Parts;
                for (int part = 0; part < model.Parts; part++)
                {
                    Mesh.SetTriangles(model.Indices(part), part);
                    int rgb = model.Color(part);
                    var material = Materials[part] = new Material(shader);
                    material.color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
                    if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", .24f);
                    material.enableInstancing = true;
                }
                Mesh.RecalculateNormals();
                Mesh.RecalculateBounds();
            }
            catch { Release(); throw; }
        }

        internal void Release()
        {
            foreach (var m in Materials) if (m) Object.Destroy(m);
            if (Mesh) Object.Destroy(Mesh);
        }
    }

    static readonly Dictionary<DeskModel, Geometry> cache = new();
    readonly List<MeshRenderer> hidden = new();
    GameObject view;
    DeskModel current;
    internal static void ClearCache()
    {
        foreach (var geometry in cache.Values) geometry.Release();
        cache.Clear();
    }

    void Clear()
    {
        if (view)
        {
            view.SetActive(false);
            view.transform.SetParent(null, false);
            Object.Destroy(view);
        }
        foreach (var r in hidden) if (r) r.forceRenderingOff = false;
        hidden.Clear();
        current = null;
        view = null;
    }

    internal static void Apply(objectScript desk, Variant variant)
    {
        if (!desk || !desk.isArbeitsplatz) return;
        var model = variant?.Model;
        var binding = desk.GetComponent<DeskVisual>();
        if (model == null || (variant.BaseType != -1 && variant.BaseType != desk.typ))
        {
            if (binding) binding.Clear();
            return;
        }
        if (binding && binding.view && binding.current == model) return;
        if (!binding) binding = desk.gameObject.AddComponent<DeskVisual>();
        binding.Clear();
        try
        {
            if (!cache.TryGetValue(model, out var geometry))
                cache.Add(model, geometry = new Geometry(model));
            var parent = desk.transform.childCount > 0 ? desk.transform.GetChild(0) : desk.transform;
            if (model.Replace)
                foreach (var r in parent.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (r.forceRenderingOff || r.GetComponentInParent<characterScript>()) continue;
                    binding.hidden.Add(r);
                    r.forceRenderingOff = true;
                }
            var item = binding.view = new GameObject("MGS.Model");
            item.layer = parent.gameObject.layer;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = new Vector3(model.X, model.Y, model.Z);
            item.transform.localRotation = Quaternion.Euler(0, model.Yaw, 0);
            item.transform.localScale = Vector3.one * model.Scale;
            item.AddComponent<MeshFilter>().sharedMesh = geometry.Mesh;
            item.AddComponent<MeshRenderer>().sharedMaterials = geometry.Materials;
            binding.current = model;
        }
        catch { binding.Clear(); throw; }
    }

    void OnDestroy()
    {
        foreach (var r in hidden) if (r) r.forceRenderingOff = false;
        if (view) Object.Destroy(view);
    }
}
