using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CountryEras;

internal sealed class CountryMenus : IDisposable
{
    readonly Menu_NewGame normal = Object.FindObjectOfType<Menu_NewGame>(true);
    readonly Menu_NewGame_Sandbox sandbox = Object.FindObjectOfType<Menu_NewGame_Sandbox>(true);
    readonly Menu_Firmenstandort location = Object.FindObjectOfType<Menu_Firmenstandort>(true);
    readonly mpMain lobby = Object.FindObjectOfType<mpMain>(true);
    readonly Dropdown normalYear, sandboxYear, lobbyYear, picker;
    readonly Dictionary<int, Transform> rows = new();
    readonly Transform firstRow;
    bool initialized;

    internal CountryMenus()
    {
        if (normal) normalYear = normal.uiObjects[2].GetComponent<Dropdown>();
        if (sandbox) sandboxYear = sandbox.uiObjects[2].GetComponent<Dropdown>();
        if (lobby)
        {
            lobbyYear = lobby.uiObjects[32].GetComponent<Dropdown>();
            picker = lobby.uiObjects[28].GetComponent<Dropdown>();
        }
        // The native menu sorts its children on first opening. Capture the ID order before Start.
        if (!location) return;
        var root = location.uiObjects[0].transform;
        firstRow = root.GetChild(0);
        foreach (int id in CountryNames.Native.Keys)
            if (id < root.childCount) rows.Add(id, root.GetChild(id));
    }

    internal Dropdown Picker => lobby && lobby.isActiveAndEnabled ? picker : null;
    internal bool LocationOpen(textScript text)
    {
        if (!location || !location.isActiveAndEnabled) return false;
        // The game binds all children to consecutive IDs at Start. Extend only after that.
        if (!initialized && firstRow && firstRow.name == text.GetCountry(0)) initialized = true;
        return initialized;
    }

    internal int Year(int current)
    {
        if (normal && normal.isActiveAndEnabled && normalYear) return 1976 + normalYear.value;
        if (sandbox && sandbox.isActiveAndEnabled && sandboxYear) return 1976 + sandboxYear.value;
        if (Picker && lobbyYear) return 1976 + lobbyYear.value;
        return current;
    }

    internal void Refresh(mainScript main, SdkCountries countries, bool locationOpen)
    {
        if (normal && normal.isActiveAndEnabled) normal.SetCountry(normal.country);
        if (sandbox && sandbox.isActiveAndEnabled) sandbox.SetCountry(sandbox.country);
        if (!locationOpen) return;
        bool changed = false;
        foreach (int id in countries.Rules.Keys)
        {
            if (id < 64 || rows.ContainsKey(id)) continue;
            if (id == countries.Kazakhstan && SdkCountries.IsKazakhstan(main.tS_)) continue;
            var row = Object.Instantiate(firstRow, firstRow.parent, false);
            var button = row.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => location.BUTTON_Country(id));
            rows.Add(id, row);
            changed = true;
        }
        foreach (var pair in rows)
        {
            var row = pair.Value;
            string name = main.tS_.GetCountry(pair.Key);
            if (!row || pair.Key >= main.guiMain_.flagSprites.Length) continue;
            var image = row.GetChild(2).GetComponent<Image>();
            image.sprite = main.guiMain_.flagSprites[pair.Key];
            if (row.name == name) continue;
            row.name = name;
            row.GetChild(3).GetComponent<Text>().text = name;
            changed = true;
        }
        if (!changed) return;
        main.SortChildrenByName(location.uiObjects[0]);
        location.BUTTON_Search();
    }

    public void Dispose()
    {
        foreach (var pair in rows)
            if (pair.Key >= 64 && pair.Value) Object.Destroy(pair.Value.gameObject);
        rows.Clear();
    }

    internal void UpdatePicker(Dropdown box, textScript catalog, SdkCountries countries,
        Dictionary<int, Sprite> banners, List<Action> undo)
    {
        var options = box.options;
        // SDK 0.20 maps sorted rows to game IDs. Keep this table and the selection together.
        var state = box.GetComponent("CountryRows");
        var ids = state?.GetType().GetField("Ids", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.GetValue(state) as int[];
        bool expanded = ids != null && ids.Length == options.Count;
        if (!expanded && options.Count != 64) return;
        foreach (int id in countries.Rules.Keys)
        {
            int index = expanded ? Array.IndexOf(ids, id) : id;
            if (index < 0 || index >= options.Count) continue;
            var item = options[index];
            var text = item.text;
            var flag = item.image;
            item.text = catalog.GetCountry(id).Trim();
            if (flag && banners.TryGetValue(id, out var banner)) item.image = banner;
            undo.Add(() => { item.text = text; item.image = flag; });
        }
        if (expanded)
        {
            var locale = CultureInfo.GetCultureInfo(catalog.GetCountry(0).Trim() == "США"
                ? "ru" : "en");
            var comparer = StringComparer.Create(locale, true);
            int selected = ids[box.value];
            var items = options.ToArray();
            Array.Sort(items, ids, Comparer<Dropdown.OptionData>.Create(
                (a, b) => comparer.Compare(a.text, b.text)));
            for (int i = 0; i < items.Length; i++) options[i] = items[i];
            box.SetValueWithoutNotify(Array.IndexOf(ids, selected));
        }
        box.RefreshShownValue();
    }
}
