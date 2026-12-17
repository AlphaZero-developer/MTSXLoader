using System;
using UnityEngine;
using UnityEngine.UI;

namespace Currencies;

internal static class Picker
{
    internal static bool Supported(Font font, string sign)
    {
        foreach (char c in sign) if (!font.HasCharacter(c)) return false;
        return true;
    }

    static RectTransform Box(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        obj.layer = parent.gameObject.layer;
        var rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    internal static Button Button(Transform parent, string name, Vector2 pos, Vector2 size, Color bg)
    {
        var rect = Box(parent, name, pos, size);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = bg;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.highlightedColor = new Color32(194, 225, 247, 255);
        colors.pressedColor = new Color32(144, 191, 226, 255);
        colors.fadeDuration = .05f;
        button.colors = colors;
        return button;
    }

    internal static Text Sign(Transform parent, Font font, Vector2 offset, int size)
    {
        var rect = Box(parent, "Unit", offset, new Vector2(36, 32));
        rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
        var text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.fontStyle = FontStyle.Bold;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.color = new Color32(255, 170, 0, 255);
        var edge = rect.gameObject.AddComponent<Outline>();
        edge.effectColor = new Color32(32, 24, 12, 255);
        edge.effectDistance = new Vector2(1, -1);
        return text;
    }

    internal static Button Popup(Button trigger, Font native, Font symbols, string[] codes,
        string[] signs, Button[] choices, Action<int> select)
    {
        var slot = (RectTransform)trigger.transform;
        var blocker = Button(slot.parent, "CurrencyMenu", Vector2.zero, Vector2.zero, Color.clear);
        var root = (RectTransform)blocker.transform;
        root.anchorMax = Vector2.one;
        var heading = Box(root, "Rate", slot.anchoredPosition + new Vector2(0, 261),
            new Vector2(280, 27));
        heading.gameObject.AddComponent<Image>().color = new Color32(27, 105, 154, 255);
        var rate = Box(heading, "Value", new Vector2(140, 13.5f),
            new Vector2(274, 25)).gameObject.AddComponent<Text>();
        rate.font = native;
        rate.fontStyle = FontStyle.Bold;
        rate.fontSize = 14;
        rate.alignment = TextAnchor.MiddleCenter;
        rate.raycastTarget = false;
        var auto = Button(root, "Auto", slot.anchoredPosition + new Vector2(0, 233),
            new Vector2(280, 29), Color.white);
        auto.onClick.AddListener(() => select(-1));
        var title = Box(auto.transform, "Label", new Vector2(140, 14.5f),
            new Vector2(275, 27)).gameObject.AddComponent<Text>();
        title.font = native;
        title.fontSize = 14;
        title.fontStyle = FontStyle.Bold;
        title.alignment = TextAnchor.MiddleCenter;
        title.raycastTarget = false;
        title.color = new Color32(35, 35, 35, 255);
        var panel = Box(root, "Options", slot.anchoredPosition + new Vector2(0, 126),
            new Vector2(280, 186));
        panel.gameObject.AddComponent<Image>().color = new Color32(50, 50, 50, 255);
        var shadow = panel.gameObject.AddComponent<Shadow>();
        shadow.effectDistance = new Vector2(2, -2);
        for (int i = 0; i < codes.Length; i++)
        {
            int index = i;
            var cell = Button(panel, codes[i], new Vector2(48 + 92 * (i % 3), 168 - 30 * (i / 3)),
                new Vector2(91, 29), Color.white);
            choices[i] = cell;
            var state = cell.colors;
            state.disabledColor = new Color32(192, 192, 192, 255);
            cell.colors = state;
            cell.onClick.AddListener(() => select(index));
            var symbol = Sign(cell.transform, symbols, new Vector2(-26, 1),
                signs[i].Length == 1 ? 18 : signs[i].Length == 2 ? 14 : 12);
            symbol.text = Supported(symbols, signs[i]) ? signs[i] : codes[i];
            var code = Box(cell.transform, "Code", new Vector2(61, 14.5f),
                new Vector2(52, 26)).gameObject.AddComponent<Text>();
            code.font = native;
            code.fontStyle = FontStyle.Bold;
            code.fontSize = 14;
            code.alignment = TextAnchor.MiddleCenter;
            code.raycastTarget = false;
            code.text = codes[i];
            code.color = new Color32(35, 35, 35, 255);
        }
        return blocker;
    }
}
