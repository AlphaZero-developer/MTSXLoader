using System;
using System.IO;
using Mgs.ModApi;
using UnityEngine;

namespace Mgs.Host;

public sealed partial class Plugin : MonoBehaviour
{
    internal static Runtime Mods;
    internal static readonly Panel Panel = new();
    internal static bool Solo(mainScript main) => Mods != null && Mods.Count > 0 && main && !main.multiplayer;
    public static string Root => Path.GetDirectoryName(Application.dataPath);
    Journal journal;

    public static void Boot()
    {
        if (Mods != null) return;
        var go = new GameObject("MGS SDK");
        DontDestroyOnLoad(go);
        go.AddComponent<Plugin>();
    }

    Mgs.ModApi.AI.ChatModel chat;
    void ConfigureStrategies()
    {
        if (Application.isBatchMode || SafeMode)
            return;
        string Read(string key) => Environment.GetEnvironmentVariable(key);
        string allowed = Read("MGS_AI_PACKS");
        string planners = Read("MGS_PLANNER_PACKS") ?? "";
        string production = Read("MGS_PRODUCTION_PACKS") ?? "";
        if (string.IsNullOrWhiteSpace(allowed) && string.IsNullOrWhiteSpace(planners) &&
            string.IsNullOrWhiteSpace(production)) return;
        try
        {
            chat = Mgs.ModApi.AI.ChatModel.FromEnvironment();
            void Configure(string ids, string kind, Action<string, Mgs.ModApi.AI.ITextModel> bind)
            {
                foreach (var item in ids.Split(','))
                {
                    if (string.IsNullOrWhiteSpace(item)) continue;
                    string id = item.Trim();
                    try
                    {
                        bind(id, chat);
                        journal.Write(kind + "_ENABLED pack=" + id);
                    }
                    catch (ArgumentException) { journal.Write(kind + "_FALLBACK reason=invalid_id"); }
                }
            }
            Configure(production, "PRODUCTION", Mods.SetProductionModel);
            Configure(planners, "PLANNER", Mods.SetPlannerModel);
            Configure(allowed ?? "", "STRATEGY", Mods.SetStrategyModel);
        }
        catch (Exception ex)
        {
            if (production.Length > 0) journal.Write("PRODUCTION_FALLBACK reason=" + ex.GetType().Name);
            if (planners.Length > 0) journal.Write("PLANNER_FALLBACK reason=" + ex.GetType().Name);
            if (!string.IsNullOrWhiteSpace(allowed))
                journal.Write("STRATEGY_FALLBACK reason=" + ex.GetType().Name);
        }
    }

    void Awake()
    {
        journal = new Journal(Root, text => Debug.Log("[MGS] " + text));
        journal.Write($"START sdk=0.21.1 unity={Application.unityVersion} bits={IntPtr.Size*8}");
        Mods = new Runtime(journal.Write);
        EconomyBridge.Init(journal.Write);
        ConfigureStrategies();
        var record = Path.Combine(Root, "record.flag");
        if (File.Exists(record))
            Mods.Try(() =>
            {
                var parts = File.ReadAllText(record).Trim().Split(':');
                Mods.RecordPolicy(parts[0], parts[1]);
                journal.Write("RECORD_ENABLED pack=" + parts[0] + " target=" + parts[1]);
            });
        Mods.Try(() => LoadPackages(journal));
        Mods.Try(CheckUpdates);
        journal.Write(Mods.Count > 0 ? $"READY mods={Mods.Count} hooks=30" : "IDLE no active mods");
        if (Application.isBatchMode && File.Exists(Path.Combine(Root, "probe.flag")))
            gameObject.AddComponent<PlayerProbe>();
    }

    void LateUpdate()
    {
        Addons?.Tick(Time.unscaledTime);
        Mods.Tick();
        Panel.Tick();
        UpdateMenu();
    }

    void OnDestroy()
    {
        Addons?.Clear();
        Selection.Reset();
        DeskVisual.ClearCache();
        if (Mods?.Recording is PolicyRecorder recorder)
            Mods.Try(() =>
            {
                if (recorder.Count > 0) recorder.Export(Path.Combine(Root, "training.csv"));
                journal.Write("RECORD rows=" + recorder.Count);
            });
        EconomyBridge.Reset();
        Mods?.Dispose();
        chat?.Dispose();
        journal?.Write($"SUMMARY errors={Mods?.Errors} pending={Mods?.Pending}");
        journal?.Write("STOP");
    }
}
