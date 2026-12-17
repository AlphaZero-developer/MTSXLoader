using System;
using System.Collections;
using System.Linq;
using Mgs.ModApi;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class SoloProbe : Mod
{
    public override string Id => "eras-probe";

    public override void Load(Context context)
    {
        if (!Application.isBatchMode) throw new InvalidOperationException();
        var go = new GameObject("Solo country test");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<SoloChecks>().Log = context.Log;
    }
}

internal sealed class SoloChecks : MonoBehaviour
{
    internal Action<string> Log;
    void Check(bool success, string label)
    {
        if (!success) throw new Exception(label);
        Log("PASS " + label);
    }

    IEnumerator Start()
    {
        SceneManager.LoadScene(2);
        yield return null;
        yield return null;
        var test = Run();
        try
        {
            while (true)
            {
                try { if (!test.MoveNext()) break; }
                catch (Exception ex) { Log("FAIL " + ex); yield break; }
                yield return test.Current;
            }
            Log("COMPLETE");
        }
        finally { Application.Quit(); }
    }

    IEnumerator Lobby(mainScript main, PointerEventData pointer)
    {
        var holder = new GameObject("Test publisher");
        holder.SetActive(false);
        main.myPubS_ = holder.AddComponent<publisherScript>();
        main.myPubS_.settings_ = main.settings_;
        main.myPubS_.name_EN = "Test";
        main.myPubS_.mS_ = main;
        main.myPubS_.country = 0;
        var lobby = FindObjectOfType<mpMain>(true);
        lobby.gameObject.SetActive(true);
        var box = lobby.uiObjects[28].GetComponent<Dropdown>();
        for (Transform t = box.transform; t && t != lobby.transform; t = t.parent)
            t.gameObject.SetActive(true);
        lobby.uiObjects[32].GetComponent<Dropdown>().SetValueWithoutNotify(0);
        yield return null;
        yield return null;
        Log("Lobby " + box.captionText.text + " " + box.options.Count + " " + box.IsInteractable());
        foreach (var query in new[] { "", "СССР", "CCCP" })
        {
            box.value = box.options.FindIndex(x => x.text == "США");
            if (query.Length > 0)
            {
                var field = box.GetComponentInChildren<InputField>();
                field.Select();
                yield return null;
                field.text = query;
            }
            else box.Show();
            yield return null;
            var toggles = box.GetComponentsInChildren<Toggle>();
            BadgeChecks.Lobby(box, toggles, query);
            var row = toggles.FirstOrDefault(t=>t.GetComponentInChildren<Text>().text == "СССР");
            Check(row, "USSR row is present");
            row.OnPointerDown(pointer);
            yield return null;
            row.OnPointerClick(pointer);
            Log($"after click {box.value} {box.captionText.text} {main.GetCountryID()}");
            yield return new WaitForSecondsRealtime(.3f);
            Check(box.captionText.text == "СССР" && main.GetCountryID() == 8,
                "lobby USSR search=" + query);
        }
        main.myPubS_ = null;
        main.mpLobbyOpen = true;
        main.multiplayer = true;
        var id = main.mpCalls_.AddPlayerNew(0);
        yield return null;
        yield return null;
        Log($"host player={id} country={main.GetCountryID()} card={main.mpCalls_.GetCountry(id)}");
        Check(main.GetCountryID() == 8 && main.mpCalls_.GetCountry(id) == 8 &&
            box.captionText.text == "СССР", "host retains USSR");
        box.value = box.options.FindIndex(x => x.text == "США");
        yield return null;
        Check(main.GetCountryID() == 0 && main.mpCalls_.GetCountry(id) == 0, "intentional USA");
        box.value = box.options.FindIndex(x => x.text == "СССР");
        yield return null;
        Check(main.mpCalls_.GetCountry(id) == 8 && box.captionImage.sprite.name == "su",
            "host can switch back to USSR");
        main.multiplayer = false;
        main.mpLobbyOpen = false;
        lobby.gameObject.SetActive(false);
        yield return null;
    }

    IEnumerator Run()
    {
        var main = FindObjectOfType<mainScript>();
        var normal = FindObjectOfType<Menu_NewGame>(true);
        var sandbox = FindObjectOfType<Menu_NewGame_Sandbox>(true);
        var menu = FindObjectOfType<Menu_Firmenstandort>(true);
        var search = menu.uiObjects[6].GetComponent<InputField>();
        var root = menu.uiObjects[0].transform;
        main.settings_.language = 0;
        var version = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetName())
            .FirstOrDefault(a => a.Name == "CountryEras.mgs")?.Version;
        bool eras = version != null;
        var pointer = new PointerEventData(EventSystem.current);
        main.year = 1995;
        yield return null;
        if (eras)
        {
            var lobbyTest = Lobby(main, pointer);
            while (lobbyTest.MoveNext()) yield return lobbyTest.Current;
        }
        foreach (bool sand in new[] { false, true })
        {
            var game = sand ? sandbox.gameObject : normal.gameObject;
            game.SetActive(true);
            var ui = sand ? sandbox.uiObjects : normal.uiObjects;
            var year = ui[2].GetComponent<Dropdown>();
            year.SetValueWithoutNotify(0);
            yield return null;
            menu.gameObject.SetActive(true);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            var ru = main.tS_.GetCountry(8);
            Log($"Rows={root.childCount} country8={main.tS_.GetCountry(8)} size={((RectTransform)root).rect}");
            int count = version >= new Version(1, 3) ? 251 : 250;
            Check(root.childCount == count &&
                root.Cast<Transform>().Select(t => t.name).Distinct().Count() == count,
                $"{count} unique rows sandbox={sand}");
            for (int id = 0; id <= count; id++)
            {
                if (id == 65) continue;
                var row = root.Find(main.tS_.GetCountry(id));
                if (!row || row.GetChild(2).GetComponent<Image>().sprite != main.guiMain_.flagSprites[id])
                    throw new Exception("Missing name or flag " + id);
            }
            BadgeChecks.Solo(root, !sand);
            Check(true, "all flags match and are round");
            foreach (var query in new[] { "Зимбабве", "Чили", eras ? "CCCP" : ru, ru })
            {
                menu.gameObject.SetActive(true);
                search.text = query;
                yield return null;
                var visible = root.Cast<Transform>().Where(t=>t.gameObject.activeInHierarchy).ToArray();
                Check(visible.Length == 1, "live search " + query + " count=" + visible.Length);
                var b = visible.Single().GetComponent<Button>();
                b.OnPointerClick(pointer);
                int id = query == "Зимбабве" ? 250 : query == "Чили" ? 64 : 8;
                Check(!menu.gameObject.activeSelf && (sand ? sandbox.country : normal.country) == id &&
                    ui[6].GetComponent<Text>().text == main.tS_.GetCountry(id) &&
                    ui[5].GetComponent<Image>().sprite == main.guiMain_.flagSprites[id], "click " + query);
            }
            year.SetValueWithoutNotify(15);
            yield return null;
            menu.gameObject.SetActive(true);
            yield return null;
            yield return null;
            Check(root.childCount == 250 && root.Find(main.tS_.GetCountry(8)) && !root.Find("СССР") &&
                root.Cast<Transform>().All(t => t.gameObject.activeSelf) &&
                ui[6].GetComponent<Text>().text.Trim() == "Россия", "reopen 1991");
            BadgeChecks.Solo(root, false);
            menu.gameObject.SetActive(false);
            game.SetActive(false);
            yield return null;
        }
    }
}
