using System;
using System.IO;
using System.Reflection;
using UnityEngine.UI;

namespace Mgs.Host;

public interface IAddonModule
{
    void AddonPicker(Menu_Dev_AddonSelectGame picker, mainScript main, roomScript room);
    bool AddonStarted(Menu_Dev_AddonDo menu, gameScript game);
    void AddonState(mainScript main, string file, bool save);
    void Tick(float time);
    void Clear();
}

public interface ICountryModule
{
    void CountryFlags(GUI_Main gui);
    void CountryName(textScript text, settingsScript settings, int id, ref string name);
    void CountryPicker(mpMain menu, mainScript main, textScript text, GUI_Main gui);
    int CountryValue(Dropdown box);
}

public sealed partial class Plugin
{
    internal static IAddonModule Addons;
    internal static ICountryModule Countries;

    internal static string VersionOf(object module) => module.GetType().Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion.Split('+')[0];

    static T LoadModule<T>(string id, Journal log) where T : class
    {
        try
        {
            string dir = Path.Combine(Packages, id);
            string file = Path.Combine(dir, id + ".dll");
            if (SafeMode || !Directory.Exists(dir) ||
                (File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0 ||
                File.Exists(Path.Combine(dir, "disabled.flag")) || !File.Exists(file) ||
                (File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0) return null;
            var assembly = Assembly.Load(File.ReadAllBytes(file));
            if (assembly.GetName().Name != id) throw new InvalidDataException("Unexpected assembly");
            var instance = (T)Activator.CreateInstance(assembly.GetType("Mgs.Host." + id, true));
            log.Write("MODULE " + id + " " + VersionOf(instance));
            return instance;
        }
        catch (Exception ex)
        {
            log.Write("MODULE_DISABLED " + id + " " + ex.GetType().Name);
            return null;
        }
    }

    static partial void ResetAddonOrders() => Addons?.Clear();
    static partial void AddonState(mainScript main, string file, bool save) =>
        Addons?.AddonState(main, file, save);
    public static void AddonPicker(Menu_Dev_AddonSelectGame __instance, mainScript ___mS_, roomScript __0)
        => Addons?.AddonPicker(__instance, ___mS_, __0);
    public static bool AddonStarted(Menu_Dev_AddonDo menu, gameScript game)
        => Addons?.AddonStarted(menu, game) ?? false;
    public static void CountryFlags(GUI_Main __instance) => Countries?.CountryFlags(__instance);
    public static void CountryName(textScript __instance, settingsScript ___settings_,
        int __0, ref string __result) =>
        Countries?.CountryName(__instance, ___settings_, __0, ref __result);
    public static void CountryPicker(mpMain __instance, mainScript ___mS_, textScript ___tS_,
        GUI_Main ___guiMain_) => Countries?.CountryPicker(__instance, ___mS_, ___tS_, ___guiMain_);
    public static int CountryValue(Dropdown box) => Countries?.CountryValue(box) ?? box.value;
}
