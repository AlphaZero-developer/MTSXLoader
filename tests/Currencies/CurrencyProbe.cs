using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using UnityEngine.UI;
using System.Linq;
using Mgs.ModApi;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class CurrencyProbe : Mod
{
    public override string Id => "currency-probe";
    public override void Load(Context context)
    {
        if (!Application.isBatchMode) throw new InvalidOperationException();
        var go = new GameObject("Currency test");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<CurrencyChecks>().Log = context.Log;
    }
}

internal sealed class CurrencyChecks : MonoBehaviour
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
        var startMenu = Resources.FindObjectsOfTypeAll<Menu_Start>().First();
        var plugin = AppDomain.CurrentDomain.GetAssemblies()
            .Single(a => a.GetName().Name == "Mgs.Player").GetType("Mgs.Host.Plugin");
        var label = (Text)plugin.GetMethod("AttachVersion",
            BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { startMenu });
        Log("MENU " + label.text.Replace("\n", " "));
        if (!label.text.Contains("Currencies 1.2.0") || !label.text.Contains("MTSXLoader 0.27.0")
            || label.preferredHeight > label.rectTransform.rect.height) throw new Exception("Menu");
        SpeedPreview.Render(startMenu.transform, true);
        var main = FindObjectOfType<mainScript>();
        AutoChecks.Studio(main);
        main.year = 2025;
        main.month = 12;
        var gui = FindObjectOfType<GUI_Main>(true);
        var amount = gui.uiObjects[7].GetComponent<Text>();
        var panel = amount.transform.parent;
        for (var p = panel; p; p = p.parent) p.gameObject.SetActive(true);
        gui.menuOpen = false;
        yield return null;
        yield return null;
        var file = Path.Combine(Path.GetDirectoryName(Application.dataPath),
            "mods", "Currencies", "currency.txt");
        var expected = File.Exists(file) ? File.ReadAllText(file) : "RUB";
        var trigger = panel.Find("CurrencyButton").GetComponent<Button>();
        Canvas.ForceUpdateCanvases();
        void Hit(Transform point, string name)
        {
            var canvas = point.GetComponentInParent<Canvas>();
            var ray = canvas.GetComponent<GraphicRaycaster>();
            var data = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(ray.eventCamera, point.position)
            };
            var hits = new List<RaycastResult>();
            ray.Raycast(data, hits);
            var button = hits.Select(h => h.gameObject.GetComponentInParent<Button>())
                .FirstOrDefault(b => b);
            Log($"ray {point.name} {data.position} active={point.gameObject.activeInHierarchy} " +
                string.Join(",", hits.Take(3).Select(h => h.gameObject.name)));
            Log("hit " + point.name + " " + (button ? button.name : "none"));
            if (!button || button.name != name) throw new Exception("Hit " + name);
        }
        Hit(panel.Find("IconMoney"), "CurrencyButton");
        Hit(amount.transform, "ButtonMoney");
        var badge = trigger.GetComponentInChildren<Text>(true);
        Log("startup " + expected + " " + badge.text + " " + main.GetMoney(-2182084, true));
        if (badge.text != (expected == "EUR" ? "€" : "₽")) throw new Exception("Startup");
        long balance = main.money;
        amount.text = main.GetMoney(2182084, false) + "<color=green>▲</color>";
        trigger.onClick.Invoke();
        var menu = panel.Find("CurrencyMenu");
        var grid = menu.Find("Options");
        if (grid.childCount != 18) throw new Exception("Choices");
        Canvas.ForceUpdateCanvases();
        yield return null;
        Canvas.ForceUpdateCanvases();
        Hit(grid.Find("RUB"), "RUB");
        Hit(menu.Find("Auto"), "Auto");
        if (expected == "RUB") CurrencyPreview.Render(panel, "picker");
        menu.GetComponent<Button>().onClick.Invoke();
        if (menu.gameObject.activeSelf) throw new Exception("Dismiss");
        var path = Path.Combine(Path.GetDirectoryName(Application.dataPath), "network.txt");
        if (File.Exists(path))
        {
            var test = CurrencyNetwork.Run(main, trigger, grid, amount, File.ReadAllLines(path), Log);
            while (test.MoveNext()) yield return test.Current;
            yield break;
        }
        if (expected == "RUB")
        {
            var auto = AutoChecks.Run(main, trigger, grid, badge, file, Log);
            while (auto.MoveNext()) yield return auto.Current;
        }
        var price = Instantiate(amount, panel);
        price.name = "PriceCheck";
        string rawPrice = main.GetMoney(-100, true);
        string rawBalance = main.GetMoney(2182084, false) + "<color=green>▲</color>";
        var totals = new[] { "7,770.27", "100", "88.5", "75.95", "14,965.79", "718.98",
            "4,168.91", "52,103.5", "306.92", "376.05", "3,945.48", "8,715.84",
            "142,244.08", "558.73", "83.14", "139.81", "155.2", "982.07" };
        string Local(string number) => main.GetMoney(1000, false).Contains(",") ? number :
            number.Replace(",", "_").Replace(".", ",").Replace("_", ".");
        int i = 0;
        foreach (Transform item in grid)
        {
            trigger.onClick.Invoke();
            item.GetComponent<Button>().onClick.Invoke();
            amount.SetVerticesDirty();
            price.text = "<b>" + rawPrice + "</b> / 100$";
            amount.text = rawBalance;
            string visible = null, hud = null;
            void Observe() { visible = price.text; hud = amount.text; }
            Canvas.preWillRenderCanvases += Observe;
            Canvas.ForceUpdateCanvases();
            Canvas.preWillRenderCanvases -= Observe;
            Log(item.name + " " + visible + " HUD " + hud);
            string value = Local(totals[i++]);
            if (File.ReadAllText(file) != item.name || menu.gameObject.activeSelf ||
                main.money != balance || price.text != "<b>" + rawPrice + "</b> / 100$" ||
                amount.text != rawBalance || !visible.Contains("-" + value + "</b> / " + value)
                || (item.name == "USD" && hud != rawBalance))
                throw new Exception("Currency " + item.name);
            if (item.name == "RUB" || item.name == "KRW" || item.name == "USD")
                CurrencyPreview.Render(panel, item.name.ToLowerInvariant());
        }
        trigger.onClick.Invoke();
        grid.Find("RUB").GetComponent<Button>().onClick.Invoke();
        foreach (var sample in new[] {
            (1976, 1, "75.8"), (1991, 1, "56.05"), (1992, 7, "12,526"),
            (1997, 12, "592,100"), (1998, 1, "596"), (2025, 12, "7,770.27"),
            (2050, 1, "7,770.27") })
        {
            main.year = sample.Item1;
            main.month = sample.Item2;
            yield return null;
            price.SetVerticesDirty();
            amount.SetVerticesDirty();
            string value = null, hud = null;
            void Observe() { value = price.text; hud = amount.text; }
            Canvas.preWillRenderCanvases += Observe;
            Canvas.ForceUpdateCanvases();
            Canvas.preWillRenderCanvases -= Observe;
            Log($"{main.year}/{main.month} {value} HUD {hud}");
            if (!value.Contains("₽-" + Local(sample.Item3) + "</b>") || main.money != balance)
                throw new Exception("Rate " + main.year);
            if (main.year == 1976)
            {
                trigger.onClick.Invoke();
                if (grid.Find("EUR").GetComponent<Button>().interactable) throw new Exception("Euro");
                if (!hud.StartsWith(Local("1,654,019.67"))) throw new Exception("1976 HUD");
                if (!menu.Find("Rate/Value").GetComponent<Text>().text.Contains("SUR"))
                    throw new Exception("Soviet unit");
                CurrencyPreview.Render(panel, "1976");
                grid.Find("RUB").GetComponent<Button>().onClick.Invoke();
            }
        }
        Destroy(price.gameObject);
        trigger.onClick.Invoke();
        grid.Find("EUR").GetComponent<Button>().onClick.Invoke();
        if (expected == "RUB")
        {
            SceneManager.LoadScene(2);
            yield return null;
            yield return null;
            var reload = Run();
            while (reload.MoveNext()) yield return reload.Current;
        }
    }
}
