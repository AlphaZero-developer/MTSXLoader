using System;
using System.Linq;
using Mgs.ModApi;
using static Mgs.Host.Plugin;

namespace Mgs.Host;

public static class Selection
{
    static Menu_BuildRoom building;
    static Variant blueprint;
    static objectScript pending;
    static Variant furniture;

    public static void Reset()
    {
        if (pending && !pending.gekauft)
        {
            pending.preis -= furniture.Price;
            DeskVisual.Apply(pending, null);
        }
        pending = null;
        furniture = null;
        building = null;
        blueprint = null;
        Plugin.Panel.Close();
    }

    public static void Room(roomButtonScript __instance)
    {
        var ui = __instance;
        Mods.Try(() =>
        {
            Reset();
            var room = ui.rS_;
            if (!room || !Solo(room.mS_) || !ui.IsMenuOpen()) return;
            foreach (var command in Mods.Actions)
                Plugin.Panel.Add(command.Key, () => command.Value(room.myID));
            foreach (var v in Mods.Variants)
            {
                if (v.Kind == Kind.Room && v.BaseType == room.typ &&
                    Mods.Assigned(Kind.Room, room.myID) != v)
                    Plugin.Panel.Add(Label(v), () => Upgrade(room, v, room.myID, room.typ));
                if (v.Kind == Kind.Desk)
                {
                    var desk = room.listInventar.FirstOrDefault(d => d && d.isArbeitsplatz &&
                        (v.BaseType == -1 || v.BaseType == d.typ) &&
                        Mods.Assigned(Kind.Desk, d.myID) != v);
                    if (desk) Plugin.Panel.Add(Label(v), () =>
                    {
                        if (desk && desk.myRoomID == room.myID)
                            if (Upgrade(room, v, desk.myID, desk.typ)) DeskVisual.Apply(desk, v);
                    });
                }
            }
            Plugin.Panel.Show(ui, () => ui && ui.isActiveAndEnabled && room && ui.IsMenuOpen());
        });
    }

    static string Label(Variant v) => v.Name + "  $" + v.Price.ToString("N0");

    static bool Upgrade(roomScript room, Variant v, int id, int type)
    {
        var main = room.mS_;
        if (!Solo(main)) return false;
        return Mods.Convert(v.Id, id, type, cost =>
        {
            if (main.NotEnoughMoney(cost)) return false;
            main.Pay(cost, v.Kind == Kind.Room ? 0 : 1);
            return true;
        });
    }

    public static void Build(Menu_BuildRoom __instance, mainScript ___mS_)
    {
        Reset();
        var menu = __instance;
        if (!Solo(___mS_)) return;
        building = menu;
        Mods.Try(() =>
        {
            foreach (var v in Mods.Variants.Where(x => x.Kind == Kind.Room && x.BaseType == menu.roomTyp))
                Plugin.Panel.Add(Label(v), () => blueprint = v);
            Plugin.Panel.Show(menu, () => menu && menu.isActiveAndEnabled);
        });
    }

    public static void Cancel(Menu_BuildRoom __instance)
    {
        if (building == __instance) Reset();
    }

    public static void Price(Menu_BuildRoom __instance, ref int __result)
    {
        if (blueprint != null && building == __instance && blueprint.BaseType == __instance.roomTyp)
            __result = (int)Math.Min(int.MaxValue, (long)__result + blueprint.Price);
    }

    public static void Capture(buildRoomScript __instance, out int[] __state)
    {
        __state = null;
        if (blueprint == null || !building) return;
        var tiles = __instance.mapOld;
        for (int x = 0; x < tiles.GetLength(0); x++)
        for (int y = 0; y < tiles.GetLength(1); y++)
            if (tiles[x, y] != 0)
            {
                __state = new[] { x, y };
                return;
            }
    }

    public static void Created(int[] __state, mapScript ___mapScript_, int __0)
    {
        var v = blueprint;
        if (v == null || __state == null || v.BaseType != __0) return;
        Reset();
        Mods.Try(() =>
        {
            var r = ___mapScript_.mapRoomScript[__state[0], __state[1]];
            if (!r || r.typ != __0 || !Solo(r.mS_)) return;
            Mods.Convert(v.Id, r.myID, r.typ, _ => true);
            r.myName = v.Name;
        });
    }
    public static void Buy(Item_InventarKaufen __instance)
    {
        var ui = __instance;
        Mods.Try(() =>
        {
            var m = ui.mS_;
            if (!Solo(m) || !m.pickedObject || ui.uiObjects[1].activeSelf ||
                ui.autoInventar_.autoBuildEnabled) return;
            var desk = m.pickedObject.GetComponent<objectScript>();
            if (!desk || desk.typ != ui.typ || !desk.isArbeitsplatz) return;
            Reset();
            foreach (var v in Mods.Variants.Where(x => x.Kind == Kind.Desk &&
                (x.BaseType == -1 || x.BaseType == desk.typ)))
                Plugin.Panel.Add(Label(v), () =>
                {
                    Preview(desk, v);
                });
            Plugin.Panel.Show(ui, () => m && desk && m.pickedObject == desk.gameObject);
        });
    }

    internal static void Preview(objectScript desk, Variant v)
    {
        if (!desk || desk.gekauft || !Solo(desk.mS_)) return;
        int original = desk.preis - (pending == desk ? furniture.Price : 0);
        var price = checked(original + v.Price);
        if (desk.mS_.NotEnoughMoney(price)) return;
        DeskVisual.Apply(desk, v);
        pending = desk;
        furniture = v;
        desk.preis = price;
    }

    public static void DeskStarted(objectScript __instance)
    {
        if (__instance.isArbeitsplatz && __instance.gekauft && Solo(__instance.mS_))
            Mods.Try(() => DeskVisual.Apply(__instance, Mods.Assigned(Kind.Desk, __instance.myID)));
    }

    public static void Placed(objectScript __instance)
    {
        if (!pending || pending != __instance || !pending.gekauft) return;
        var variant = furniture;
        Reset();
        if (Solo(__instance.mS_))
            Mods.Try(() =>
            {
                Mods.Convert(variant.Id, __instance.myID, __instance.typ, _ => true);
                DeskVisual.Apply(__instance, Mods.Assigned(Kind.Desk, __instance.myID));
            });
    }
}
