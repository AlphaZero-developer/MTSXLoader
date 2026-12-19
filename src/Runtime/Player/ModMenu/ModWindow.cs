using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Mgs.Host;

internal sealed partial class ModWindow
{
    readonly Transform main;
    readonly Button template, entry;
    readonly string root;
    readonly bool nested;
    readonly Dictionary<string, bool> initial = new();
    readonly Dictionary<string, Version> published = new();
    List<MenuMod> mods;
    RectTransform window;
    Task<Dictionary<string, Version>> check;
    bool compared;
    bool ru;
    string notice = "";
    string T(string russian, string english) => ru ? russian : english;

    internal ModWindow(Menu_Start menu, string root, bool nested)
    {
        this.root = root;
        this.nested = nested;
        main = menu.transform.Find("Menue");
        var panel = (RectTransform)main.Find("Panel_Buttons_Main");
        template = panel.Find("Button_Optionen").GetComponent<Button>();
        entry = MakeButton(panel, "Mods", Open);
        entry.name = "MTSXMods";
        entry.transform.SetSiblingIndex(template.transform.GetSiblingIndex() + 1);
        // Keep the original bounds and distribute the remaining space between buttons.
        var layout = panel.GetComponent<VerticalLayoutGroup>();
        layout.childForceExpandHeight = true;
        layout.spacing = 0;
        Tick();
    }

    internal void Tick()
    {
        if (!entry) return;
        var caption = template.GetComponentInChildren<Text>(true).text;
        Localize(caption.Any(c => c >= 'А' && c <= 'я'));
        FinishCheck();
    }

    void FinishCheck()
    {
        if (!window || check == null || !check.IsCompleted) return;
        ReadResult();
        Draw();
    }

    bool Offline => File.Exists(Path.Combine(Plugin.Root, "MgsNative", "offline.flag")) ||
        File.Exists(Path.Combine(root, "safe-mode.flag"));

    void ReadResult()
    {
        compared = false;
        published.Clear();
        if (Offline)
        {
            check = null;
            notice = T("Проверка отключена", "Checks disabled");
            return;
        }
        if (check == null || !check.IsCompleted) return;
        if (check.IsFaulted)
        {
            Debug.LogWarning("MTSX catalog: " + check.Exception.GetBaseException().Message);
            notice = T("Каталог недоступен", "Catalog unavailable");
        }
        else
        {
            compared = true;
            foreach (var mod in mods)
                if (check.Result.TryGetValue(mod.Key, out var version)) published[mod.Key] = version;
            notice = T("Проверено версий", "Versions checked") + $"  {published.Count}/{mods.Count}";
        }
        check = null;
    }

    void Localize(bool russian)
    {
        bool changed = ru != russian;
        ru = russian;
        entry.GetComponentInChildren<Text>(true).text = T("Моды", "Mods");
        if (changed && window) { notice = ""; Draw(); }
    }

    void Open()
    {
        if (window) return;
        try
        {
            mods = MenuMod.Scan(root, nested);
            foreach (var mod in mods)
                if (!initial.ContainsKey(mod.Key)) initial.Add(mod.Key, mod.Initial);
            notice = "";
        }
        catch (Exception ex)
        {
            Debug.LogWarning("MTSX mods: " + ex.Message);
            mods = new();
            notice = T("Ошибка чтения папки модов", "Cannot read mods folder");
        }
        scroll = null;
        check = MenuCatalog.Current;
        if (mods.Count > 0) ReadResult();
        Draw();
        main.gameObject.SetActive(false);
    }

    void Close()
    {
        main.gameObject.SetActive(true);
        Clear();
    }

    void Clear()
    {
        if (!window) return;
        window.gameObject.SetActive(false);
        window.name = "Closing";
        Object.Destroy(window.gameObject);
        window = null;
    }

    void Toggle(MenuMod mod, bool disabled)
    {
        try { mod.Toggle(disabled); notice = ""; }
        catch (Exception ex)
        {
            Debug.LogWarning("MTSX " + mod.Name + ": " + ex.Message);
            notice = T("Не удалось изменить состояние", "Cannot change state");
        }
        Draw();
    }

    internal Task PendingCheck => check;

    void CheckVersions()
    {
        if (check != null) return;
        notice = "";
        if (!Offline) MenuCatalog.Refresh(mods);
        check = MenuCatalog.Current;
        ReadResult();
        Draw();
    }
}
