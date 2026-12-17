using System.IO;
using UnityEngine;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    void RenderAddons(AddonControls c)
    {
        var root = new GameObject("Preview", typeof(RectTransform),typeof(Canvas));
        var camera = new GameObject("Preview camera").AddComponent<Camera>();
        var target = new RenderTexture(614, 110, 24);
        var pixels = new Texture2D(614,110,TextureFormat.RGB24,false);
        var old = RenderTexture.active;
        var window = (RectTransform)c.transform.parent;
        var parent = window.parent;
        try
        {
            camera.enabled = false;
            camera.cullingMask = 1 << 29;
            camera.targetTexture = target;
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10;
            window.SetParent(root.transform, false);
            window.anchoredPosition = new Vector2(0,305);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 29;
            Canvas.ForceUpdateCanvases();
            var gui = c.Main.guiMain_;
            c.Count.Select();
            typeof(UnityEngine.UI.InputField).GetMethod("ActivateInputFieldInternal", Flags)
                .Invoke(c.Count, null);
            c.Count.text = "1";
            c.Count.MoveTextEnd(false);
            c.Count.ProcessEvent(new Event
            {
                type = EventType.KeyDown, keyCode = KeyCode.Alpha0, character = '0'
            });
            Check(c.Total == 10 && gui.selectInputField, "ADDON typing 10 blocks shortcuts");
            c.Auto.Select();
            Check(!gui.selectInputField, "ADDON blur restores shortcuts");
            c.Count.Select();
            c.Count.gameObject.SetActive(false);
            Check(!gui.selectInputField, "ADDON hiding input restores shortcuts");
            c.Count.gameObject.SetActive(true);
            c.Count.text = "3";
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0,0,614,110),0,0);
            pixels.Apply();
            File.WriteAllBytes(Path.Combine(Plugin.Root,"addons.png"), pixels.EncodeToPNG());
        }
        finally
        {
            window.SetParent(parent,false);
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
