using System.IO;
using UnityEngine;

internal static class CountryPreview
{
    internal static void Capture(Transform row, int year) => Grid(new[] { row }, year.ToString());

    internal static void Grid(Transform[] rows, string name)
    {
        var folder = Path.GetDirectoryName(Application.dataPath);
        if (!File.Exists(Path.Combine(folder, "preview.flag"))) return;
        var scene = new GameObject("Location preview", typeof(RectTransform), typeof(Canvas));
        var camera = new GameObject("Location camera").AddComponent<Camera>();
        var size = ((RectTransform)rows[0]).rect.size;
        int cols = rows.Length == 1 ? 1 : rows.Length % 2 == 0 ? 2 : 3;
        int w = Mathf.CeilToInt(size.x) + 12, h = Mathf.CeilToInt(size.y) + 12;
        int width = w * cols, height = h * ((rows.Length + cols - 1) / cols);
        var target = new RenderTexture(width, height, 24);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            camera.enabled = false;
            camera.cullingMask = 1 << 29;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(234, 234, 232, 255);
            camera.targetTexture = target;
            var canvas = scene.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10;
            for (int i = 0; i < rows.Length; i++)
            {
                var copy = (RectTransform)Object.Instantiate(rows[i], scene.transform, false);
                copy.anchorMin = copy.anchorMax = new Vector2(0, 1);
                copy.pivot = new Vector2(.5f, .5f);
                copy.anchoredPosition = new Vector2((i % cols + .5f) * w, -(i / cols + .5f) * h);
                copy.sizeDelta = size;
                copy.localScale = Vector3.one;
            }
            foreach (var t in scene.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = 29;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), pixels.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            camera.targetTexture = null;
            target.Release();
            Object.Destroy(pixels);
            Object.Destroy(target);
            Object.Destroy(camera.gameObject);
            Object.Destroy(scene);
        }
    }
}
