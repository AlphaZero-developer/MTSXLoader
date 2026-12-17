using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

internal sealed partial class EraChecks
{
    static readonly (int Id, string Code, string Modern, string Old)[] Republics =
    {
        (8, "ru", "Россия", "СССР"),
        (19, "ua", "Украина", "Украинская ССР"),
        (53, "kz", "Казахстан", "Казахская ССР"),
        (92, "by", "Беларусь", "Белорусская ССР"),
        (238, "uz", "Узбекистан", "Узбекская ССР"),
        (39, "ge", "Грузия", "Грузинская ССР"),
        (61, "az", "Азербайджан", "Азербайджанская ССР"),
        (60, "am", "Армения", "Армянская ССР"),
        (162, "md", "Молдова", "Молдавская ССР"),
        (59, "lt", "Литва", "Литовская ССР"),
        (58, "lv", "Латвия", "Латвийская ССР"),
        (57, "ee", "Эстония", "Эстонская ССР"),
        (144, "kg", "Кыргызстан", "Киргизская ССР"),
        (225, "tj", "Таджикистан", "Таджикская ССР"),
        (228, "tm", "Туркменистан", "Туркменская ССР")
    };

    static string SovietCode(string code) => code == "ru" ? "su" : code + "-ssr";

    void CheckRepublics(bool old)
    {
        foreach (var (id, code, modern, historical) in Republics)
        {
            var flag = main.guiMain_.flagSprites[id];
            if (main.tS_.GetCountry(id).Trim() != (old ? historical : modern) || !flag ||
                (old ? flag.name != SovietCode(code) : flag.name == SovietCode(code)))
                throw new Exception($"Mismatch {id} {main.tS_.GetCountry(id)} {flag?.name}");
        }
        Check(main.tS_.country_EN[53].Trim() == "Казахстан" &&
            main.tS_.GetCountry(64) == "Чили" && main.guiMain_.flagSprites[64].name == "cl" &&
            main.guiMain_.flagSprites[53].name == (old ? "kz-ssr" : "kz"),
            "15 names and flags, Kazakhstan and Chile distinct");
    }

    void CheckRows(Transform list, bool old)
    {
        CheckRepublics(old);
        Check(list.childCount == 250, $"location rows {list.childCount}");
        var rows = Republics.Select(r => list.Find(main.tS_.GetCountry(r.Id))).ToArray();
        for (int i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            var sprite = main.guiMain_.flagSprites[Republics[i].Id];
            if (!row || row.GetChild(3).GetComponent<Text>().text != row.name ||
                row.GetChild(2).GetComponent<Image>().sprite != sprite ||
                (old || Republics[i].Id >= 64 || Republics[i].Id == 53) &&
                sprite.rect.width != sprite.rect.height)
                throw new Exception($"Country row {Republics[i].Code}");
        }
        CountryPreview.Grid(rows, old ? "republics-1990" : "republics-1991");
    }

    void CheckSelections(Transform list, Menu_Firmenstandort location, Menu_NewGame menu)
    {
        foreach (var r in Republics.Reverse())
        {
            location.gameObject.SetActive(true);
            list.Find(r.Old).GetComponent<Button>().onClick.Invoke();
            if (menu.country != r.Id || location.gameObject.activeSelf ||
                menu.uiObjects[6].GetComponent<Text>().text != r.Old ||
                menu.uiObjects[5].GetComponent<Image>().sprite.name != SovietCode(r.Code))
                throw new Exception("Selection mismatch: " + r.Old);
        }
        Check(menu.country == 8, "selected all 15 countries by button");
    }

    void CheckLobby(Dropdown box, int[] ids, bool old)
    {
        CheckRepublics(old);
        foreach (var (id, code, modern, historical) in Republics)
        {
            var item = box.options[Array.IndexOf(ids, id)];
            if (item.text != (old ? historical : modern) ||
                item.image.name != (old ? SovietCode(code) : code))
                throw new Exception($"Lobby mismatch {code} {item.text} {item.image.name}");
        }
        Check(!ids.Contains(65) && ids.Contains(64), "lobby countries and flags by ID");
    }

    IEnumerator CheckReload(textScript text, GUI_Main gui)
    {

        var save = FindObjectOfType<savegameScript>(true);
        var research = FindObjectOfType<forschungSonstiges>(true);
        research.RES_POINTS ??= new float[100];
        research.RES_POINTS_LEFT ??= new float[100];
        var type = typeof(savegameScript);
        type.GetMethod("FindScripts", Private).Invoke(save, null);
        var path = Path.Combine(Path.GetDirectoryName(Application.dataPath), "eras.sav");
        main.year = 1990;
        using (var writer = ES3Writer.Create(path, new ES3Settings()))
        {
            type.GetMethod("SaveGlobals", Private).Invoke(save, new object[] { writer });
            writer.Save();
        }
        for (int i = 1; i <= 2; i++)
        {
            main.year = 1991;
            yield return null;
            using var reader = ES3Reader.Create(path);
            type.GetMethod("LoadGlobals", Private).Invoke(save, new object[] { reader, path });
            yield return null;
            CheckRepublics(true);
            CheckFederations(1990);
            Check(main.year == 1990 && text.GetCountry(8) == "СССР" &&
                gui.flagSprites[8].name == "su", "reload globals " + i);
        }
        var german = CheckGermanSave(save, path + ".germany");
        while (german.MoveNext()) yield return german.Current;
        main.year = 1995;
        yield return null;
        var flag = gui.flagSprites[8];
        text.country_EN[8] = "Custom";
        main.year = 1985;
        yield return null;
        Check(text.GetCountry(8) == "Custom" && gui.flagSprites[8] == flag,
            "keep custom country and flag");
    }
}
