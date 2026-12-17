using System.IO;
using UnityEngine;

internal static class CurrencyPreview
{
    internal static void Render(Transform panel, string name)
    {
        var folder = Path.GetDirectoryName(Application.dataPath);
        var camera = new GameObject("HUD camera").AddComponent<Camera>();
        int width = 640, height = 306;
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
            camera.backgroundColor = new Color32(75, 96, 114, 255);
            camera.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10;
            foreach (Transform child in panel)
            {
                if (child.name != "BG" && child.name != "IconMoney" && child.name != "TextMoney"
                    && child.name != "IconFans" && child.name != "TextFans"
                    && child.name != "Line" && !child.name.StartsWith("Currency")) continue;
                var copy = Object.Instantiate(child, scene.transform, false);
                foreach (Transform item in copy.GetComponentsInChildren<Transform>(true))
                    item.gameObject.layer = 29;
            }
            var amount = panel.Find("TextMoney").GetComponent<UnityEngine.UI.Text>();
            var preview = scene.transform.Find("TextMoney(Clone)").GetComponent<UnityEngine.UI.Text>();
            void Capture() => preview.text = amount.text;
            amount.SetVerticesDirty();
            Canvas.preWillRenderCanvases += Capture;
            try { Canvas.ForceUpdateCanvases(); }
            finally { Canvas.preWillRenderCanvases -= Capture; }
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
