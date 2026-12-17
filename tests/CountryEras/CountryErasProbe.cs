using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Mgs.ModApi;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class CountryErasProbe : Mod
{
    public override string Id => "eras-probe";
    public override System.Collections.Generic.IEnumerable<string> Requires =>
        new[] { "mgs.country-eras" };

    public override void Load(Context context)
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Test session only");
        var host = new GameObject("Country integration test");
        Object.DontDestroyOnLoad(host);
        host.AddComponent<EraChecks>().Log = context.Log;
    }
}

internal sealed partial class EraChecks : MonoBehaviour
{
    internal Action<string> Log;
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    mainScript main;
    int step;

    void Check(bool success, string label)
    {
        if (!success) throw new Exception(label);
        Log("PASS " + label);
    }

    IEnumerator Start()
    {
        SceneManager.LoadScene(2);
        for (int i = 0; i < 180 && !main; i++)
        {
            yield return null;
            main = FindObjectOfType<mainScript>();
        }
        var test = Run();
        while (true)
        {
            try
            {
                if (!test.MoveNext()) break;
                step++;
            }
            catch (Exception ex)
            {
                Log("FAIL step=" + step + " " + ex);
                Application.Quit(1);
                yield break;
            }
            yield return test.Current;
        }
        Log("COMPLETE");
        Application.Quit();
    }

