using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Mgs.Host;

internal sealed class CountrySearch : InputField
{
    Dropdown box;
    CountryResults list;
    CompareInfo comparison;
    bool editing;
    Dropdown.OptionData first;

    internal static void Attach(Dropdown owner, CultureInfo language)
    {
        var field = owner.GetComponentInChildren<CountrySearch>(true);
        if (!field)
        {
            var root = new GameObject("Mgs.CountrySearch", typeof(RectTransform), typeof(Image));
            root.layer = owner.gameObject.layer;
            var rect = (RectTransform)root.transform;
            rect.SetParent(owner.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(28, 1);
            rect.offsetMax = new Vector2(-32, -1);
            var background = root.GetComponent<Image>();
            background.color = Color.clear;
            var label = Instantiate(owner.captionText, rect, false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(3, 0);
            label.rectTransform.offsetMax = Vector2.zero;
            label.resizeTextForBestFit = false;
            label.supportRichText = false;
            label.raycastTarget = false;
            label.text = "";
            field = root.AddComponent<CountrySearch>();
            field.box = owner;
            field.targetGraphic = background;
            field.textComponent = label;
            field.transition = Transition.None;
            field.characterLimit = 64;
            field.onValueChanged.AddListener(field.Filter);
            field.onSubmit.AddListener(field.Confirm);
            field.onEndEdit.AddListener(_ =>
            {
                if (field.editing && field.wasCanceled) field.CancelSearch();
            });
        }
        field.Close();
        field.comparison = language.CompareInfo;
    }

    public override void OnSelect(BaseEventData data)
    {
        if (!box || !box.IsInteractable()) return;
        base.OnSelect(data);
        if (editing) return;
        editing = true;
        box.captionText.enabled = false;
        list ??= new CountryResults(box, Choose);
        Filter("");
    }

    void Filter(string query)
    {
        if (!editing) return;
        query = query.Trim();
        const CompareOptions mode = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        int count = 0;
        first = null;
        for (int pass = 0; pass < (query.Length == 0 ? 1 : 2); pass++)
            for (int i = 0; i < box.options.Count; i++)
            {
                var item = box.options[i];
                int at = query.Length == 0 ? 0 : comparison.IndexOf(item.text, query, mode);
                if (at < 0 && SovietAlias(item.text, query)) at = 0;
                if (at < 0 || (pass == 0) != (at == 0)) continue;
                first ??= item;
                list.Row(count++, i, item);
            }
        list.Show(count);
    }

    internal static bool SovietAlias(string name, string key)
    {
        if (name != "СССР" && name != "USSR") return false;
        string alias = key.ToUpperInvariant().Replace('C', 'С').Replace('P', 'Р');
        return "СССР".StartsWith(alias, StringComparison.Ordinal) ||
            "USSR".StartsWith(alias, StringComparison.Ordinal) ||
            "Россия".StartsWith(key, StringComparison.OrdinalIgnoreCase) ||
            "Russia".StartsWith(key, StringComparison.OrdinalIgnoreCase);
    }

    void Confirm(string query)
    {
        if (editing && first != null && query.Trim().Length > 0) Choose(first);
        else CancelSearch();
    }

    void CancelSearch()
    {
        Close();
        if (EventSystem.current && !EventSystem.current.alreadySelecting) box.Select();
    }

    void Choose(Dropdown.OptionData option)
    {
        if (!editing) return;
        Close();
        // CountryEras may have resorted the options since the row was drawn.
        int index = box.options.IndexOf(option);
        if (index >= 0) box.value = index;
        box.Select();
    }

    void Close()
    {
        editing = false;
        list?.Show(0);
        SetTextWithoutNotify("");
        if (box) box.captionText.enabled = true;
    }

    protected override void OnDisable()
    {
        Close();
        base.OnDisable();
    }

    void Update()
    {
        if (!editing) return;
        var current = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        if (current == gameObject) return;
        if (current && list.Contains(current)) return;
        Close();
    }
}
