using System;
using System.Linq;

internal sealed partial class CampaignChecks
{
    partial void AfterCapture(mainScript main, GUI_Main gui, ref System.Collections.IEnumerator frames)
    {
        if (stage == "create") return;
        var module = AppDomain.CurrentDomain.GetAssemblies()
            .Single(a => a.GetName().Name == "AutoAddons");
        var probe = module.GetType("Mgs.Host.ModTest", true);
        main.multiplayer = stage == "reload";
        try
        {
            probe.GetMethod("Run").Invoke(Activator.CreateInstance(probe), null);
            Check(true, "addon queue multiplayer=" + main.multiplayer);
        }
        finally { main.multiplayer = false; }
    }
}
