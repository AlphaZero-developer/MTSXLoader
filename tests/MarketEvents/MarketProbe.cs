using System;
using System.Collections;
using System.Reflection;
using System.IO;
using System.Linq;
using Mgs.ModApi;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class MarketProbe : Mod
{
    public override string Id => "market-probe";
    public override void Load(Context context)
    {
        if (!Application.isBatchMode) throw new InvalidOperationException();
        var go = new GameObject("Market test");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<MarketChecks>().Log = context.Log;
    }
}

internal sealed class MarketChecks : MonoBehaviour
{
    internal Action<string> Log;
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

    IEnumerator Run()
    {
        string dir = Path.GetDirectoryName(Application.dataPath);
        bool baseline = File.Exists(Path.Combine(dir, "baseline.flag"));
        var menu = Resources.FindObjectsOfTypeAll<Menu_Start>().First();
        var plugin = AppDomain.CurrentDomain.GetAssemblies()
            .Single(a => a.GetName().Name == "Mgs.Player").GetType("Mgs.Host.Plugin");
        if (Directory.Exists(Path.Combine(dir, "updater-test")))
            UpdaterProbe.Run(dir, plugin.Assembly, Log);
        var label = (UnityEngine.UI.Text)plugin.GetMethod("AttachVersion",
            BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { menu });
        Log("MENU " + label.text.Replace("\n", " "));
        if (label.text.Contains("MarketEvents 1.1.0") == baseline ||
            !label.text.Contains("MTSXLoader 0.27.0")) throw new Exception("Menu versions");
        if (!File.Exists(Path.Combine(dir, "network.txt")))
        {
            var probe = (MonoBehaviour)gameObject.AddComponent(
                plugin.Assembly.GetType("Mgs.Host.PlayerProbe"));
            probe.enabled = false;
            probe.GetType().GetMethod("PreviewMenu", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(probe, new object[] { menu });
        }
        var main = FindObjectOfType<mainScript>();
        var db = FindObjectOfType<games>();
        var root = new GameObject("Fixture");
        root.SetActive(false);
        var dev = root.AddComponent<publisherScript>();
        dev.myID = 30;
        dev.mS_ = main;
        var pub = root.AddComponent<publisherScript>();
        pub.myID = 31;
        dev.ownerID = pub.ownerID = -1;
        dev.tf_umsatz = new long[12];
        pub.tf_umsatz = new long[12];
        pub.country = 8;
        pub.mS_ = main;
        main.myID = 100000;
        main.myPubS_ = root.AddComponent<publisherScript>();
        main.myPubS_.myID = main.myID;
        main.myPubS_.mS_ = main;
        main.officeLoaded = true;
        main.settings_.language = 9;
        main.month = main.week = 1;
        main.history.Clear();
        gameScript Create(int year, int country)
        {
            main.year = year;
            dev.country = country;
            var g = Instantiate(db.prefabGame, root.transform).GetComponent<gameScript>();
            typeof(gameScript).GetMethod("FindScripts",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(g, null);
            g.devS_ = dev;
            g.developerID = dev.myID;
            g.pS_ = pub;
            g.publisherID = pub.myID;
            g.ownerID = dev.myID;
            g.ownerS_ = dev;
            g.isOnMarket = true;
            g.maingenre = 0;
            g.gameMainTheme = 0;
            g.gameSubTheme = g.subgenre = g.gameLicence = -1;
            g.gameplayFeatures_DevDone = new bool[256];
            g.gameLanguage = new bool[24];
            for (int i = 0; i < 24; i++) g.gameLanguage[i] = true;
            var platform = root.AddComponent<platformScript>();
            platform.units = platform.units_max = 10000000;
            g.gamePlatform = new[] { 0, -1, -1, -1 };
            g.gamePlatformScript = new platformScript[] { platform, null, null, null };
            g.genres_.genres_FANS = new int[128];
            g.genres_.genres_BELIEBTHEIT = new float[128];
            g.genres_.genres_BELIEBTHEIT[0] = 90;
            g.genres_.genres_LEVEL = new int[128];
            g.genres_.genres_PLATFORM_SELLS = new int[128, 12];
            platform.typ = 0;
            g.genres_.genres_PLATFORM_SELLS[0, 0] = 100;
            g.gameCopyProtect = g.gameAntiCheat = -1;
            g.digitalVersion = true;
            g.themes_.themes_LEVEL = new int[256];
            g.reviewTotal = 90;
            g.hype = 80;
            g.verkaufspreis[0] = 10;
            return g;
        }
        int Sell(int year, int country)
        {
            var g = Create(year, country);
            UnityEngine.Random.InitState(1342330);
            g.SellGame();
            Log($"Sales {year} {country}: {g.sellsTotal} / {g.sellsPerWeek[0]}");
            return (int)g.sellsTotal;
        }
        var network = Path.Combine(dir, "network.txt");
        if (File.Exists(network))
        {
            var test = MarketNetwork.Run(main, db, Create, File.ReadAllLines(network), Log);
            while (test.MoveNext()) yield return test.Current;
            yield break;
        }
        foreach (int year in new[] { 1990, 1991, 1992, 1991 })
        {
            int normal = Sell(year, 0), local = Sell(year, 8);
            if (normal < 10 || Math.Abs(local - normal * (!baseline && year == 1991 ? .3 : 1)) > 2)
                throw new Exception("Unexpected sales " + year);
        }
        if (!baseline)
        {
            if (main.history.FindAll(s => s.Contains("Кризис в России")).Count != 1 ||
                main.history.FindAll(s => s.Contains("восстановился")).Count != 1)
                throw new Exception("Market news " + string.Join(" / ", main.history));
            Log("PASS market news");
            var hook = (Func<gameScript, float, float>)typeof(gameScript)
                .GetField("MgsWeeklyDemand").GetValue(null);
            var title = root.AddComponent<gameScript>();
            title.mS_ = main;
            title.developerID = main.myID;
            main.myPubS_.country = 8;
            if (Math.Abs(hook(title, 1000) - 300) > .01f) throw new Exception("Player");
            title.releaseDate = 2;
            if (hook(title, 1000) != 1000) throw new Exception("Preorders");
            title.releaseDate = 0;
            main.myPubS_.country = 0;
            if (hook(title, 1000) != 1000) throw new Exception("Foreign player");
            Log("PASS player demand and preorders");
        }
    }
}
