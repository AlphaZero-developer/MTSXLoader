using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

internal sealed partial class EraChecks
{
    static readonly int[] FederationIds = { 20, 21, 62, 63, 77, 167, 201, 163 };
    static readonly string[] ModernFlags = { "cz", "sk", "si", "hr", "ba", "mk", "rs", "me" };
    static readonly int[] Years = { 1985, 1990, 1991, 1992, 1993, 2003, 2004, 2005, 2006, 1985 };
    Sprite[] nativeIcons;

    static (string Name, string Flag)[] Expected(int y) => new (string, string)[]
    {
        (y < 1990 ? "Чешская СР" : y < 1993 ? "Чешская Республика" : "Чехия",
            y < 1990 ? "cs-flag" : y < 1993 ? "cs-cz" : null),
        (y < 1990 ? "Словацкая СР" : y < 1993 ? "Словацкая Республика" : "Словакия",
            y < 1993 ? "cs-sk" : null),
        (y < 1990 ? "СР Словения" : y < 1991 ? "Республика Словения" : "Словения",
            y < 1991 ? "yu-si" : null),
        (y < 1990 ? "СР Хорватия" : y < 1991 ? "Республика Хорватия" : "Хорватия",
            y < 1990 ? "yu-hr" : y < 1991 ? "hr-1990" : null),
        (y < 1992 ? "СР Босния и Герцеговина" : "Босния и Герцеговина", y < 1992 ? "yu-ba" : null),
        (y < 1991 ? "СР Македония" : "Северная Македония", y < 1991 ? "yu-mk" : null),
        (y < 1990 ? "СР Сербия" : y < 2006 ? "Республика Сербия" : "Сербия",
            y < 1992 ? "yu-rs-me" : y < 2004 ? "rs-1992" : y < 2006 ? "rs-2004" : null),
        (y < 1991 ? "СР Черногория" : y < 2006 ? "Республика Черногория" : "Черногория",
            y < 1993 ? "yu-rs-me" : y < 2004 ? "me-1993" : null)
    };

    void CheckFederations(int year, Dropdown box = null)
    {
        var state = box ? box.GetComponent("CountryRows") : null;
        var ids = (int[])state?.GetType().GetField("Ids", Private).GetValue(state);
        var expected = Expected(year);
        for (int i = 0; i < FederationIds.Length; i++)
        {
            int id = FederationIds[i];
            var (name, flag) = expected[i];
            string current = main.tS_.GetCountry(id).Trim();
            var icon = main.guiMain_.flagSprites[id];
            if (current != name || !icon || (flag != null ? icon.name != flag :
                id >= 64 ? icon.name != ModernFlags[i] : icon != nativeIcons[i]))
                throw new Exception($"Country {year} {id} {current} {icon?.name}");
            if (!box) continue;
            var entry = box.options[Array.IndexOf(ids, id)];
            if (entry.text != name || entry.image.name != (flag ?? ModernFlags[i]))
                throw new Exception($"Lobby {year} {id} {entry.text} {entry.image.name}");
        }
        Check(!box || (ids.Distinct().Count() == (year < 1990 ? 251 : 250) &&
            ids[box.value] == 201 &&
            main.myPubS_.country == 201 && box.captionText.text == expected[6].Name &&
            box.captionImage.sprite.name == (expected[6].Flag ?? "rs")),
            $"8 republics {year}, lobby={box != null}");
    }

    IEnumerator CheckFederationMenus(Transform list, Menu_Firmenstandort location,
        Menu_NewGame menu, Dropdown year)
    {
        foreach (int y in Years)
        {
            year.SetValueWithoutNotify(y - 1976);
            yield return null;
            CheckFederations(y);
            var rows = FederationIds.Select(id => list.Find(main.tS_.GetCountry(id))).ToArray();
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                var flag = main.guiMain_.flagSprites[FederationIds[i]];
                if (!row || row.GetChild(3).GetComponent<Text>().text != row.name ||
                    row.GetChild(2).GetComponent<Image>().sprite != flag)
                    throw new Exception($"Location {y} {FederationIds[i]}");
            }
            CountryPreview.Grid(rows, "federations-" + y);
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].GetComponent<Button>().onClick.Invoke();
                if (menu.country != FederationIds[i] || location.gameObject.activeSelf ||
                    menu.uiObjects[6].GetComponent<Text>().text != rows[i].name ||
                    menu.uiObjects[5].GetComponent<Image>().sprite !=
                        main.guiMain_.flagSprites[menu.country])
                    throw new Exception($"Selection {y} {FederationIds[i]}");
                location.gameObject.SetActive(true);
            }
            menu.SetCountry(8);
        }
        Check(list.childCount == 251 &&
            list.Cast<Transform>().Select(t => t.name).Distinct().Count() == 251,
            "251 distinct locations in 1985 after year changes");
        var germany = CheckGermanMenu(list, location, menu, year);
        while (germany.MoveNext()) yield return germany.Current;
    }

    IEnumerator CheckFederationLobby(Dropdown box, Dropdown start)
    {
        var state = box.GetComponent("CountryRows");
        var ids = (int[])state.GetType().GetField("Ids", Private).GetValue(state);
        box.value = Array.IndexOf(ids, 201);
        foreach (int y in Years)
        {
            start.SetValueWithoutNotify(y - 1976);
            yield return null;
            CheckFederations(y, box);
        }
        var germany = CheckGermanLobby(box, start);
        while (germany.MoveNext()) yield return germany.Current;
    }

    IEnumerator CheckFederationCompany(GameObject badge)
    {
        foreach (int i in new[] { 0, 6, 7 })
        {
            int id = FederationIds[i];
            main.myPubS_.country = id;
            main.year = 1976;
            yield return null;
            foreach (int year in Years)
            {
                main.year = year;
                yield return null;
                var (name, flag) = Expected(year)[i];
                var sprite = badge.GetComponent<Image>().sprite;
                if (badge.GetComponent<tooltip>().c.Trim() != name ||
                    sprite != main.guiMain_.flagSprites[id] || flag != null && sprite.name != flag)
                    throw new Exception($"Company {id} {year}");
            }
            Check(main.myPubS_.country == id, $"company flag and tooltip {id}");
        }
        var germany = CheckGermanCompany(badge);
        while (germany.MoveNext()) yield return germany.Current;
    }
}
