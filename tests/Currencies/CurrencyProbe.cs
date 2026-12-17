using System;
using System.Collections;
using System.IO;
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
        var main = FindObjectOfType<mainScript>();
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
        if (expected == "RUB") CurrencyPreview.Render(panel, "picker");
        menu.GetComponent<Button>().onClick.Invoke();
        if (menu.gameObject.activeSelf) throw new Exception("Dismiss");
        foreach (Transform item in grid)
        {
            trigger.onClick.Invoke();
            item.GetComponent<Button>().onClick.Invoke();
            string price = main.GetMoney(-123456, true);
            Log(item.name + " " + badge.text + " " + price);
            if (File.ReadAllText(file) != item.name || menu.gameObject.activeSelf ||
                main.money != balance || price != main.tS_.GetText(7) + main.GetMoney(-123456, false)
                || (price.StartsWith("$") != (item.name == "USD")))
                throw new Exception("Currency " + item.name);
            if (item.name == "RUB" || item.name == "CNY")
                CurrencyPreview.Render(panel, item.name.ToLowerInvariant());
        }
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
