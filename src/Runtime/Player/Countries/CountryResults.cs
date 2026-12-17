using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Mgs.Host;

internal sealed class CountryResults
{
    sealed class Entry
    {
        internal Toggle Toggle;
        internal Text Label;
        internal Image Flag;
        internal Dropdown.OptionData Option;
    }

    readonly List<Entry> rows = new();
    readonly RectTransform panel;
    readonly Canvas canvas;
    readonly ScrollRect scroll;
    readonly Toggle template;
    readonly Dropdown box;
    readonly float height, max;
    readonly Action<Dropdown.OptionData> choose;
    int visible;

    internal CountryResults(Dropdown owner, Action<Dropdown.OptionData> select)
    {
        choose = select;
        box = owner;
        panel = Object.Instantiate(owner.template, owner.transform, false);
        panel.name = "Mgs.CountryResults";
        panel.gameObject.SetActive(false);
        canvas = panel.GetComponent<Canvas>() ?? panel.gameObject.AddComponent<Canvas>();
        if (!panel.GetComponent<GraphicRaycaster>()) panel.gameObject.AddComponent<GraphicRaycaster>();
        scroll = panel.GetComponent<ScrollRect>();
        template = panel.GetComponentInChildren<Toggle>(true);
        height = ((RectTransform)template.transform).rect.height;
        max = panel.rect.height;
        template.gameObject.SetActive(false);
    }

    internal bool Contains(GameObject go) => go.transform.IsChildOf(panel);

    internal void Row(int slot, int index, Dropdown.OptionData option)
    {
        if (slot == rows.Count)
        {
            var toggle = Object.Instantiate(template, scroll.content, false);
            var rect = (RectTransform)toggle.transform;
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, 1);
            rect.offsetMin = new Vector2(0, -2 - height * (slot + 1));
            rect.offsetMax = new Vector2(0, -2 - height * slot);
            var entry = new Entry
            {
                Toggle = toggle,
                Label = toggle.GetComponentInChildren<Text>(true),
                Flag = toggle.transform.Find("Mgs.Flag").GetComponent<Image>()
            };
            toggle.group = null;
            toggle.onValueChanged = new Toggle.ToggleEvent();
            toggle.onValueChanged.AddListener(_ => choose(entry.Option));
            rows.Add(entry);
        }
        var row = rows[slot];
        row.Option = option;
        row.Label.text = option.text;
        row.Flag.sprite = option.image;
        row.Toggle.SetIsOnWithoutNotify(box.value == index);
        row.Toggle.gameObject.SetActive(true);
    }

    internal void Show(int count)
    {
        for (int i = count; i < visible; i++) rows[i].Toggle.gameObject.SetActive(false);
        visible = count;
        panel.gameObject.SetActive(count > 0);
        if (count == 0) return;
        // Unity resets nested canvas sorting on activation, including after zero matches.
        canvas.overrideSorting = true;
        canvas.sortingLayerID = box.GetComponentInParent<Canvas>().sortingLayerID;
        canvas.sortingOrder = 30000;
        float size = height * count + 4;
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Min(max, size));
        scroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size);
        scroll.StopMovement();
        scroll.content.anchoredPosition = Vector2.zero;
        scroll.verticalNormalizedPosition = 1;
    }
}
