using System;
using System.IO;
using Mgs.ModApi;
using Mgs.Economy;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Competition;

public sealed class CompetitionMod : Mod
{
    public override string Id => "mgs.competition";
    IDisposable registration;
    CompetitionPanel panel;
    public override void Load(Context context)
    {
        if (registration != null) return;
        if (!Economy.Available) { context.Log("Missing Economy v1 bridge"); return; }
        var dir = Path.GetDirectoryName(GetType().Assembly.Location);
        var path = Path.Combine(dir,"Competition.ini");
        var c = File.Exists(path) ? CompetitionConfig.Parse(File.ReadLines(path))
            : new CompetitionConfig();
        if (!c.Enabled) return;
        var engine = new CompetitionEngine(c);
        var integration = new EconomyIntegration(engine,c,context.Log);
        registration = Economy.Register(Id,0,integration);
        var go = new GameObject("Competition");
        Object.DontDestroyOnLoad(go);
        panel = go.AddComponent<CompetitionPanel>();
        panel.Setup(engine,c);
        integration.Panel = panel;
        context.OnEvent = notice =>
        {
            if (notice.Signal != Signal.NewGame && notice.Signal != Signal.Loaded) return;
            integration.Reset();
            if (panel) panel.ResetWorld();
        };
        context.Log(c.ShadowMode ? "Shadow" : "Dynamic");
    }
    public override void Unload()
    {
        registration?.Dispose();
        registration = null;
        if (panel) Object.Destroy(panel.gameObject);
    }
}
