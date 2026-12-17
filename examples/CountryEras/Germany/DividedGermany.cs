using System;
using System.Reflection;
using Mgs.Host;
using UnityEngine;
using UnityEngine.UI;

namespace CountryEras;

// Keep all 251 positions of Countries, including the hidden Chile/Kazakhstan duplicate.
// The SDK routes GetCountry through this interface, even for IDs outside the native atlas.
internal sealed class DividedGermany : ICountryModule, IDisposable
{
    internal const int West = 5, East = 251;
    internal const string Flag = "de-east";
    static readonly FieldInfo Bridge = typeof(Plugin).GetField("Countries",
        BindingFlags.NonPublic | BindingFlags.Static);
    readonly ICountryModule countries;
    readonly GUI_Main gui;
    readonly Sprite[] original;
    Sprite[] expanded;
    internal string Name { get; private set; }

    internal static DividedGermany Attach(GUI_Main gui, Action<string> log)
    {
        if (gui.flagSprites.Length == 64) return null;
        if (gui.flagSprites.Length == East && Bridge?.GetValue(null) is ICountryModule module &&
            module.GetType().FullName == "Mgs.Host.Countries")
            return new DividedGermany(gui, module);
        log?.Invoke("East Germany disabled: expected Plugin.Countries and 251 flag slots");
        return null;
    }

    DividedGermany(GUI_Main gui, ICountryModule module)
    {
        countries = module;
        this.gui = gui;
        original = gui.flagSprites;
        // OnEnable reads the previous country and indexes the atlas before LateUpdate.
        if (PlayerPrefs.GetInt("optCountry", 0) == East) Extend();
    }

    void Extend()
    {
        if (expanded != null) return;
        expanded = new Sprite[East + 1];
        original.CopyTo(expanded, 0);
        expanded[East] = original[West];
        gui.flagSprites = expanded;
    }

    // Let the loader inspect the original module and its version in the main menu.
    internal void Prepare(bool active)
    {
        if (!active)
        {
            if (Bridge.GetValue(null) == this) Bridge.SetValue(null, countries);
            return;
        }
        Extend();
        if (Bridge.GetValue(null) == countries) Bridge.SetValue(null, this);
    }

    internal void Update(mainScript main, int year, bool choosingStart)
    {
        Name = year >= 1976 && year < 1990 ? main.tS_.GetCountry(West)?.Trim() switch
        {
            "ФРГ" => "ГДР",
            "West Germany" => "East Germany",
            _ => null
        } : null;
        if (year < 1990 || choosingStart) return;
        if (main.myPubS_ && main.myPubS_.country == East) main.SetCountryID(West);
        if (main.arrayPublisherScripts == null) return;
        foreach (var publisher in main.arrayPublisherScripts)
            if (publisher && publisher.country == East) publisher.country = West;
    }

    internal static int Selection(int id, int year) => id == East && year >= 1990 ? West : id;

    public void CountryName(textScript text, settingsScript settings, int id, ref string name)
    {
        if (id == East) name = Name ?? text.GetCountry(West);
        else countries.CountryName(text, settings, id, ref name);
    }

    public void CountryFlags(GUI_Main target) => countries.CountryFlags(target);
    public int CountryValue(Dropdown box) => countries.CountryValue(box);
    public void CountryPicker(mpMain menu, mainScript main, textScript text, GUI_Main target) =>
        countries.CountryPicker(menu, main, text, target);

    public void Dispose()
    {
        if (Bridge.GetValue(null) == this) Bridge.SetValue(null, countries);
        if (expanded != null && gui && gui.flagSprites == expanded)
        {
            Array.Copy(expanded, original, original.Length);
            gui.flagSprites = original;
        }
    }
}
