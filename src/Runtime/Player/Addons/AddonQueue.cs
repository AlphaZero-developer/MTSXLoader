using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mgs.Host;

public sealed partial class AutoAddons : IAddonModule
{
    public void Clear() => AddonQueue.Clear();
    public void Tick(float time) => AddonQueue.Tick(time);
    public void AddonPicker(Menu_Dev_AddonSelectGame __instance, mainScript ___mS_, roomScript __0)
    {
        AddonQueue.Current = null;
        var existing = __instance.GetComponentInChildren<AddonControls>(true);
        bool enabled = ___mS_ && __0;
        if (existing) existing.gameObject.SetActive(enabled);
        if (!enabled) return;
        try
        {
            var controls = existing ?? AddonControls.Create(__instance);
            controls.Open(___mS_, __0);
            AddonQueue.Current = controls;
        }
        catch (Exception ex) { Debug.LogWarning("Addon picker: " + ex); }
    }

    public bool AddonStarted(Menu_Dev_AddonDo menu, gameScript game)
    {
        try { AddonQueue.Started(menu, game); }
        catch (Exception ex) { Debug.LogWarning("Addon template: " + ex); }
        return AddonQueue.Replaying;
    }
}

internal sealed partial class AddonQueue
{
    static readonly List<AddonQueue> orders = new();
    internal static AddonControls Current;
    static AddonQueue replay;
    internal static bool Replaying => replay != null;
    static float next;
    AddonTemplate template;
    gameScript original, last;
    Menu_Dev_AddonDo menu;
    Menu_Dev_AddonSelectGame picker;
    mainScript main;
    bool multiplayer;
    int total, started;

    internal static void Clear() { orders.Clear(); Current = null; next = 0; }
    internal static void Cancel(roomScript room) => orders.RemoveAll(q => q.template.Room == room);
    internal static int Remaining(roomScript room)
    {
        var q = orders.Find(x => x.template.Room == room);
        return q == null ? 0 : q.total - q.started;
    }

    internal static void Started(Menu_Dev_AddonDo editor, gameScript game)
    {
        if (replay != null)
        {
            replay.processed = null;
            replay.last = game;
            replay.started++;
            return;
        }
        var c = Current;
        Current = null;
        if (!c || !c.Main || !LocalAddon(c.Main, editor.gS_, game)) return;
        if (!c.Auto.isOn && Remaining(c.Room) == 0) return;
        var template = new AddonTemplate(editor);
        if (!template.Room || template.Room != c.Room) return;
        Cancel(c.Room);
        if (!c.Auto.isOn) return;
        orders.Add(new AddonQueue
        {
            original = editor.gS_, last = game, menu = editor, picker = c.Picker,
            main = c.Main, multiplayer = c.Main.multiplayer,
            template = template, started = 1, total = c.Total,
            preferSelf = System.IO.File.Exists(System.IO.Path.Combine(Plugin.AddonPath, "self-publish.flag"))
        });
    }

    internal static void Tick(float now)
    {
        if (orders.Count == 0 || now < next) return;
        next = now + 1;
        for (int i = orders.Count - 1; i >= 0; i--)
        {
            try { if (!orders[i].Advance()) orders.RemoveAt(i); }
            catch (Exception ex)
            {
                Debug.LogWarning("Addon queue stopped: " + ex);
                orders.RemoveAt(i);
            }
        }
    }

    static bool LocalAddon(mainScript player, gameScript basis, gameScript addon) =>
        basis && addon && basis.ownerID == player.myID && addon.ownerID == player.myID &&
        addon.originalGameID == basis.myID && (addon.typ_addon || addon.typ_addonStandalone);

    bool Advance()
    {
        if (!main || main.multiplayer != multiplayer || !picker || !menu || !template.Room ||
            !LocalAddon(main, original, last) || !original.isOnMarket) return false;
        if (Publish()) return true;
        if (last.isOnMarket && started >= total) return false;
        if (!last.isOnMarket || main.IsForcedPause() || main.GetGameSpeed() <= 0 ||
            template.Room.taskID != -1 || menu.gameObject.activeInHierarchy ||
            picker.gameObject.activeInHierarchy) return true;
        if (!picker.CheckGameData(original)) return false;
        replay = this;
        try
        {
            int before = started;
            if (!template.TryStart(main, started + 1)) return true;
            return started > before;
        }
        finally { replay = null; }
    }
}
