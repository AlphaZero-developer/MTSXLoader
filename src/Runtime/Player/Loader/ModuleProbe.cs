using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Mgs.Host;

public abstract class ModuleProbe
{
    protected const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    protected void Write(string line) =>
        File.AppendAllText(Path.Combine(Plugin.Root, "probe.txt"), line + "\n");
    protected void Check(bool success, string message)
    {
        if (!success) throw new Exception(message);
        Write("PASS " + message);
    }
    public abstract void Run();
}

internal sealed partial class PlayerProbe
{
    System.Collections.IEnumerator LoadCountries()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(2);
        for (int i = 0; i < 120; i++)
        {
            yield return null;
            if (Resources.FindObjectsOfTypeAll<mpMain>().Length != 0) break;
        }
        try
        {
            var start = Resources.FindObjectsOfTypeAll<Menu_Start>().First();
            var label = Plugin.AttachVersion(start);
            if (File.Exists(Path.Combine(Plugin.Root, "menu.flag")))
            {
                TestModMenu(start);
                Write("COMPLETE");
                quit = 3;
                yield break;
            }
            Check(label == Plugin.AttachVersion(start) && !label.raycastTarget &&
                label.text.Contains("MTSXLoader "), "MENU versions");
            Check(Plugin.ModuleVersions().Contains("CountryEras ") ==
                File.Exists(Path.Combine(Plugin.Root, "eras.flag")), "MENU CountryEras state");
            PreviewMenu(start);
            void Test(string name, object module)
            {
                bool expected = !File.Exists(Path.Combine(Plugin.Root, name + ".skip"));
                Check(expected == (module != null) && expected == Plugin.ModuleVersions().Contains(name + " "),
                    name + " active=" + expected);
                if (!expected) return;
                Check(Plugin.ModuleVersions().Contains(name + " " + Plugin.VersionOf(module)), name + " version");
                var type = module.GetType().Assembly.GetType("Mgs.Host.ModTest", true);
                ((ModuleProbe)Activator.CreateInstance(type)).Run();
            }
            Test("AutoAddons", Plugin.Addons);
            Test("Countries", Plugin.Countries);
            Write("COMPLETE");
        }
        catch (Exception ex) { Write("FAIL " + ex); }
        quit = 3;
    }
}
