using System;
using System.IO;
using System.Linq;
using Mgs.ModApi;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    void RenderModel()
    {
        string request = Path.Combine(Plugin.Root, "render.flag");
        if (!File.Exists(request)) return;
        string id = File.ReadAllText(request).Trim();
        var variant = Plugin.Mods.Variants.SingleOrDefault(x => x.Id == id && x.Model != null)
            ?? throw new ArgumentException("No model for " + id);
        var root = new GameObject("Preview");
        root.SetActive(false);
        var target = new RenderTexture(1200, 960, 24);
        var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        var prior = RenderTexture.active;
        var scene = new GameObject("MGS.ModelPreview");
        Transform view = null;
        try
        {
            var desk = root.AddComponent<objectScript>();
            desk.isArbeitsplatz = true;
            desk.typ = variant.BaseType;
            DeskVisual.Apply(desk, variant);
            view = root.transform.Find("MGS.Model");
            view.SetParent(scene.transform, true);
            view.gameObject.layer = 29;
            var bounds = view.GetComponent<MeshRenderer>().bounds;
            var camera = scene.AddComponent<Camera>();
            camera.enabled = false;
            camera.backgroundColor = new Color32(222, 231, 240, 255);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.orthographic = true;
            camera.cullingMask = 1 << 29;
            camera.targetTexture = target;
            // Keep the model independent of camera movement.
            view.SetParent(null, true);
            var direction = new Vector3(-.72f, .56f, 1f).normalized;
            float radius = bounds.extents.magnitude;
            if (!(radius > 0)) throw new InvalidDataException("Empty bounds");
            camera.transform.position = bounds.center + direction * radius * 4;
            camera.transform.LookAt(bounds.center);
            camera.nearClipPlane = radius * .1f;
            camera.farClipPlane = radius * 8;
            camera.aspect = (float)target.width / target.height;
            float size = 0;
            foreach (var vertex in view.GetComponent<MeshFilter>().sharedMesh.vertices)
            {
                var point = camera.transform.InverseTransformPoint(view.TransformPoint(vertex));
                size = Mathf.Max(size, Mathf.Max(Mathf.Abs(point.x) / camera.aspect, Mathf.Abs(point.y)));
            }
            camera.orthographicSize = Mathf.Max(size * 1.15f, radius * .01f);
            void LightAt(Vector3 position, float intensity)
            {
                var lamp = new GameObject("Preview light");
                lamp.transform.SetParent(scene.transform, false);
                lamp.transform.rotation = Quaternion.LookRotation(-position);
                var light = lamp.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = intensity;
                light.cullingMask = camera.cullingMask;
            }
            LightAt(new Vector3(-.6f, .95f, .9f), 1.1f);
            LightAt(new Vector3(.8f, .35f, -.55f), .55f);
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            pixels.Apply();
            var data = pixels.GetPixels32();
            var bg = data[0];
            Check(data.Count(p => Math.Abs(p.r-bg.r) + Math.Abs(p.g-bg.g) + Math.Abs(p.b-bg.b) > 24)
                > data.Length / 200, "rendered geometry " + id);
            File.WriteAllBytes(Path.Combine(Plugin.Root, "model.png"), pixels.EncodeToPNG());
            camera.targetTexture = null;
        }
        finally
        {
            RenderTexture.active = prior;
            target.Release();
            Object.Destroy(target);
            Object.Destroy(pixels);
            if (view) Object.Destroy(view.gameObject);
            Object.Destroy(scene);
            Object.Destroy(root);
        }
    }
}
