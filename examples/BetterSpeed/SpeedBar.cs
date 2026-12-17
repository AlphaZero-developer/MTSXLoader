using System;
using UnityEngine;
using UnityEngine.UI;

namespace BetterSpeed;

internal sealed class SpeedBar : MonoBehaviour
{
    internal Action<string> Log;
    readonly int[] factors = { 5, 10, 25 };
    readonly Button[] buttons = new Button[3];
    mainScript main;
    GUI_Main gui;
    Button fast;
    Image indicator;

    void Start()
    {
        main = GetComponent<mainScript>();
        gui = main.guiMain_ ?? FindObjectOfType<GUI_Main>(true);
        try
        {
            fast = gui.uiObjects[205].GetComponent<Button>();
            indicator = gui.uiObjects[14].GetComponent<Image>();
            var parent = fast.transform.parent;
            var font = parent.Find("TextMoney").GetComponent<Text>().font;
            if (!font || !indicator.transform.IsChildOf(fast.transform))
                throw new InvalidOperationException("Unexpected speed controls");
            for (int i = 0; i < buttons.Length; i++)
                Add(i, (RectTransform)gui.uiObjects[203 + i].transform, font);
        }
        catch (Exception ex)
        {
            Log("BetterSpeed cannot bind GUI_Main speed buttons 203-205: " + ex.Message);
            enabled = false;
        }
    }

    bool CanChange() => fast.isActiveAndEnabled && fast.IsInteractable() &&
        (!main.multiplayer || (main.mpCalls_ && (main.mpCalls_.isServer ||
            (main.mpCalls_.isClient && main.settings_allGamespeed))));

    void Add(int index, RectTransform stock, Font font)
    {
        int factor = factors[index];
        var obj = new GameObject("BetterSpeed" + factor, typeof(RectTransform),
            typeof(Image), typeof(Button));
        obj.layer = stock.gameObject.layer;
        var button = buttons[index] = obj.GetComponent<Button>();
        var rect = (RectTransform)obj.transform;
        rect.SetParent(stock.parent, false);
        rect.anchorMin = stock.anchorMin;
        rect.anchorMax = stock.anchorMax;
        rect.sizeDelta = new Vector2(29, 22);
        rect.anchoredPosition = stock.anchoredPosition + Vector2.up * 39;
        var image = obj.GetComponent<Image>();
        button.targetGraphic = image;
        var colors = ColorBlock.defaultColorBlock;
        colors.highlightedColor = new Color32(205, 233, 255, 255);
        colors.pressedColor = new Color32(160, 192, 220, 255);
        colors.fadeDuration = .05f;
        button.colors = colors;
        var edge = obj.AddComponent<Outline>();
        edge.effectColor = new Color32(35, 38, 40, 255);
        edge.effectDistance = new Vector2(1, -1);
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() =>
        {
            if (CanChange())
                gui.BUTTON_GameSpeed(factor);
        });
        var label = new GameObject("Value", typeof(RectTransform), typeof(Text));
        label.layer = obj.layer;
        var text = label.GetComponent<Text>();
        text.rectTransform.SetParent(rect, false);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.sizeDelta = Vector2.zero;
        text.font = font;
        text.fontSize = 13;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.text = "×" + factor;
        text.color = new Color32(30, 34, 38, 255);
    }

    void LateUpdate()
    {
        if (!fast || !indicator) { enabled = false; return; }
        var speed = main.GetGameSpeed();
        bool hideFast = false;
        for (int i = 0; i < buttons.Length; i++)
        {
            var button = buttons[i];
            bool visible = fast.isActiveAndEnabled;
            if (button.gameObject.activeSelf != visible) button.gameObject.SetActive(visible);
            if (!visible) continue;
            button.interactable = CanChange();
            var board = gui.uiObjects[206];
            var slot = (RectTransform)gui.uiObjects[203 + i].transform;
            var offset = main.multiplayer && board && board.activeInHierarchy
                ? ((RectTransform)board.transform).rect.height + 2 : 0;
            ((RectTransform)button.transform).anchoredPosition =
                slot.anchoredPosition + Vector2.up * (39 + offset);
            bool selected = speed == factors[i];
            if (selected) hideFast = true;
            button.image.color = selected ? new Color32(131, 192, 230, 255)
                : new Color32(237, 237, 237, 255);
        }
        if (indicator.enabled == hideFast) indicator.enabled = !hideFast;
    }

    void OnDisable()
    {
        if (indicator) indicator.enabled = true;
        foreach (var button in buttons)
            if (button) Destroy(button.gameObject);
        if (!main || main.multiplayer) return;
        if (Array.Exists(factors, x => x == main.GetGameSpeed())) main.SetGameSpeed(1);
        if (Array.Exists(factors, x => x == main.gameSpeedOrg)) main.gameSpeedOrg = 1;
    }
}
