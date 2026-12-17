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

    void CheckUpdates()
    {
        if (checkedUpdates || Application.isBatchMode || !Native || SafeMode) return;
        checkedUpdates = true;
        var state = Path.Combine(Root, "MgsNative");
        if (File.Exists(Path.Combine(state, "offline.flag"))) return;
        var exe = Path.Combine(state, "MTSX.Update.exe");
        if (!File.Exists(exe) || (File.GetAttributes(exe) & FileAttributes.ReparsePoint) != 0 ||
            (File.GetAttributes(state) & FileAttributes.ReparsePoint) != 0) return;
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
        if (badge || Time.unscaledTime < menuCheck) return;
        menuCheck = Time.unscaledTime + 1;
        var menu = FindObjectOfType<Menu_Start>();
        if (menu) badge = AttachVersion(menu);
    }

    internal static Text AttachVersion(Menu_Start menu)
    {
        var native = menu.uiObjects[0].GetComponent<Text>();
        var existing = menu.transform.Find("MTSXLoader");
        if (existing) return existing.GetComponent<Text>();
        var obj = new GameObject("MTSXLoader", typeof(RectTransform), typeof(Text), typeof(Shadow));
        obj.layer = native.gameObject.layer;
        var text = obj.GetComponent<Text>();
        var r = text.rectTransform;
        r.SetParent(menu.transform, false);
        r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
        r.anchoredPosition = new Vector2(12, -10);
        r.sizeDelta = new Vector2(320, 68);
        text.font = native.font;
        text.fontSize = 14;
        text.alignment = TextAnchor.UpperLeft;
        text.color = Color.white;
        text.raycastTarget = false;
        text.text = "MTSXLoader " + LoaderVersion +
            (Addons != null ? "\nAutoAddons " + VersionOf(Addons) : "") +
            (Countries != null ? "\nCountries " + VersionOf(Countries) : "");
        return text;
    }
}
