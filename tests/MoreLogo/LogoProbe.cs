using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Mgs.ModApi;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class LogoProbe : Mod
{
    public override string Id => "logo-probe";
    public override void Load(Context context)
    {
        if (!Application.isBatchMode) throw new InvalidOperationException();
        var go = new GameObject("Logo test");
        UnityEngine.Object.DontDestroyOnLoad(go);
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-logoStage");
        var stage = index < 0 ? "picker" : args[index + 1];
        var checks = go.AddComponent<LogoChecks>();
        checks.Log = context.Log;
        if (stage != "picker")
            checks.Campaign = new CampaignChecks(context, stage).Run();
    }
}

internal sealed class LogoChecks : MonoBehaviour
{
    internal Action<string> Log;
    internal IEnumerator Campaign;
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static string Root => Path.GetDirectoryName(Application.dataPath);

    IEnumerator Start()
    {
        var test = Campaign ?? Run();
        while (true)
        {
            try
            {
                if (!test.MoveNext()) { Log("COMPLETE"); break; }
            }
            catch (Exception ex) { Log("FAIL " + ex); break; }
            yield return test.Current;
        }
        Application.Quit();
    }

    void Check(bool success, string stage)
    {
        if (!success) throw new Exception(stage);
        Log("PASS " + stage);
    }

    IEnumerator Run()
    {
        for (int visit = 1; visit <= 2; visit++)
        {
            SceneManager.LoadScene(2);
            for (int i = 0; i < 5; i++) yield return null;
            var gui = FindObjectOfType<GUI_Main>(true);
            var list = gui.logoSprites;
            Log($"Scene {visit} entries={list.Length}");
            Check(list.Length == 373 &&
                list.Take(273).All(s => s && !s.name.StartsWith("MoreLogo/")),
                "original range");
            Check(list.Skip(273).Select((s,i) => s && s.texture.width == 64 &&
                s.texture.height == 64 && s.name == $"MoreLogo/Logos/{i+1:D3}.png" &&
                s.texture.GetPixels32().Any(p => p.a == 255)).All(x => x), "100 textures");
            var form = gui.uiObjects[159].GetComponent<Menu_NewGame>();
            form.gameObject.SetActive(true);
            yield return null;
            foreach (int id in new[] { 273, 372 })
            {
                form.BUTTON_Firmenlogo();
                yield return null;
                yield return null;
                var menu = gui.uiObjects[48].GetComponent<Menu_Firmenlogo>();
                var items = menu.uiObjects[0].GetComponentsInChildren<Item_Firmenlogo>(true);
                Check(items.Length == 373 && items.Select(t => t.myID).Distinct().Count() == 373,
                    "stock picker count");
                Check(items.Where(t => t.myID >= 273).All(t =>
                    t.uiObjects[0].GetComponent<Image>().sprite == list[t.myID]),
                    "all new thumbnails");
                var tile = items.Single(t => t.myID == id);
                Check(tile.uiObjects[0].GetComponent<Image>().sprite == list[id],
                    "thumbnail " + id);
                if (visit == 1)
                {
                    for (int i = 0; i < 15; ++i) yield return null;
                    var target = items.Single(t => t.myID == (id == 273 ? 296 : 352));
                    MenuCapture.Write(target, Path.Combine(Root, $"picker-{id}.png"));
                }
                tile.BUTTON_Click();
                Check(form.uiObjects[4].GetComponent<Image>().sprite == list[id], "chosen " + id);
                yield return null;
            }
            form.gameObject.SetActive(false);
            if (visit == 2) TestPublisher(gui);
        }
    }

    void TestPublisher(GUI_Main gui)
    {
        var main = FindObjectOfType<mainScript>();
        var publisherManager = main.GetComponent<publisher>();
        var company = publisherManager.CreatePublisher();
        company.myID = 800001;
        company.logoID = 372;
        company.Init();
        var save = main.GetComponent<savegameScript>() ??
            main.gameObject.AddComponent<savegameScript>();
        var type = typeof(savegameScript);
        type.GetField("publisher_", Flags).SetValue(save, publisherManager);
        string path = Path.Combine(Root, "logos-test.sav");
        var settings = new ES3Settings(path);
        Check(Path.GetFullPath(settings.FullPath) == path, "isolated publisher file");
        using (var writer = ES3Writer.Create(settings))
        {
            type.GetMethod("SavePublisher", Flags).Invoke(save, new object[] { writer });
            writer.Save();
        }
        for (int pass = 1; pass <= 2; pass++)
        {
            foreach (var old in GameObject.FindGameObjectsWithTag("Publisher"))
                old.SetActive(false);
            type.GetField("es3file", Flags).SetValue(save, new ES3File(path));
            using (var reader = ES3Reader.Create(settings))
                type.GetMethod("LoadPublisher", Flags).Invoke(save, new object[] { reader, path });
            var loaded = FindObjectsOfType<publisherScript>().Single(x => x.myID == 800001);
            Check(loaded.logoID == 372 && loaded.GetLogo() == gui.logoSprites[372] &&
                gui.logoSprites.Length == 373, "publisher restore " + pass);
        }
    }
}
