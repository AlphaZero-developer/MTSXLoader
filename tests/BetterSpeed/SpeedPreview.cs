using System.IO;
using UnityEngine;

internal static class SpeedPreview
{
    internal static void Render(Transform panel, bool menu = false)
    {
        var folder = Path.GetDirectoryName(Application.dataPath);
        var camera = new GameObject("HUD camera").AddComponent<Camera>();
        int width = menu ? 340 : 640, height = menu ? 180 : 160;
        var scene = new GameObject("HUD preview", typeof(RectTransform), typeof(Canvas));
        var canvas = scene.GetComponent<Canvas>();
        scene.layer = 29;
        var target = new RenderTexture(width, height, 24);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            camera.enabled = false;
            camera.cullingMask = 1 << canvas.gameObject.layer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = menu ? new Color32(45,76,108,255) : new Color32(234, 234, 232, 255);
            camera.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10;
            foreach (Transform child in panel)
            {
                if (menu ? child.name != "MTSXLoader" : !(child.name.StartsWith("ButtonSpeed") || child.name.StartsWith("BetterSpeed")
                    || child.name == "BG" || child.name == "Shadow" || child.name == "PanelToggles"
                    || child.name == "Canvas_Time")) continue;
                var copy = Object.Instantiate(child, scene.transform, false);
                foreach (Transform item in copy.GetComponentsInChildren<Transform>(true))
                    item.gameObject.layer = 29;
            }
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(Path.Combine(folder, menu ? "versions.png" : "speed.png"), pixels.EncodeToPNG());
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
