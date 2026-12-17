using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Currencies;

internal sealed class CurrencyBar : MonoBehaviour
{
    internal Action<string> Log;
    static readonly string[] Codes = { "RUB", "USD", "EUR", "GBP", "JPY", "CNY",
        "UAH", "KZT", "BYN", "PLN", "TRY", "INR", "KRW", "BRL", "CHF", "CAD", "AUD", "SEK" };
    static readonly string[] Signs = { "₽", "$", "€", "£", "¥", "CN¥",
        "₴", "₸", "Br", "zł", "₺", "₹", "₩", "R$", "Fr", "C$", "A$", "kr" };

    readonly MoneyLabels labels = new();
    GUI_Main gui;
    textScript words;
    Image original;
    Font native, symbols;
    Button trigger, blocker;
    Text badge;
    readonly Button[] choices = new Button[Codes.Length];
    int current;
    string unit, file;
    float nextCheck;
    bool wasEnabled;

    void Start()
    {
        try
        {
            gui = GetComponent<mainScript>().guiMain_ ?? FindObjectOfType<GUI_Main>(true);
            words = GetComponent<mainScript>().tS_ ?? FindObjectOfType<textScript>(true);
            var amount = gui.uiObjects[7].GetComponent<Text>();
            native = amount.font;
            var panel = amount.transform.parent;
            original = panel.Find("IconMoney").GetComponent<Image>();
            wasEnabled = original.enabled;
            file = Path.Combine(Path.GetDirectoryName(Application.dataPath),
                "mods", "Currencies", "currency.txt");
            symbols = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 24);
            var slot = original.rectTransform;
            trigger = Picker.Button(panel, "CurrencyButton", slot.anchoredPosition,
                new Vector2(23, 32), Color.clear);
            trigger.GetComponent<RectTransform>().anchorMin = slot.anchorMin;
            trigger.GetComponent<RectTransform>().anchorMax = slot.anchorMax;
            badge = Picker.Sign(trigger.transform, symbols, Vector2.zero, 24);
            trigger.onClick.AddListener(Open);
            int index = 0;
            try
            {
                if (File.Exists(file)) index = Math.Max(0, Array.IndexOf(Codes, File.ReadAllText(file).Trim()));
            }
            catch (Exception ex) { Log("Read currency: " + ex.Message); }
            Select(index, false);
        }
        catch (Exception ex)
        {
            Log("Currency HUD unavailable (IconMoney, TextMoney, textScript): " + ex.Message);
            enabled = false;
        }
    }

    void Open()
    {
        if (gui.menuOpen) return;
        if (!blocker)
        {
            blocker = Picker.Popup(trigger, native, symbols, Codes, Signs, choices,
                i => Select(i, true));
            blocker.onClick.AddListener(Close);
        }
        for (int i = 0; i < choices.Length; i++)
            choices[i].image.color = i == current ? new Color32(131, 192, 230, 255) :
                new Color32(244, 244, 244, 255);
        blocker.transform.SetAsLastSibling();
        blocker.gameObject.SetActive(true);
    }

    void Close()
    {
        if (blocker) blocker.gameObject.SetActive(false);
    }

    void Select(int index, bool save)
    {
        current = index;
        Close();
        original.enabled = Codes[index] == "USD" && wasEnabled;
        badge.enabled = !original.enabled;
        var sign = Signs[index];
        badge.text = Picker.Supported(symbols, sign) ? sign : Codes[index];
        badge.fontSize = badge.text.Length == 1 ? 24 : 15;
        while (badge.fontSize > 8 && badge.preferredWidth > 19) badge.fontSize--;
        badge.rectTransform.anchoredPosition = Vector2.up * 2;
        unit = Picker.Supported(native, sign) ? sign : Codes[index];
        if (unit.Length > 1) unit += " ";
        words.GetText(7);
        labels.Apply(words, unit);
        if (!save) return;
        string tmp = file + "." + Guid.NewGuid().ToString("N");
        try
        {
            var dir = Path.GetDirectoryName(file);
            foreach (var path in new[] { Path.GetDirectoryName(dir), dir, file })
                if ((File.Exists(path) || Directory.Exists(path)) &&
                    (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Unexpected link");
            File.WriteAllText(tmp, Codes[index]);
            if (File.Exists(file)) File.Replace(tmp, file, null);
            else File.Move(tmp, file);
        }
        catch (Exception ex) { Log("Save currency: " + ex.Message); }
        finally
        {
            try { if (File.Exists(tmp)) File.Delete(tmp); }
            catch (Exception ex) { Log("Currency file cleanup: " + ex.Message); }
        }
    }

    void LateUpdate()
    {
        if (!trigger || !gui || !words) { enabled = false; return; }
        if (gui.menuOpen || !trigger.gameObject.activeInHierarchy) Close();
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 1;
        if (unit != "$" && words.GetText(7)?.Trim() == "$") labels.Apply(words, unit);
    }

    void OnDisable()
    {
        labels.Restore();
        if (original) original.enabled = wasEnabled;
        if (trigger) Destroy(trigger.gameObject);
        if (blocker) Destroy(blocker.gameObject);
        if (symbols) Destroy(symbols);
    }
}
