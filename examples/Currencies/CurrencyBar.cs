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

    MoneyLabels labels;
    GUI_Main gui;
    mainScript main;
    Image original;
    Font native, symbols;
    Button trigger, blocker;
    Text badge;
    readonly Button[] choices = new Button[Codes.Length];
    int current, preferred, date, country, year;
    decimal rate;
    bool comma;
    string file;
    bool wasEnabled;

    void Start()
    {
        try
        {
            gui = GetComponent<mainScript>().guiMain_ ?? FindObjectOfType<GUI_Main>(true);
            main = GetComponent<mainScript>();
            var amount = gui.uiObjects[7].GetComponent<Text>();
            labels = new MoneyLabels(amount);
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
            int index = -1;
            try
            {
                if (File.Exists(file)) index = Array.IndexOf(Codes, File.ReadAllText(file).Trim());
            }
            catch (Exception ex) { Log("Read currency: " + ex.Message); }
            Select(index, false);
        }
        catch (Exception ex)
        {
            Log("Currency HUD unavailable (IconMoney, TextMoney, GetMoney): " + ex.Message);
            enabled = false;
        }
    }

    void Open()
    {
        if (gui.menuOpen) return;
        Refresh();
        if (!blocker)
        {
            blocker = Picker.Popup(trigger, native, symbols, Codes, Signs, choices,
                i => Select(i, true));
            blocker.onClick.AddListener(Close);
        }
        UpdateOptions();
        blocker.transform.SetAsLastSibling();
        blocker.gameObject.SetActive(true);
    }

    void UpdateOptions()
    {
        var auto = blocker.transform.Find("Auto");
        auto.GetComponent<Image>().color = preferred < 0
            ? new Color32(131, 192, 230, 255) : new Color32(244, 244, 244, 255);
        var names = main.tS_ ? main.tS_.country_EN : null;
        bool ru = main.settings_.language == 9 || (main.settings_.language == 0 &&
            names?.Length > 1 && names[0]?.Trim() == "США");
        auto.Find("Label").GetComponent<Text>().text = ru ? "Авто по стране студии" :
            "Auto by studio country";
        string code = Codes[current];
        string number = rate.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture);
        if (comma) number = number.Replace('.', ',');
        string period = code == "RUB" && date >= 199207
            ? $"{date % 100:00}.{date / 100}" : (date / 100).ToString();
        if (code == "RUB" && date < 199801) code = date < 199201 ? "SUR" : "RUR";
        blocker.transform.Find("Rate/Value").GetComponent<Text>().text =
            code == "USD" ? "USD" : $"{period}     1 USD = {number} {code}";
        for (int i = 0; i < choices.Length; i++)
        {
            choices[i].interactable = RateCalendar.Get(Codes[i], date) > 0;
            choices[i].image.color = i == current ? new Color32(131, 192, 230, 255) :
                new Color32(244, 244, 244, 255);
        }
    }

    void Close()
    {
        if (blocker) blocker.gameObject.SetActive(false);
    }

    void Refresh()
    {
        date = RateCalendar.Date(main);
        year = main.year;
        country = StudioCurrency.Country(main);
        int index = preferred < 0
            ? Array.IndexOf(Codes, StudioCurrency.Resolve(country, year)) : preferred;
        decimal next = RateCalendar.Get(Codes[index], date);
        if (next == 0) { index = Array.IndexOf(Codes, "USD"); next = 1; }
        bool separator = main.GetMoney(1000, false).Contains(",");
        if (blocker && blocker.gameObject.activeSelf) UpdateOptions();
        if (current == index && rate == next && separator == comma) return;
        rate = next;
        comma = separator;
        current = index;
        original.enabled = Codes[index] == "USD" && wasEnabled;
        badge.enabled = !original.enabled;
        var sign = Signs[index];
        badge.text = Picker.Supported(symbols, sign) ? sign : Codes[index];
        badge.fontSize = badge.text.Length == 1 ? 24 : 15;
        while (badge.fontSize > 8 && badge.preferredWidth > 19) badge.fontSize--;
        badge.rectTransform.anchoredPosition = Vector2.up * 2;
        string unit = Picker.Supported(native, sign) ? sign : Codes[index];
        labels.Apply(new Exchange(rate, unit, comma));
        if (blocker && blocker.gameObject.activeSelf) UpdateOptions();
    }

    void Select(int index, bool save)
    {
        if (save && index >= 0 && RateCalendar.Get(Codes[index], RateCalendar.Date(main)) == 0) return;
        preferred = index;
        Close();
        Refresh();
        if (!save) return;
        string tmp = file + "." + Guid.NewGuid().ToString("N");
        try
        {
            var dir = Path.GetDirectoryName(file);
            foreach (var path in new[] { Path.GetDirectoryName(dir), dir, file })
                if ((File.Exists(path) || Directory.Exists(path)) &&
                    (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Unexpected link");
            File.WriteAllText(tmp, index < 0 ? "AUTO" : Codes[index]);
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
        if (!trigger || !gui || !main) { enabled = false; return; }
        if (date != RateCalendar.Date(main) || (preferred < 0 &&
            (year != main.year || country != StudioCurrency.Country(main)))) Refresh();
        if (gui.menuOpen || !trigger.gameObject.activeInHierarchy) Close();
    }

    void OnDisable()
    {
        labels?.Dispose();
        if (original) original.enabled = wasEnabled;
        if (trigger) Destroy(trigger.gameObject);
        if (blocker) Destroy(blocker.gameObject);
        if (symbols) Destroy(symbols);
    }
}
