using System;
using System.Reflection;
using Mgs.ModApi;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace EnginePort;

public sealed class EnginePortMod : Mod
{
    public override string Id => "mgs.engine-port";
    Context host;
    Menu_Dev_Engine menu;
    Button button;
    int index;
    UnityEventCallState previous;
    Func<int> recalculate;

    public override void Load(Context context)
    {
        host = context;
        context.OnEvent = notice =>
        {
            if (notice.Signal == Signal.NewGame || notice.Signal == Signal.Loaded)
                Attach();
        };
    }

    void Attach()
    {
        if (button) return;
        menu = Object.FindObjectOfType<Menu_Dev_Engine>(true);
        var method = typeof(Menu_Dev_Engine).GetMethod("UpdateFeatureData",
            BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
        if (!menu || method?.ReturnType != typeof(int))
        {
            host.Log("Missing Menu_Dev_Engine.UpdateFeatureData()");
            return;
        }
        recalculate = (Func<int>)method.CreateDelegate(typeof(Func<int>), menu);
        foreach (var candidate in menu.GetComponentsInChildren<Button>(true))
        {
            var click = candidate.onClick;
            for (int i = 0; i < click.GetPersistentEventCount(); i++)
            {
                if (click.GetPersistentTarget(i) != menu ||
                    click.GetPersistentMethodName(i) != nameof(Menu_Dev_Engine.BUTTON_OK))
                    continue;
                previous = click.GetPersistentListenerState(i);
                if (previous == UnityEventCallState.Off) continue;
                button = candidate;
                index = i;
                click.SetPersistentListenerState(i, UnityEventCallState.Off);
                click.AddListener(Confirm);
                return;
            }
        }
        host.Log("Missing Menu_Dev_Engine.BUTTON_OK() listener");
    }

    void Confirm()
    {
        recalculate();
        var engine = menu.eSUpdate_;
        int target = menu.spezialplatform;
        if (!engine || engine.updating || engine.spezialplatform == target || target < 0 ||
            menu.preis != 0 || Array.IndexOf(menu.features, true) >= 0 ||
            !GameObject.Find("PLATFORM_" + target)?.GetComponent<platformScript>())
        {
            menu.BUTTON_OK();
            return;
        }

        // Build 20855306 uses the cached price as a gate, then recomputes
        // actual costs from the feature list immediately before Pay.
        menu.preis = 1;
        try { menu.BUTTON_OK(); }
        finally { menu.preis = 0; }

        // Work only completes a task when progress crosses zero from above.
        if (engine && engine.updating && engine.spezialplatformUpdate == target &&
            engine.devPoints <= 0)
            engine.devPoints = engine.devPointsStart = 1f;
    }

    public override void Unload()
    {
        if (host != null) host.OnEvent = null;
        if (button)
        {
            button.onClick.RemoveListener(Confirm);
            button.onClick.SetPersistentListenerState(index, previous);
        }
        button = null;
        menu = null;
        recalculate = null;
        host = null;
    }
}
