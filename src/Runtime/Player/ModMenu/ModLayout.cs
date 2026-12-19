using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Mgs.Host;

internal sealed partial class ModWindow
{
    Button MakeButton(Transform parent, string caption, UnityAction click)
    {
        var button = Object.Instantiate(template, parent, false);
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(click);
        var label = button.GetComponentInChildren<Text>(true);
        var localizer = label.GetComponent<setText>();
        if (localizer) localizer.enabled = false;
        label.text = caption;
        return button;
    }

    static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    Button Action(string caption, int x, int y, int width, UnityAction click)
    {
        var button = MakeButton(window, caption, click);
        Place((RectTransform)button.transform, x, y, width, 32);
        return button;
    }

    Text Label(string value, int x, int y, int width, bool left = false,
        Transform parent = null)
    {
        var obj = new GameObject("Label", typeof(RectTransform), typeof(Text));
        obj.layer = window.gameObject.layer;
        var text = obj.GetComponent<Text>();
        text.transform.SetParent(parent ?? window, false);
        Place(text.rectTransform, x, y, width, 34);
        var source = template.GetComponentInChildren<Text>(true);
        text.font = source.font;
        text.fontSize = source.fontSize;
        text.fontStyle = source.fontStyle;
        text.color = source.color;
        text.supportRichText = text.raycastTarget = false;
        text.alignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 11;
        text.resizeTextMaxSize = source.fontSize;
        text.text = value;
        return text;
    }

    void Draw()
    {
        Clear();
        var obj = new GameObject("MTSXModWindow", typeof(RectTransform), typeof(Image));
        obj.layer = main.gameObject.layer;
        window = (RectTransform)obj.transform;
        window.SetParent(main.parent, false);
        Place(window, 0, 0, 960, 604);
        var frame = main.GetComponent<Image>();
        var image = obj.GetComponent<Image>();
        image.sprite = frame.sprite;
        image.type = frame.type;
        image.color = frame.color;
        var shadow = main.GetComponent<Shadow>();
        var effect = obj.AddComponent<Shadow>();
        effect.effectColor = shadow.effectColor;
        effect.effectDistance = shadow.effectDistance;
        Object.Instantiate(main.Find("Fill_Window"), window, false);
        Label(T("Моды", "Mods"), 0, 266, 300).resizeTextMaxSize = 24;
        Label(T("Установлено", "Installed") + "   " + mods.Count, -330, 266, 230, true);
        int enabled = mods.Count(m => !m.Disabled && !m.Blocked);
        Label(T("Включено", "Enabled") + $"   {enabled}/{mods.Count}", 345, 266, 200)
            .alignment = TextAnchor.MiddleRight;
        DrawTable();
        bool changed = mods.Any(m => initial[m.Key] != m.Disabled);
        Label(changed ? T("Для применения изменений перезапусти игру",
            "Restart the game to apply changes") : "", 0, -216, 800);
        Label(notice, 0, -256, 440);
        var verify = Action(check == null ? T("Проверить версии", "Check versions") :
            T("Проверка...", "Checking..."), -344, -256, 208, CheckVersions);
        verify.name = "Check";
        verify.interactable = check == null && mods.Count > 0;
        Action(T("Назад", "Back"), 344, -256, 208, Close).name = "Back";
    }
}
