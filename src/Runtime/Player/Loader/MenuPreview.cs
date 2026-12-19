using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    void PreviewMenu(Menu_Start menu, string file = "menu.png", int width = 1920, int height = 1080)
    {
        var root = new GameObject("Menu preview", typeof(RectTransform), typeof(Canvas));
        var camera = new GameObject("Menu camera").AddComponent<Camera>();
        var target = new RenderTexture(width,height,24);
        var pixels = new Texture2D(width,height,TextureFormat.RGB24,false);
        var old = RenderTexture.active;
        try
        {
            root.SetActive(false);
            camera.aspect = (float)width / height;
            var copy = Object.Instantiate(menu.gameObject, root.transform, false);
            foreach (var script in copy.GetComponentsInChildren<MonoBehaviour>(true))
                if (!(script is UnityEngine.EventSystems.UIBehaviour)) script.enabled = false;
            var rect = (RectTransform)copy.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            foreach (var group in copy.GetComponentsInChildren<CanvasGroup>(true)) group.alpha = 1;
            copy.SetActive(true);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 29;
            camera.enabled = false;
            camera.cullingMask = 1 << 29;
            camera.targetTexture = target;
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10;
            root.SetActive(true);
            foreach (var c in copy.GetComponentsInChildren<Canvas>()) c.enabled = true;
            copy.transform.Find("MTSXLoader").GetComponent<Text>().SetAllDirty();
            Canvas.ForceUpdateCanvases();
            var label = copy.transform.Find("MTSXLoader").GetComponent<Text>();
            Check(label.cachedTextGenerator.vertexCount > 0 &&
                label.alignment == TextAnchor.UpperLeft && label.rectTransform.anchorMin == Vector2.up && label.canvasRenderer.GetInheritedAlpha() > 0,
                "MENU visible label");
            var footer = copy.transform.Find("CopyrightText").GetComponent<Text>();
            Check(label.font == footer.font && label.fontStyle == footer.fontStyle &&
                label.fontSize == footer.fontSize && label.GetComponents<Shadow>().Length ==
                footer.GetComponents<Shadow>().Length, "MENU footer typography");
            Write("MENU " + label.text + " " + Plugin.ModuleVersions());
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0,0,width,height),0,0);
            pixels.Apply();
            File.WriteAllBytes(Path.Combine(Plugin.Root,file), pixels.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = old;
            camera.targetTexture = null;
            target.Release();
            Object.Destroy(pixels);
            Object.Destroy(target);
            Object.Destroy(camera.gameObject);
            Object.Destroy(root);
        }
    }
}
