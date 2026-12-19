using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Mgs.ModApi;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

internal sealed partial class CampaignChecks
{
    partial void Inspect(mainScript main, GUI_Main gui, bool create);
    partial void InspectFrames(GUI_Main gui, ref IEnumerator frames);
    const string Studio = "Ember Drake";
    const int Logo = 273;
    const int Slot = 1;
    readonly string stage;
    readonly string root = Path.GetDirectoryName(Application.dataPath);
    readonly Action<string> log;
    readonly Context api;
    bool started, saved, loaded;

    internal CampaignChecks(Context context, string stage)
    {
        this.stage = stage;
        api = context;
        log = context.Log;
        context.OnEvent = notice =>
        {
            if (notice.Signal == Signal.NewGame) started = true;
            if (notice.Signal == Signal.Saving && notice.Id == Slot) saved = true;
            if (notice.Signal == Signal.Loaded && notice.Id == Slot) loaded = true;
        };
    }

    void Check(bool success, string message)
    {
        if (!success) throw new InvalidOperationException(stage + " " + message);
        log("PASS " + stage + " " + message);
    }

    string PathFor(string name) => Path.Combine(root, name);

    public IEnumerator Run()
    {
        var file = $"savegame{Slot}.sav";
        var path = PathFor(Path.Combine("profile", file));
        Check(Path.GetFullPath(new ES3Settings(file).FullPath) == path, "isolated ES3 profile");
        Check(!SessionPrefs.HasKey("optLogo") && !SessionPrefs.HasKey("CompanyName"),
            "no cached logo or company");
        bool create = stage == "create";
        Check(File.Exists(path) != create, "initial slot state");
        SceneManager.LoadScene(2);
        for (int i = 0; i < 8; i++) yield return null;
        var gui = Object.FindObjectOfType<GUI_Main>(true);
        var menu = gui.uiObjects[151].GetComponent<Menu_Start>();
        Check(gui.logoSprites.Length == 373 && menu.isActiveAndEnabled, "main menu");
        if (create)
        {
            menu.BUTTON_NewGame();
            yield return null;
            var form = gui.uiObjects[159].GetComponent<Menu_NewGame>();
            form.uiObjects[0].GetComponent<InputField>().text = Studio;
            form.BUTTON_Firmenlogo();
            yield return null;
            yield return null;
            var picker = gui.uiObjects[48].GetComponent<Menu_Firmenlogo>();
            var tile = picker.uiObjects[0].GetComponentsInChildren<Item_Firmenlogo>(true)
                .Single(x => x.myID == Logo);
            tile.BUTTON_Click();
            yield return null;
            Check(form.uiObjects[4].GetComponent<Image>().sprite == gui.logoSprites[Logo],
                "selected dragon in company form");
            form.BUTTON_OK();
            yield return null;
            var ceo = gui.uiObjects[162].GetComponent<Menu_NewGameCEO>();
            Check(ceo.isActiveAndEnabled, "CEO editor");
            ceo.uiObjects[12].GetComponent<InputField>().text = "Alex";
            for (int i = 0; i < 10; i++) ceo.BUTTON_AddStats(ceo.beruf);
            for (int i = 1; i < 5; i++) if (!ceo.perks[i]) ceo.BUTTON_Perk(i);
            ceo.BUTTON_OK();
            yield return null;
            yield return null;
            var settings = gui.uiObjects[163].GetComponent<Menu_NewGameSettings>();
            Check(settings.isActiveAndEnabled, "standard game settings");
            settings.BUTTON_OK();
            Check(started, "NewGame");
        }
        else
        {
            menu.BUTTON_LoadGame();
            yield return null;
            var form = gui.uiObjects[150].GetComponent<Menu_LoadGame>();
            var button = form.uiObjects[0].transform.GetChild(Slot).GetChild(0);
            Check(button.GetComponent<Button>().interactable, "slot available in load menu");
            form.BUTTON_LoadGame(Slot);
        }
        var deadline = Time.realtimeSinceStartup + 45;
        mainScript main;
        do
        {
            yield return null;
            main = Object.FindObjectOfType<mainScript>();
            if (Time.realtimeSinceStartup > deadline)
                throw new TimeoutException($"office={main?.officeLoaded} loaded={loaded}");
        } while (!main || !main.officeLoaded || (!create && !loaded));
        for (int i = 0; i < 10; i++) yield return null;
        gui = Object.FindObjectOfType<GUI_Main>(true);
        if (gui.uiObjects[40].activeSelf)
            gui.uiObjects[40].GetComponent<Menu_Messagebox>().BUTTON_Yes();
        gui.BUTTON_GameSpeed(0);
        for (int i = 0; i < 12; i++) yield return null;
        Check(create ? started && !loaded : loaded && !started, "expected game event");
        Inspect(main, gui, create);
        IEnumerator frames = null;
        InspectFrames(gui, ref frames);
        while (frames != null && frames.MoveNext()) yield return frames.Current;
        Check(!main.multiplayer && !main.settings_sandbox && main.myPubS_ &&
            main.myPubS_.myID == main.myID && main.GetCompanyName() == Studio, Studio);
        var hud = gui.uiObjects[11].GetComponent<Image>();
        Check(main.GetCompanyLogoID() == Logo && main.myPubS_.logoID == Logo &&
            gui.logoSprites.Length == 373 && main.myPubS_.GetLogo() == gui.logoSprites[Logo],
            "player company logo ID 273");
        Check(hud.isActiveAndEnabled && hud.sprite == gui.logoSprites[Logo] &&
            hud.sprite.name == "MoreLogo/Logos/001.png" &&
            gui.uiObjects[6].GetComponent<Text>().text == Studio, "HUD name and dragon");
        var snapshot = $"{main.office} {main.year} {main.month} {main.week} {main.money} ";
        using (var sha = SHA256.Create())
            snapshot += Convert.ToBase64String(sha.ComputeHash(hud.sprite.texture.EncodeToPNG()));
        var reference = PathFor("campaign.txt");
        if (create) File.WriteAllText(reference, snapshot);
        else Check(File.ReadAllText(reference) == snapshot, "office, date, balance and HUD pixels");
        MenuCapture.Hud(hud, PathFor(stage + ".png"));
        if (!create) yield break;
        gui.BUTTON_Options();
        yield return null;
        gui.uiObjects[155].GetComponent<Menu_InGameOptions>().BUTTON_SaveGame();
        yield return null;
        var save = gui.uiObjects[156].GetComponent<Menu_SaveGame>();
        Check(save.isActiveAndEnabled && !File.Exists(path), "empty slot in save menu");
        save.BUTTON_SaveGame(Slot);
        yield return null;
        Check(saved && File.Exists(path) && new FileInfo(path).Length > 0, "full save written");
    }
}
