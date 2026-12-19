using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace Mgs.Host;

public sealed partial class Plugin
{
    internal static readonly string LoaderVersion = typeof(Plugin).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion.Split('+')[0];
    static bool checkedUpdates;
    float menuCheck;
    Text badge;
    ModWindow modsWindow;

    void CheckUpdates()
    {
        if (checkedUpdates || Application.isBatchMode || !Native || SafeMode) return;
        checkedUpdates = true;
        var state = Path.Combine(Root, "MgsNative");
        if (File.Exists(Path.Combine(state, "offline.flag"))) return;
        var exe = Path.Combine(state, "MTSX.Update.exe");
        if (!UpdaterInstall.Prepare(Root, journal.Write)) return;
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        using var child = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = exe,
            WorkingDirectory = state,
            Arguments = process.Id.ToString(),
            UseShellExecute = false,
            CreateNoWindow = true
        });
    }

    void UpdateMenu()
    {
        if (Time.unscaledTime < menuCheck) return;
        menuCheck = Time.unscaledTime + 1;
        if (badge) { modsWindow?.Tick(); return; }
        var menu = FindObjectOfType<Menu_Start>();
        if (!menu) return;
        badge = AttachVersion(menu);
        modsWindow = null;
        Mods.Try(() => modsWindow = new ModWindow(menu, Packages, Native));
    }

    static string ModVersion(string name)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.GetName().Name != name + ".mgs") continue;
            var type = assembly.GetType(name + "." + name + "Mod");
            if (type == null) continue;
            var active = type.GetProperty("Active");
            // CountryEras 1.1.0 predates the activation property.
            if (active?.GetValue(null) is true ||
                (name == "CountryEras" && active == null &&
                    assembly.GetName().Version.ToString(3) == "1.1.0"))
                return assembly.GetName().Version.ToString(3);
        }
        return null;
    }

    internal static Text AttachVersion(Menu_Start menu)
    {
        var existing = menu.transform.Find("MTSXLoader");
        if (existing) return existing.GetComponent<Text>();
        var footer = menu.transform.Find("CopyrightText")?.GetComponent<Text>();
        var native = footer ? footer : menu.uiObjects[0].GetComponent<Text>();
        var obj = new GameObject("MTSXLoader", typeof(RectTransform), typeof(Text));
        obj.layer = native.gameObject.layer;
        var text = obj.GetComponent<Text>();
        var r = text.rectTransform;
        r.SetParent(menu.transform, false);
        r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
        r.anchoredPosition = new Vector2(12, -10);
        r.sizeDelta = new Vector2(310, 180);
        text.font = native.font;
        text.fontStyle = native.fontStyle;
        text.fontSize = native.fontSize;
        text.color = native.color;
        text.alignment = TextAnchor.UpperLeft;
        text.raycastTarget = false;
        foreach (var effect in native.GetComponents<Shadow>())
        {
            Shadow copy = effect is Outline ? obj.AddComponent<Outline>() : obj.AddComponent<Shadow>();
            copy.effectColor = effect.effectColor;
            copy.effectDistance = effect.effectDistance;
            copy.useGraphicAlpha = effect.useGraphicAlpha;
        }
        text.text = "MTSXLoader " + LoaderVersion;
        return text;
    }

    internal static string ModuleVersions()
    {
        var versions = new System.Collections.Generic.List<string>();
        if (Addons != null) versions.Add("AutoAddons " + VersionOf(Addons));
        if (Countries != null) versions.Add("Countries " + VersionOf(Countries));
        foreach (var name in new[] { "CountryEras", "MarketEvents", "BetterSpeed", "Currencies" })
        {
            var version = ModVersion(name);
            if (version != null) versions.Add(name + " " + version);
        }
        return string.Join(" ", versions);
    }
}
