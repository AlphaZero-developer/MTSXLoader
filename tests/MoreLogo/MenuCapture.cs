using System.IO;
using UnityEngine;
using UnityEngine.UI;

internal static class MenuCapture
{
    internal static void Write(Item_Firmenlogo tile, string path) => Capture(tile, path, false);
    internal static void Hud(Image image, string path) => Capture(image, path, true);

    static void Capture(Component tile, string path, bool office)
    {
        var canvas = tile.GetComponentInParent<Canvas>().rootCanvas;
        var scroll = office ? null : tile.GetComponentInParent<ScrollRect>();
        var previousMode = canvas.renderMode;
        var previousCamera = canvas.worldCamera;
        var previousPlane = canvas.planeDistance;
        var previous = RenderTexture.active;
        var camera = new GameObject("Picker test camera").AddComponent<Camera>();
        var target = new RenderTexture(1600, 900, 24);
        var pixels = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        try
        {
            camera.enabled = false;
            camera.targetTexture = target;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(38, 38, 38, 255);
            camera.cullingMask = 1 << tile.gameObject.layer;
            if (office && Camera.main)
            {
                var world = Camera.main;
                var old = world.targetTexture;
                try
                {
                    world.targetTexture = target;
                    world.Render();
                }
                finally { world.targetTexture = old; }
                camera.clearFlags = CameraClearFlags.Depth;
            }
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10;
            Canvas.ForceUpdateCanvases();
            if (scroll)
            {
                var height = scroll.content.rect.height;
                var viewport = scroll.viewport ? scroll.viewport : (RectTransform)scroll.transform;
                var y = scroll.content.InverseTransformPoint(tile.transform.position).y;
                float down = scroll.content.rect.yMax - y - viewport.rect.height / 2;
                if (height > viewport.rect.height)
                    scroll.verticalNormalizedPosition =
                        1 - Mathf.Clamp01(down / (height - viewport.rect.height));
            }
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(path, pixels.EncodeToPNG());
        }
        finally
        {
            canvas.worldCamera = previousCamera;
            canvas.renderMode = previousMode;
            canvas.planeDistance = previousPlane;
            camera.targetTexture = null;
            RenderTexture.active = previous;
            target.Release();
            Object.Destroy(pixels);
            Object.Destroy(target);
            Object.Destroy(camera.gameObject);
        }
    }
}
