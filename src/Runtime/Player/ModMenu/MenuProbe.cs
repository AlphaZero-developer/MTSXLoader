using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    void TestModMenu(Menu_Start start)
    {
        string root = Path.Combine(Plugin.Root, "mods");
        Check(Path.GetFileName(Plugin.Root).StartsWith("logos-") &&
            Directory.Exists(Path.Combine(Plugin.Root, "profile")), "temporary profile");
        var menu = start.transform;
        var view = new ModWindow(start, root, true);
        var entry = menu.Find("Menue/Panel_Buttons_Main/MTSXMods").GetComponent<Button>();
        Check(entry.GetComponentInChildren<Text>(true).text == "Моды", "Russian entry");
        PreviewMenu(start);
        entry.onClick.Invoke();
        Transform Window() => menu.Find("MTSXModWindow");
        void Click(string path) => Window().GetComponentsInChildren<Button>(true)
            .Single(b => b.name == path).onClick.Invoke();
        Click("Sort0");
        Check(Window().Find("Table/Viewport/Content/Row0").GetComponentInChildren<Text>(true)
            .text != "AutoAddons", "descending name");
        Click("Sort0");
        Check(Window() && !menu.Find("Menue").gameObject.activeSelf, "open");
        PreviewMenu(start, "mods.png");
        if (!File.Exists(Path.Combine(Plugin.Root, "MgsNative", "offline.flag")))
        {
            var startup = MenuCatalog.Current;
            Check(startup != null && startup.Wait(30000), "startup catalog without button");
            view.Tick();
            Check(Window().GetComponentsInChildren<Text>(true)
                .Any(t => t.text == "Актуально" || t.text == "Есть обновление"),
                "signed catalog versions");
            PreviewMenu(start, "versions.png");
            Click("Back");
            entry.onClick.Invoke();
            Check(startup == MenuCatalog.Current && view.PendingCheck == null &&
                Window().GetComponentsInChildren<Text>(true).Any(t => t.text == "Актуально"),
                "reopen uses startup result");
            Click("Check");
            Check(MenuCatalog.Current != startup && MenuCatalog.Current.Wait(30000),
                "manual refresh");
            view.Tick();
        }
        else Check(MenuCatalog.Current == null && Window().GetComponentsInChildren<Text>(true)
            .Any(t => t.text == "Проверка отключена"), "offline");
        foreach (var item in new[] { "MoreLogo/MoreLogo.mgs.dll.disabled", "Countries/disabled.flag" })
        {
            string flag = Path.Combine(root, item);
            Check(!File.Exists(flag), "initial " + item);
            string button = "Toggle_" + item.Split('/')[0];
            Click(button);
            Check(File.Exists(flag), "disabled " + item);
            if (item.StartsWith("MoreLogo")) PreviewMenu(start, "disabled.png", 1280, 720);
            Click("Back");
            Check(menu.Find("Menue").gameObject.activeSelf, "back");
            entry.onClick.Invoke();
            Click(button);
            Check(!File.Exists(flag), "enabled " + item);
        }
        Click("Back");
        string extra = Path.Combine(root, "ZZTest.mgs.xml");
        using (File.Open(extra, FileMode.CreateNew)) { }
        try
        {
            entry.onClick.Invoke();
            var table = Window().Find("Table").GetComponent<ScrollRect>();
            Check(table.content.Find("Row0"), "scroll content");
            if (table.content.childCount > 10)
            {
                Check(table.verticalScrollbar.gameObject.activeSelf, "scrollbar");
                table.content.anchoredPosition = new Vector2(0, 44);
                PreviewMenu(start, "scrolled.png");
            }
            Click("Back");
        }
        finally { File.Delete(extra); }
    }
}
