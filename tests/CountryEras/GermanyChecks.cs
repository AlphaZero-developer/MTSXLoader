using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

internal sealed partial class EraChecks
{
    IEnumerator CheckGermanMenu(Transform list, Menu_Firmenstandort location, Menu_NewGame menu,
        Dropdown year)
    {
        var field = location.uiObjects[6].GetComponent<InputField>();
        var west = main.guiMain_.flagSprites[5];
        foreach (int side in new[] { 5, 251 })
        {
            year.SetValueWithoutNotify(1989 - 1976);
            yield return null;
            yield return null;
            var frg = list.Find("ФРГ");
            var gdr = list.Find("ГДР");
            Check(frg && gdr && list.childCount == 251 && !list.Find("Германия") &&
                frg.GetChild(2).GetComponent<Image>().sprite == west &&
                gdr.GetChild(2).GetComponent<Image>().sprite.name == "de-east" &&
                main.tS_.GetCountry(251) == "ГДР", "both German flags in 1989");
            CountryPreview.Grid(new[] { frg, gdr }, "germany-1989");
            field.text = side == 5 ? "ФРГ" : "ГДР";
            yield return null;
            var selected = list.Cast<Transform>().Single(x => x.gameObject.activeSelf);
            Check(selected.name == field.text, "location filter " + field.text);
            selected.GetComponent<Button>().onClick.Invoke();
            Check(menu.country == side && menu.uiObjects[6].GetComponent<Text>().text ==
                selected.name, $"select Germany {side}");
            year.SetValueWithoutNotify(1990 - 1976);
            yield return null;
            location.gameObject.SetActive(true);
            yield return null;
            var unified = list.Find(main.tS_.GetCountry(5));
            Check(menu.country == 5 && menu.uiObjects[6].GetComponent<Text>().text.Trim() ==
                "Германия" && menu.uiObjects[5].GetComponent<Image>().sprite == west &&
                unified && !list.Find("ФРГ") && !list.Find("ГДР") && list.childCount == 250 &&
                main.tS_.GetCountry(251) == main.tS_.GetCountry(5), "unification 1990");
            CountryPreview.Grid(new[] { unified }, "germany-1990");
        }
        menu.SetCountry(8);
    }

    IEnumerator CheckGermanLobby(Dropdown box, Dropdown start)
    {
        var state = box.GetComponent("CountryRows");
        int[] Ids() => (int[])state.GetType().GetField("Ids", Private).GetValue(state);
        for (int i = 0; i < 2; i++)
        {
            start.SetValueWithoutNotify(1989 - 1976);
            yield return null;
            var ids = Ids();
            Check(ids.Length == 251 && ids.Distinct().Count() == 251 && !ids.Contains(65) &&
                box.options[Array.IndexOf(ids, 5)].text == "ФРГ" &&
                box.options[Array.IndexOf(ids, 5)].image.name == "de", "FRG in lobby");
            box.value = Array.IndexOf(ids, 251);
            Check(main.GetCountryID() == 251 && box.captionText.text == "ГДР" &&
                box.captionImage.sprite.name == "de-east", "GDR in lobby");
            start.SetValueWithoutNotify(1990 - 1976);
            yield return null;
            ids = Ids();
            Check(ids.Length == 250 && !ids.Contains(251) && ids[box.value] == 5 &&
                main.GetCountryID() == 5 && box.captionImage.sprite.name == "de" &&
                box.captionText.text == "Германия", "merged lobby selection");
        }
        box.value = Array.IndexOf(Ids(), 8);
    }

    IEnumerator CheckGermanCompany(GameObject badge)
    {
        main.year = 1989;
        main.SetCountryID(251);
        yield return null;
        Check(badge.GetComponent<tooltip>().c == "ГДР" &&
            badge.GetComponent<Image>().sprite.name == "de-east", "company GDR");
        main.year = 1990;
        yield return null;
        Check(main.GetCountryID() == 5 && badge.GetComponent<tooltip>().c.Trim() == "Германия" &&
            badge.GetComponent<Image>().sprite == main.guiMain_.flagSprites[5] &&
            main.Muttersprache(1), "company reunified with native German language");
    }

    IEnumerator CheckGermanSave(savegameScript save, string path)
    {
        var type = typeof(savegameScript);
        var holder = main.myPubS_;
        var test = FindObjectOfType<publisher>(true).CreatePublisher();
        test.myID = 800001;
        test.isPlayer = true;
        test.name_EN = "Test";
        test.country = 251;
        main.myPubS_ = test;
        main.year = 1989;
        yield return null;
        using (var writer = ES3Writer.Create(path, new ES3Settings()))
        {
            type.GetMethod("SaveGlobals", Private).Invoke(save, new object[] { writer });
            type.GetMethod("SavePublisher", Private).Invoke(save, new object[] { writer });
            writer.Save();
        }
        for (int pass = 1; pass <= 2; pass++)
        {
            main.year = 1990;
            yield return null;
            Check(test.country == 5, "publisher transition " + pass);
            main.myPubS_ = holder;
            test.gameObject.SetActive(false);
            Destroy(test.gameObject);
            type.GetField("es3file", Private).SetValue(save, new ES3File(File.ReadAllBytes(path)));
            using var reader = ES3Reader.Create(path);
            type.GetMethod("LoadGlobals", Private).Invoke(save, new object[] { reader, path });
            type.GetMethod("LoadPublisher", Private).Invoke(save, new object[] { reader, path });
            test = FindObjectsOfType<publisherScript>().Single(p => p.myID == 800001);
            main.myPubS_ = test;
            yield return null;
            Check(main.year == 1989 && main.GetCountryID() == 251 &&
                main.tS_.GetCountry(251) == "ГДР" && main.guiMain_.flagSprites[251].name == "de-east",
                "reloaded GDR publisher " + pass);
        }
        main.myPubS_ = holder;
        Destroy(test.gameObject);
    }
}