    IEnumerator Run()
    {
        Check(main && main.tS_ && main.guiMain_ && !main.multiplayer, "offline scene");
        main.settings_.language = 0;
        main.year = 1995;
        var text = main.tS_;
        var gui = main.guiMain_;
        var holder = new GameObject("Test publisher");
        holder.SetActive(false);
        main.myPubS_ = holder.AddComponent<publisherScript>();
        main.myPubS_.settings_ = main.settings_;
        main.myPubS_.name_EN = "Test";
        main.myPubS_.mS_ = main;
        main.myPubS_.country = 8;
        yield return null;
        var original = text.country_EN.ToArray();
        var flag = gui.flagSprites[8];
        nativeIcons = FederationIds.Take(4).Select(id => gui.flagSprites[id]).ToArray();
        Check(original[8].Trim() == "Россия" && flag, "RealismMod EN 1995");
        main.year = 1989;
        yield return null;
        Check(text.GetCountry(8) == "СССР" && gui.flagSprites[8].name == "su", "USSR 1989");
        Check(text.GetCountry(5) == "ФРГ" && text.GetCountry(11) == "ПНР" &&
            text.GetCountry(23) == "ВНР", "other countries 1989");
        main.year = 1990;
        yield return null;
        Check(text.GetCountry(8) == "СССР" && text.GetCountry(5) == original[5] &&
            text.GetCountry(11) == original[11] && text.GetCountry(23) == original[23],
            "1990 transition");
        var badge = gui.uiObjects[5];
        Check(badge.GetComponent<tooltip>().c == "СССР" &&
            badge.GetComponent<Image>().sprite == gui.flagSprites[8], "company flag and tooltip");
        main.year = 1991;
        yield return null;
        Check(text.country_EN[8] == original[8] && gui.flagSprites[8] == flag &&
            badge.GetComponent<tooltip>().c == original[8], "1991 exact restoration");
        main.year = 1993;
        yield return null;
        Check(text.country_EN.SequenceEqual(original), "1993 native country table restored");
        main.settings_.language = 9;
        main.year = 1976;
        yield return null;
        Check(text.GetCountry(8) == "СССР", "RU slot");
        CheckRepublics(true);
        CheckFederations(1976);
        main.settings_.language = 0;
        var menu = FindObjectOfType<Menu_NewGame>(true);
        menu.gameObject.SetActive(true);
        menu.SetCountry(8);
        var year = menu.uiObjects[2].GetComponent<Dropdown>();
        year.SetValueWithoutNotify(14);
        yield return null;
        var location = FindObjectOfType<Menu_Firmenstandort>(true);
        location.gameObject.SetActive(true);
        yield return null;
        var list = location.uiObjects[0].transform;
        yield return null;
        CheckRows(list, true);
        Check(list.Find("СССР") && menu.uiObjects[6].GetComponent<Text>().text == "СССР",
            "new game list 1990");
        CountryPreview.Capture(list.Find("СССР"), 1990);
        CheckSelections(list, location, menu);
        year.SetValueWithoutNotify(15);
        yield return null;
        location.gameObject.SetActive(true);
        yield return null;
        CheckRows(list, false);
        Check(list.Find(original[8]) && !list.Find("СССР") && menu.country == 8 &&
            menu.uiObjects[5].GetComponent<Image>().sprite == flag, "reopen list 1991");
        CountryPreview.Capture(list.Find(original[8]), 1991);
        Check(list.Cast<Transform>().Select(t => t.name).Distinct().Count() == list.childCount,
            "unique locations");
        var federations = CheckFederationMenus(list, location, menu, year);
        while (federations.MoveNext()) yield return federations.Current;
        location.gameObject.SetActive(false);
        menu.gameObject.SetActive(false);
        var sandbox = FindObjectOfType<Menu_NewGame_Sandbox>(true);
        sandbox.gameObject.SetActive(true);
        sandbox.SetCountry(8);
        var sandboxYear = sandbox.uiObjects[2].GetComponent<Dropdown>();
        sandboxYear.SetValueWithoutNotify(19);
        yield return null;
        Check(sandbox.uiObjects[6].GetComponent<Text>().text == original[8], "sandbox 1995");
        sandboxYear.SetValueWithoutNotify(0);
        yield return null;
        location.gameObject.SetActive(true);
        yield return null;
        Check(list.Find("СССР") && !list.Find(original[8]) &&
            sandbox.uiObjects[5].GetComponent<Image>().sprite.name == "su", "sandbox 1976");
        location.gameObject.SetActive(false);
        sandbox.gameObject.SetActive(false);
        var lobby = FindObjectOfType<mpMain>(true);
        lobby.gameObject.SetActive(true);
        var start = lobby.uiObjects[32].GetComponent<Dropdown>();
        var box = lobby.uiObjects[28].GetComponent<Dropdown>();
        start.SetValueWithoutNotify(14);
        yield return null;
        Check(box.options.Count == 250 && box.captionText.text == "СССР" &&
            box.captionImage.sprite.name == "su", "SDK lobby 1990");
        var rows = box.GetComponent("CountryRows");
        var ids = (int[])rows.GetType().GetField("Ids", Private).GetValue(rows);
        CheckLobby(box, ids, true);
        Check(ids[box.value] == 8 && ids.Distinct().Count() == 250, "sorted lobby IDs");
        box.value = Array.IndexOf(ids, 53);
        Check(main.myPubS_.country == 53 && box.captionText.text == "Казахская ССР" &&
            box.captionImage.sprite.name == "kz-ssr", "select Kazakh SSR in SDK lobby");
        box.value = Array.IndexOf(ids, 8);
        start.SetValueWithoutNotify(15);
        yield return null;
        CheckLobby(box, ids, false);
        Check(box.captionText.text == "Россия" && box.captionImage.sprite.name == "ru" &&
            ids[box.value] == 8 && main.myPubS_.country == 8, "SDK lobby 1991");
        var transitions = CheckFederationLobby(box, start);
        while (transitions.MoveNext()) yield return transitions.Current;
        lobby.gameObject.SetActive(false);
        yield return null;
        main.myPubS_.country = 92;
        main.year = 1990;
        yield return null;
        Check(badge.GetComponent<tooltip>().c == "Белорусская ССР" &&
            badge.GetComponent<Image>().sprite.name == "by-ssr", "company Belarus 1990");
        main.year = 1991;
        yield return null;
        Check(badge.GetComponent<tooltip>().c == "Беларусь" &&
            badge.GetComponent<Image>().sprite.name == "by", "company Belarus 1991");
        var company = CheckFederationCompany(badge);
        while (company.MoveNext()) yield return company.Current;
        main.myPubS_.country = 8;
        var reload = CheckReload(text, gui);
        while (reload.MoveNext()) yield return reload.Current;
    }
}
