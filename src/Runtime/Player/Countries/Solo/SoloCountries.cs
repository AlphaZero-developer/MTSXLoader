using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Mgs.Host;

// CountryEras changes names and adds historical rows in LateUpdate.
[DefaultExecutionOrder(1200)]
internal sealed class SoloCountries : MonoBehaviour
{
    readonly Dictionary<int, Transform> rows = new();
    readonly HashSet<Transform> added = new();
    Menu_Firmenstandort menu;
    GUI_Main gui;
    mainScript main;
    Transform root;
    InputField search;
    bool refresh;
    string lastRussia;
    int language = -1;

    internal static void Attach(GUI_Main gui)
    {
        var menu = FindObjectOfType<Menu_Firmenstandort>(true);
        if (!menu || menu.GetComponent<SoloCountries>()) return;
        var root = menu.uiObjects[0].transform;
        if (root.childCount != 64) return;
        var instance = menu.gameObject.AddComponent<SoloCountries>();
        instance.menu = menu;
        instance.gui = gui;
        instance.root = root;
        instance.search = menu.uiObjects[6].GetComponent<InputField>();
        // Start assigns IDs by original child order, then sorts the buttons.
        for (int i = 0; i < root.childCount; i++) instance.rows.Add(i, root.GetChild(i));
        instance.search.onValueChanged.AddListener(instance.Filter);
    }

    void OnEnable() => refresh = true;

    void OnDisable()
    {
        if (search) search.SetTextWithoutNotify("");
    }

    void OnDestroy()
    {
        if (search) search.onValueChanged.RemoveListener(Filter);
    }

    void LateUpdate()
    {
        if (!main) main = FindObjectOfType<mainScript>();
        if (!main || !main.tS_ || !main.settings_ || !gui || !menu) return;
        var text = main.tS_;
        if (gui.flagSprites.Length < WorldCountries.Length || text.country_EN == null) return;
        // The panel may be activated after Update, one LateUpdate before native Start.
        if (rows.Count == 64 && rows[0].name != text.GetCountry(0)) return;
        int locale = WorldCountries.Language(text, main.settings_.language);
        string russia = text.GetCountry(8);
        if (!refresh && root.childCount == rows.Count && language == locale && lastRussia == russia)
            return;
        try
        {
            Refresh(text, locale);
            language = locale;
            lastRussia = russia;
            refresh = false;
        }
        catch (Exception ex)
        {
            Debug.LogWarning("Countries: Menu_Firmenstandort " + ex);
            enabled = false;
        }
    }

    void Refresh(textScript text, int locale)
    {
        bool kazakh = WorldCountries.Kazakhstan(text);
        if (kazakh) gui.flagSprites[53] = gui.flagSprites[65];
        // Reuse additional buttons already owned by CountryEras, regardless of script order.
        var existing = new Dictionary<string, Transform>();
        var known = new HashSet<Transform>(rows.Values);
        foreach (Transform child in root)
            if (!known.Contains(child)) existing[child.name] = child;
        var ordered = new List<Transform>();
        for (int id = 0; id < WorldCountries.Length; id++)
        {
            if (id == (kazakh ? 65 : 64)) continue;
            string name = text.GetCountry(id);
            rows.TryGetValue(id, out var row);
            if (id >= 64 && existing.TryGetValue(name, out var historical))
            {
                if (row && added.Remove(row))
                {
                    row.gameObject.SetActive(false);
                    Destroy(row.gameObject);
                }
                row = historical;
            }
            if (!row)
            {
                row = Instantiate(rows[0], root, false);
                added.Add(row);
            }
            if (!rows.TryGetValue(id, out var previous) || previous != row || refresh)
            {
                int country = id;
                var button = row.GetComponent<Button>();
                button.onClick = new Button.ButtonClickedEvent();
                button.onClick.AddListener(() => menu.BUTTON_Country(country));
                rows[id] = row;
            }
            row.name = name;
            var label = row.GetChild(3).GetComponent<Text>();
            label.text = name;
            var image = row.GetChild(2).GetComponent<Image>();
            image.sprite = gui.flagSprites[id];
            if (id >= 64) image.preserveAspect = true;
            ordered.Add(row);
        }
        var comparer = StringComparer.Create(WorldCountries.Culture(locale), true);
        ordered.Sort((a,b) => comparer.Compare(a.name, b.name));
        for (int i = 0; i < ordered.Count; i++) ordered[i].SetSiblingIndex(i);
        Filter(search.text);
    }

    void Filter(string query)
    {
        if (!isActiveAndEnabled || !menu || rows.Count < 64) return;
        string key = query.Trim();
        foreach (var pair in rows)
        {
            var row = pair.Value;
            if (!row) continue;
            bool match = key.Length == 0 || row.name.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0;
            if (!match && pair.Key == 8) match = CountrySearch.SovietAlias(row.name, key);
            if (row.gameObject.activeSelf != match) row.gameObject.SetActive(match);
        }
        menu.uiObjects[3].GetComponent<Scrollbar>().value = 1;
    }
}
