using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CountryEras;

internal sealed class CountryCalendar : MonoBehaviour
{
    internal Action<string> Log;
    readonly List<Action> undo = new();
    mainScript main;
    CountryMenus menus;
    SdkCountries countries;
    readonly Dictionary<string, CountryFlag> cache = new();
    readonly Dictionary<int, Sprite> banners = new();
    int lastYear, lastLanguage;
    string[] english, russian;
    Sprite[] flags;
    Dropdown.OptionData firstOption;
    bool locationOpen;

    void Awake()
    {
        main = GetComponent<mainScript>();
        menus = new CountryMenus();
    }

    internal void Invalidate() => lastYear = -1;

    void LateUpdate()
    {
        if (!main.tS_ || !main.guiMain_ || !main.settings_) return;
        try
        {
            int year = menus.Year(main.year);
            int language = main.settings_.language;
            var text = main.tS_;
            bool open = menus.LocationOpen(text);
            var picker = menus.Picker;
            var first = picker && picker.options.Count > 0 ? picker.options[0] : null;
            if (year == lastYear && language == lastLanguage && english == text.country_EN &&
                russian == text.country_RU && flags == main.guiMain_.flagSprites &&
                first == firstOption && locationOpen == open) return;

            Restore();
            lastYear = year;
            lastLanguage = language;
            locationOpen = open;
            english = text.country_EN;
            russian = text.country_RU;
            if (flags != main.guiMain_.flagSprites)
            {
                flags = main.guiMain_.flagSprites;
                if (flags == null) return;
                countries = new SdkCountries(flags.Length, Log);
            }
            if (countries == null) return;
            if (language == 0 || language == 9)
            {
                countries.Apply(text, language, year, undo, ReplaceFlag);
                foreach (var pair in countries.Modern)
                {
                    int id = pair.Key;
                    string code = countries.Rules[id].Code;
                    if (banners.ContainsKey(id) || !flags[id] || flags[id].name != code) continue;
                    string key = code + "-modern";
                    if (!cache.TryGetValue(key, out var icon))
                        cache.Add(key, icon = new CountryFlag(code, pair.Value));
                    SetFlag(id, icon.Badge);
                }
                int kz = countries.Kazakhstan;
                if (kz >= 64 && SdkCountries.IsKazakhstan(text))
                {
                    // The native atlas still contains Chile at 53, even in RealismMod.
                    SetFlag(53, flags[kz]);
                    if (banners.TryGetValue(kz, out var banner)) banners[53] = banner;
                }
                if (picker) menus.UpdatePicker(picker, text, countries, banners, undo);
            }
            Refresh();
            firstOption = picker && picker.options.Count > 0 ? picker.options[0] : null;
        }
        catch (Exception ex)
        {
            Log?.Invoke("Disabled country display: " + ex.Message);
            enabled = false;
        }
    }

    void ReplaceFlag(int id, string code)
    {
        if (id >= flags.Length) return;
        if (!cache.TryGetValue(code, out var icon)) cache.Add(code, icon = new CountryFlag(code));
        SetFlag(id, icon.Badge);
        banners[id] = icon.Banner;
    }

    void SetFlag(int id, Sprite sprite)
    {
        var original = flags[id];
        flags[id] = sprite;
        undo.Add(() => { if (flags[id] == sprite) flags[id] = original; });
    }

    void Refresh()
    {
        menus.Refresh(main, countries, locationOpen);
        if (!main.myPubS_) return;
        int id = main.myPubS_.country;
        if (!countries.Rules.ContainsKey(id) || id >= flags.Length) return;
        var badge = main.guiMain_.uiObjects[5];
        if (!badge) return;
        badge.GetComponent<Image>().sprite = flags[id];
        badge.GetComponent<tooltip>().c = main.tS_.GetCountry(id);
    }

    void Restore()
    {
        for (int i = undo.Count - 1; i >= 0; i--) undo[i]();
        undo.Clear();
        banners.Clear();
    }

    void OnDisable()
    {
        Restore();
        Invalidate();
    }

    void OnDestroy()
    {
        menus?.Dispose();
        foreach (var flag in cache.Values) flag.Dispose();
    }
}
