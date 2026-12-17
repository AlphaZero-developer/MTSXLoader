using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    void RenderCountries(Dropdown copy)
    {
        var scene = new GameObject("Country preview", typeof(RectTransform), typeof(Canvas));
        var camera = new GameObject("Country camera").AddComponent<Camera>();
        var target = new RenderTexture(370, 340, 24);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(370, 340, TextureFormat.RGB24, false);
        try
        {
            camera.enabled = false;
            camera.cullingMask = 1 << 29;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(234,234,232,255);
            camera.targetTexture = target;
            var canvas = scene.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10;
            var rect = copy.GetComponent<RectTransform>();
            rect.SetParent(scene.transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
            rect.anchoredPosition = new Vector2(0, -30);
            rect.sizeDelta = new Vector2(326,30);
            rect.localScale = Vector3.one;
            // A later sibling would hide a list drawn in the parent canvas.
            var sibling = Object.Instantiate(copy.captionText, scene.transform, false);
            sibling.rectTransform.anchorMin = sibling.rectTransform.anchorMax = new Vector2(.5f, 1);
            sibling.rectTransform.anchoredPosition = new Vector2(0, -85);
            sibling.rectTransform.sizeDelta = new Vector2(300, 30);
            sibling.text = "Модификаторы";
            copy.interactable = true;
            copy.alphaFadeSpeed = 0;
            Canvas.ForceUpdateCanvases();
            typeof(Dropdown).GetMethod("Start", Flags).Invoke(copy, null);
            var search = copy.GetComponentInChildren<CountrySearch>();
            int changes = 0;
            copy.onValueChanged.AddListener(_ => changes++);
            search.Select();
            typeof(InputField).GetMethod("ActivateInputFieldInternal", Flags).Invoke(search, null);
            var layer = copy.transform.Find("Mgs.CountryResults").GetComponent<Canvas>();
            Canvas.ForceUpdateCanvases();
            Check(layer.overrideSorting && layer.sortingOrder == 30000 &&
                layer.GetComponent<GraphicRaycaster>().isActiveAndEnabled, "country search overlay");
            search.text = "кАн";
            search.ProcessEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.Escape });
            search.DeactivateInputField();
            Check(copy.captionText.enabled && Plugin.CountryValue(copy) == 0 && changes == 0 &&
                search.text.Length == 0, "country search Escape");
            search.Select();
            typeof(InputField).GetMethod("ActivateInputFieldInternal", Flags).Invoke(search, null);
            search.text = "Кан";
            var panel = copy.transform.Find("Mgs.CountryResults");
            Toggle[] Matches() => panel.GetComponentsInChildren<Toggle>();
            Check(Matches().Length > 1 && Matches()[0].GetComponentInChildren<Text>().text == "Канада" &&
                Plugin.CountryValue(copy) == 0 && changes == 0, "country search case and prefix");
            foreach (var t in scene.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 29;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0,0,370,340), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(Path.Combine(Plugin.Root, "search.png"), pixels.EncodeToPNG());
            search.text = "канад";
            Check(Matches().Length == 1, "country search narrows");
            search.onSubmit.Invoke(search.text);
            Check(changes == 1 && Plugin.CountryValue(copy) == 7 && copy.captionImage.sprite.name == "ca",
                "country search Enter");
            search.Select();
            search.text = "фывапр";
            Check(!panel.gameObject.activeSelf && changes == 1, "country search no result");
            search.text = "";
            Check(Matches().Length == 250 && layer.overrideSorting &&
                layer.sortingOrder == 30000, "country search clear restores overlay");
            search.text = "япон";
            var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
            Matches()[0].OnPointerDown(pointer);
            Matches()[0].OnPointerClick(pointer);
            Check(Plugin.CountryValue(copy) == 1 && changes == 2, "country search row click");
            copy.SetValueWithoutNotify(copy.options.FindIndex(x => x.image.name == "us"));
            copy.Show();
            foreach (var t in scene.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 29;
            foreach (var group in scene.GetComponentsInChildren<CanvasGroup>()) group.alpha = 1;
            Canvas.ForceUpdateCanvases();
            Check(scene.GetComponentsInChildren<Toggle>().Length >= 250, "country rows open");
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0,0,370,340), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(Path.Combine(Plugin.Root, "countries.png"), pixels.EncodeToPNG());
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
