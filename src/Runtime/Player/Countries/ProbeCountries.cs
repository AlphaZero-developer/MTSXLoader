using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    System.Collections.IEnumerator LoadCountries()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(2);
        for (int i = 0; i < 120; i++)
        {
            yield return null;
            if (Resources.FindObjectsOfTypeAll<mpMain>().Length != 0) break;
        }
        try { TestCountries(); Write("COMPLETE"); }
        catch (System.Exception ex) { Write("FAIL " + ex); }
        quit = 3;
    }

    void TestCountries()
    {
        var start = Resources.FindObjectsOfTypeAll<Menu_Start>().First();
        var label = Plugin.AttachVersion(start);
        var original = start.uiObjects[0].GetComponent<RectTransform>();
        Write($"MENU {start.GetComponent<RectTransform>().rect} native={original.anchorMin} {original.anchoredPosition} {original.rect}");
        Check(label == Plugin.AttachVersion(start) && !label.raycastTarget &&
            label.text.Contains("MTSXLoader ") && label.text.Contains("Countries ") &&
            label.text.Contains("AutoAddons "), "MENU versions");
        PreviewMenu(start);
        TestAddons();
        var menus = Resources.FindObjectsOfTypeAll<mpMain>();
        Check(menus.Length > 0, "COUNTRIES menus=" + menus.Length);
        foreach (var menu in menus)
        {
            var box = menu.uiObjects[28].GetComponent<Dropdown>();
            Write("COUNTRIES picker=" + box.name + " font=" + box.itemText.fontSize + " size=" + box.GetComponent<RectTransform>().rect);
            typeof(mpMain).GetMethod("FindScripts", Flags).Invoke(menu, null);
            var main = (mainScript)typeof(mpMain).GetField("mS_", Flags).GetValue(menu);
            var gui = (GUI_Main)typeof(mpMain).GetField("guiMain_", Flags).GetValue(menu);
            Write($"COUNTRIES flags={gui.flagSprites.Length} count={main.tS_.country_EN.Length} kazakh={WorldCountries.Kazakhstan(main.tS_)}");
            Check(gui.flagSprites.Length == 251 && main.tS_.GetCountry(250) != "<Missing Text>", "country lookup in scene");
            var copy = Object.Instantiate(box);
            copy.gameObject.SetActive(true);
            copy.onValueChanged = new Dropdown.DropdownEvent();
            WorldCountries.Fill(copy, 9, 1, true);
            Check(copy.options.Count == 250 && copy.options.All(o => o.image && !string.IsNullOrEmpty(o.text)), "250 country flags");
            Check(copy.options[0].text == "Австралия" && copy.captionText.text == "Япония" &&
                copy.captionImage.sprite.name == "jp" && Plugin.CountryValue(copy) == 1, "country order and selected identity");
            for (int i = 0; i < copy.options.Count; i++)
            {
                copy.SetValueWithoutNotify(i);
                if (WorldCountries.Name(Plugin.CountryValue(copy), 9, true) != copy.captionText.text)
                    throw new System.Exception("Country mismatch " + i);
            }
            Check(copy.options.Select(o => o.image.name).Distinct().Count() == 250, "unique country IDs");
            WorldCountries.Fill(copy, 9, 53, false);
            Check(copy.captionImage.sprite.name == "cl", "vanilla Chile");
            WorldCountries.Fill(copy, 9, 53, true);
            Check(copy.captionImage.sprite.name == "kz", "RealismMod Kazakhstan");
            Check(!main.multiplayer, "country test offline");
            var previous = main.myPubS_;
            var holder = new GameObject("Test publisher");
            holder.SetActive(false);
            main.myPubS_ = holder.AddComponent<publisherScript>();
            main.myPubS_.country = 1;
            menu.uiObjects[28] = copy.gameObject;
            try
            {
                copy.options = Enumerable.Range(0, 64).Select(i => new Dropdown.OptionData(main.tS_.GetCountry(i))).ToList();
                Plugin.CountryPicker(menu, main, main.tS_, gui);
                Check(copy.options.Count == 250 && Plugin.CountryValue(copy) == 1, "country picker hook");
                copy.SetValueWithoutNotify(copy.options.FindIndex(x => x.image.name == "zw"));
                typeof(mpMain).GetMethod("DROPDOWN_Country", Flags).Invoke(menu, null);
                Check(main.myPubS_.country == 250, "country selection sent through native handler");
            }
            finally
            {
                menu.uiObjects[28] = box.gameObject;
                main.myPubS_ = previous;
                Object.Destroy(holder);
            }
            int locale = WorldCountries.Language(main.tS_, 0);
            Check(locale == (main.tS_.country_EN[0].Trim() == "США" ? 9 : 0) &&
                WorldCountries.Language(main.tS_, 1) == 1, "country translation EN slot " + locale);
            if (main.settings_.language == 0 && locale == 9)
            {
                Check(copy.options[0].text == "Австралия" &&
                    main.tS_.GetCountry(250) == "Зимбабве", "country Russian RealismMod hook");
                copy.SetValueWithoutNotify(copy.options.FindIndex(x => x.image.name == "us"));
            }
            else WorldCountries.Fill(copy, 9, 0, true);
            RenderCountries(copy);
            break;
        }
    }
}
