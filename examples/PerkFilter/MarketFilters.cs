using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace PerkFilter;

internal sealed class MarketFilters : MonoBehaviour
{
    internal Action<string> Log;
    Menu_Arbeitsmarkt menu;
    Dropdown perk, job;
    RectTransform scroll;
    Vector2 original;
    Action populate;
    readonly List<int> ids = new() { -1 };
    GameObject[] UI => menu.uiObjects;
    const float Space = 38;
    bool refresh;

    void OnEnable()
    {
        try
        {
            if (!perk) Build();
            refresh = true;
        }
        catch (Exception ex) { Disable(ex); }
    }

    void Build()
    {
        menu = GetComponent<Menu_Arbeitsmarkt>();
        var method = typeof(Menu_Arbeitsmarkt).GetMethod("SetData",
            BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
        if (method == null) throw new MissingMethodException("Menu_Arbeitsmarkt.SetData()");
        populate = (Action)method.CreateDelegate(typeof(Action), menu);
        var gui = FindObjectOfType<GUI_Main>(true);
        var texts = FindObjectOfType<textScript>(true);
        var russian = texts.GetText(138).Contains("Программист");
        var jobs = new List<string> { russian ? "Все профессии" : "All professions" };
        for (int i = 0; i < 8; i++) jobs.Add(texts.GetText(137 + i));
        var names = new List<string> { russian ? "Любой перк" : "Any perk" };
        // Slot zero belongs to the player. Some later slots are empty.
        for (int i = 1; i < gui.uiPerks.Length; i++)
        {
            var icon = gui.uiPerks[i];
            if (!icon) continue;
            var hint = icon.GetComponentInChildren<tooltip>(true);
            if (!hint) continue;
            var label = Regex.Split(texts.GetText(hint.textID), @"</b>|<br\s*/?>|[\r\n]")[0];
            names.Add(Regex.Replace(label, "<[^>]*>", "").Trim());
            ids.Add(i);
        }
        if (names.Count < 2) throw new InvalidOperationException("Missing perk labels");
        var view = (RectTransform)UI[0].GetComponentInParent<ScrollRect>().transform;
        var source = UI[1].GetComponent<Dropdown>();
        float width = view.rect.width;
        float center = view.anchoredPosition.x;
        float top = view.anchoredPosition.y + view.rect.yMax - Space / 2;
        perk = Make(source, "PerkFilter", names, center - width / 4, top, width / 2 - 8);
        job = Make(source, "JobFilter", jobs, center + width / 4, top, width / 2 - 8);
        scroll = view;
        original = view.offsetMax;
        view.offsetMax -= Vector2.up * Space;
        UI[38].GetComponent<Toggle>().onValueChanged.AddListener(NegativeChanged);
    }

    Dropdown Make(Dropdown source, string key, List<string> labels, float x, float y, float width)
    {
        var copy = Instantiate(source, source.transform.parent);
        copy.name = key;
        copy.onValueChanged = new Dropdown.DropdownEvent();
        copy.ClearOptions();
        copy.AddOptions(labels);
        copy.SetValueWithoutNotify(0);
        copy.RefreshShownValue();
        var rect = (RectTransform)copy.transform;
        rect.anchoredPosition = new Vector2(x, y);
        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        foreach (var text in new[] { copy.captionText, copy.itemText })
        {
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = text.fontSize;
            text.resizeTextForBestFit = true;
        }
        copy.onValueChanged.AddListener(Change);
        return copy;
    }

    void NegativeChanged(bool value) => refresh = true;

    void Change(int value)
    {
        try
        {
            UI[5].GetComponent<Toggle>().isOn = false;
            populate();
            Apply();
            scroll.GetComponent<ScrollRect>().verticalNormalizedPosition = 1;
        }
        catch (Exception ex) { Disable(ex); }
    }

    void LateUpdate()
    {
        if (!refresh && perk.value == 0 && job.value == 0) return;
        try { Apply(); }
        catch (Exception ex) { Disable(ex); }
    }

    void Apply()
    {
        refresh = false;
        int id = ids[perk.value], profession = job.value - 1;
        var list = UI[0].transform;
        for (int i = list.childCount - 1; i >= 0; i--)
        {
            var row = list.GetChild(i);
            var candidate = row.GetComponent<Item_Arbeitsmarkt>().charAM_;
            if (row.gameObject.activeSelf && candidate &&
                (profession < 0 || profession == candidate.beruf) &&
                (id < 0 || (candidate.perks != null && id < candidate.perks.Length &&
                            candidate.perks[id]))) continue;
            // Native bulk actions iterate every child, including inactive rows.
            // OnDisable destroys the UI row, leaving the applicant intact.
            row.SetParent(menu.transform, false);
            row.gameObject.SetActive(false);
        }
        UI[6].SetActive(list.childCount == 0);
    }

    void Disable(Exception ex)
    {
        Log?.Invoke("Market filter disabled: " + ex);
        Restore();
    }

    internal void Restore()
    {
        enabled = false;
        if (perk) Destroy(perk.gameObject);
        if (job) Destroy(job.gameObject);
        if (!scroll) return;
        scroll.offsetMax = original;
        UI[38].GetComponent<Toggle>().onValueChanged.RemoveListener(NegativeChanged);
        scroll = null;
        if (menu.isActiveAndEnabled) populate();
    }
}
