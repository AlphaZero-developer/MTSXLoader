using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Mgs.Host;

internal sealed class Panel
{
    GameObject root;
    Func<bool> visible;
    readonly List<(string, Action)> buttons = new();
    Font font;
    Sprite sprite;

    internal void Close()
    {
        if (root)
        {
            root.SetActive(false);
            UnityEngine.Object.Destroy(root);
        }
        root = null;
        visible = null;
        buttons.Clear();
    }

    internal void Tick()
    {
        if (visible != null && (!root || !visible())) Close();
    }

    internal void Add(string name, Action action) => buttons.Add((name, action));

    internal void Show(Component source, Func<bool> show)
    {
        var canvas = source.GetComponentInParent<Canvas>();
        if (buttons.Count == 0 || !canvas) return;
        var template = source.GetComponentInChildren<Button>(true);
        var image = template ? template.targetGraphic as Image : null;
        sprite = image ? image.sprite : null;
        var label = source.GetComponentInChildren<Text>(true);
        if (!label || !label.font) label = canvas.GetComponentInChildren<Text>(true);
        if (!label || !label.font) return;
        font = label.font;
        visible = show;
        root = new GameObject("MgsActions", typeof(RectTransform));
        var rect = (RectTransform)root.transform;
        rect.SetParent(canvas.rootCanvas.transform, false);
        rect.pivot = rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(-12, 0);
        rect.sizeDelta = new Vector2(222, 0);
        Page(0);
    }

    void Page(int offset)
    {
        foreach (Transform child in root.transform) UnityEngine.Object.Destroy(child.gameObject);
        int size = Math.Min(6, buttons.Count - offset);
        for (int i = 0; i < size; i++)
        {
            var item = buttons[i + offset];
            ButtonRow(i, size, item.Item1, () =>
            {
                if (visible != null && visible()) Plugin.Mods.Try(item.Item2);
                Close();
            });
        }
        if (buttons.Count > 6)
            ButtonRow(size, size, "…", () => Page((offset + size) % buttons.Count));
    }

    void ButtonRow(int i, int count, string title, Action run)
    {
        var go = new GameObject("Action", typeof(RectTransform), typeof(Image), typeof(Button));
        var rect = (RectTransform)go.transform;
        rect.SetParent(root.transform, false);
        rect.sizeDelta = new Vector2(222, 38);
        rect.anchoredPosition = new Vector2(0, ((count - 1) * .5f - i) * 41);
        var background = go.GetComponent<Image>();
        background.sprite = sprite;
        if (sprite && sprite.border != Vector4.zero) background.type = Image.Type.Sliced;
        background.color = new Color32(30, 41, 59, 255);
        var button = go.GetComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(() => run());
        var text = new GameObject("Caption", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        text.rectTransform.SetParent(rect, false);
        text.rectTransform.sizeDelta = new Vector2(210, 36);
        text.font = font;
        text.fontSize = 16;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 11;
        text.resizeTextMaxSize = 16;
        text.alignment = TextAnchor.MiddleCenter;
        text.supportRichText = false;
        text.raycastTarget = false;
        text.text = title;
    }
}
