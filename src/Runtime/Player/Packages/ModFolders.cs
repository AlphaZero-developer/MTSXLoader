using System.IO;

namespace Mgs.Host;

public sealed partial class Plugin
{
    static bool Native => File.Exists(Path.Combine(Root, "MgsNative", "installed.json"));
    static string Packages => Path.Combine(Root, Native ? "mods" : "MgsMods");
    public static string AddonPath => Native ? Path.Combine(Packages, "AutoAddons") : Packages;
    static bool SafeMode => File.Exists(Path.Combine(Packages, "safe-mode.flag"));

    static void LoadPackages(Journal journal)
    {
        string root = Packages;
        Directory.CreateDirectory(root);
        if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Unexpected link for mods");
        if (Native && !SafeMode) LegacyModules.Migrate(Root, journal.Write);
        Addons = LoadModule<IAddonModule>("AutoAddons", journal);
        Countries = LoadModule<ICountryModule>("Countries", journal);
        if (Native)
        {
            journal.Write($"NATIVE mods=mods addons={Addons != null} countries={Countries != null}");
            Mods.LoadModDirectories(root);
        }
        else Mods.LoadFolder(root);
    }
}
