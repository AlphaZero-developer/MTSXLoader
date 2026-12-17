using UnityEngine.UI;

namespace Mgs.Host;

public sealed class Countries : ICountryModule
{
    public void CountryFlags(GUI_Main __instance)
    {
        WorldCountries.Extend(__instance);
        SoloCountries.Attach(__instance);
    }

    public void CountryName(textScript __instance, settingsScript ___settings_, int __0, ref string __result)
    {
        if (__0 >= 53 && __0 < WorldCountries.Length && (__0 == 53 || __0 >= 64))
            __result = WorldCountries.Name(__0, WorldCountries.Language(__instance,
                ___settings_.language), WorldCountries.Kazakhstan(__instance));
    }

    public void CountryPicker(mpMain __instance, mainScript ___mS_, textScript ___tS_, GUI_Main ___guiMain_)
    {
        var box = __instance.uiObjects[28].GetComponent<Dropdown>();
        if (box.options.Count != 64 || !box.itemText || !box.captionText) return;
        WorldCountries.Extend(___guiMain_);
        bool kazakh = WorldCountries.Kazakhstan(___tS_);
        if (kazakh) ___guiMain_.flagSprites[53] = ___guiMain_.flagSprites[65];
        int language = WorldCountries.Language(___tS_, ___mS_.settings_.language);
        WorldCountries.Fill(box, language, ___mS_.GetCountryID(), kazakh);
        box.GetComponent<CountryRows>().Bind(box, ___mS_);
    }

    public int CountryValue(Dropdown box)
    {
        var state = box.GetComponent<CountryRows>();
        return state && state.Ids?.Length == box.options.Count ? state.Ids[box.value] : box.value;
    }
}
