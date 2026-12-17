using System.IO;

namespace Mgs.Host;

public sealed partial class Plugin
{
    internal static bool AddonsEnabled = true, CountriesEnabled = true;
    static bool Native => File.Exists(Path.Combine(Root, "MgsNative", "installed.json"));
    static string Packages => Path.Combine(Root, Native ? "mods" : "MgsMods");
    internal static string AddonPath => Native ? Path.Combine(Packages, "AutoAddons") : Packages;
    static bool SafeMode => File.Exists(Path.Combine(Packages, "safe-mode.flag"));

    static void LoadPackages(Journal journal)
    {
        if (!Native)
        {
            AddonsEnabled = CountriesEnabled = !SafeMode;
            Mods.LoadFolder(Packages);
            return;
        }
        AddonsEnabled = CountriesEnabled = false;
        string root = Packages;
        Directory.CreateDirectory(root);
        if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Unexpected link for mods");
        bool Active(string name)
        {
            string dir = Path.Combine(root, name);
            return !SafeMode && Directory.Exists(dir) && (File.GetAttributes(dir) & FileAttributes.ReparsePoint) == 0 &&
                File.Exists(Path.Combine(dir, "enabled.flag")) && !File.Exists(Path.Combine(dir, "disabled.flag"));
        }
        AddonsEnabled = Active("AutoAddons");
        CountriesEnabled = Active("Countries");
        journal.Write($"NATIVE mods=mods addons={AddonsEnabled} countries={CountriesEnabled}");
        Mods.LoadModDirectories(root);
    }
}
