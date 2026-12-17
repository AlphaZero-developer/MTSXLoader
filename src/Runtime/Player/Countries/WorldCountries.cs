using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Mgs.Host;

internal static class WorldCountries
{
    // Preserve native publisher/save IDs. Slot 53 varies between the two data sets.
    const string Native = "us jp gb cn kr de fr ca ru es it pl se au at fi ch tr nl ua cz sk mx hu br pt ar ro th ph bg dk eg gr in il nz no pk ge ie za ir my is id co be lu bd vn pe ve cl et ng ke ee lv lt am az si hr";
    static readonly string[] Base = Native.Split(' ');
    static readonly Dictionary<string,string[]> Names = new();
    static readonly Dictionary<string,Sprite> Images = new();
    static readonly string[] Codes;
    static readonly string[] Languages = "en de tr zh fr es ko pt hu ru zh pl cs ar it ro ja uk es th".Split(' ');

    static WorldCountries()
    {
        using var reader = new StreamReader(typeof(WorldCountries).Assembly.GetManifestResourceStream("Mgs.CountryNames"));
        string line;
        while ((line = reader.ReadLine()) != null)
        {
            var fields = line.Split('\t');
            Names.Add(fields[0], fields);
        }
        Codes = Base.Concat(new[] { "cl", "kz" }).Concat(Names.Keys.Except(Base).Where(x => x != "kz")
            .OrderBy(x => x, StringComparer.Ordinal)).ToArray();
    }

    // RealismMod ships its Russian translation in the English language slot.
    internal static int Language(textScript text, int language) =>
        language == 0 && text && text.country_EN?.Length >= 2 &&
        text.country_EN[0]?.Trim() == "США" && text.country_EN[1]?.Trim() == "Япония"
            ? 9 : language;

    internal static bool Kazakhstan(textScript text) =>
        text && text.country_EN?.Length == 64 && text.country_EN[53]?.Trim() == "Казахстан";

    internal static string Name(int id, int language, bool kazakh)
    {
        var code = id == 53 && kazakh ? "kz" : Codes[id];
        return Names[code][language >= 0 && language < Languages.Length ? language + 1 : 1];
    }

    internal static int Length => Codes.Length;

    internal static System.Globalization.CultureInfo Culture(int language) =>
        System.Globalization.CultureInfo.GetCultureInfo(
            Languages[language >= 0 && language < Languages.Length ? language : 0]);

    static void Load()
    {
        if (Images.TryGetValue("us", out var us) && us) return;
        Images.Clear();
        using var reader = new BinaryReader(typeof(WorldCountries).Assembly.GetManifestResourceStream("Mgs.CountryFlags"));
        foreach (var code in Names.Keys.OrderBy(x => x, StringComparer.Ordinal))
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(reader.ReadBytes(reader.ReadInt32()), true)) throw new InvalidDataException(code);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.hideFlags = HideFlags.HideAndDontSave;
            var sprite = Sprite.Create(texture, new Rect(0,0,48,36), new Vector2(.5f,.5f), 100, 0, SpriteMeshType.FullRect);
            sprite.name = code;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Images.Add(code, sprite);
        }
    }

    internal static void Extend(GUI_Main gui)
    {
        if (!gui || gui.flagSprites == null || gui.flagSprites.Length >= Codes.Length) return;
        Load();
        int old = gui.flagSprites.Length;
        Array.Resize(ref gui.flagSprites, Codes.Length);
        for (int i = old; i < Codes.Length; i++) gui.flagSprites[i] = Images[Codes[i]];
    }

    internal static void Fill(Dropdown box, int language, int selected, bool kazakh)
    {
        Load();
        if (language < 0 || language >= Languages.Length) language = 0;
        var comparer = StringComparer.Create(Culture(language), true);
        var ids = Enumerable.Range(0, Codes.Length).Where(i => i != (kazakh ? 65 : 64))
            .OrderBy(i => Name(i, language, kazakh), comparer).ToArray();
        int index = Array.IndexOf(ids, selected);
        if (index < 0) index = Array.IndexOf(ids, 0);
        var state = box.GetComponent<CountryRows>() ?? box.gameObject.AddComponent<CountryRows>();
        state.Ids = ids;
        box.captionImage = Icon(box.captionText, 9);
        box.itemImage = Icon(box.itemText, 21);
        box.options = ids.Select(i => new Dropdown.OptionData(Name(i, language, kazakh),
            Images[i == 53 && kazakh ? "kz" : Codes[i]])).ToList();
        box.SetValueWithoutNotify(index);
        box.RefreshShownValue();
        CountrySearch.Attach(box, Culture(language));
    }

    static Image Icon(Text label, int left)
    {
        var rect = label.rectTransform;
        var parent = rect.parent;
        var existing = parent.Find("Mgs.Flag");
        if (existing) return existing.GetComponent<Image>();
        var icon = new GameObject("Mgs.Flag", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        icon.layer = label.gameObject.layer;
        var image = icon.GetComponent<Image>();
        image.raycastTarget = false;
        image.preserveAspect = true;
        var flag = image.rectTransform;
        flag.SetParent(parent, false);
        flag.anchorMin = flag.anchorMax = flag.pivot = new Vector2(0, .5f);
        flag.anchoredPosition = new Vector2(left, 0);
        flag.sizeDelta = new Vector2(16, 12);
        rect.offsetMin = new Vector2(left + 22, rect.offsetMin.y);
        label.alignment = TextAnchor.MiddleLeft;
        label.resizeTextForBestFit = true;
        label.resizeTextMaxSize = label.fontSize;
        label.resizeTextMinSize = 9;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        return image;
    }
}
