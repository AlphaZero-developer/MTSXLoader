using System.IO;
using Mgs.ModApi;
using UnityEngine;

namespace Mgs.Host;

public sealed partial class Plugin
{
    static partial void ResetAddonOrders();
    static partial void AddonState(mainScript main, string file, bool save);
    public static void Paid(mainScript __instance, long __0, int __1) =>
        Record(__instance, false, __0, __1);

    public static void Earned(mainScript __instance, long __0, int __1) =>
        Record(__instance, true, __0, __1);

    static void Record(mainScript main, bool income, long amount, int code)
    {
        if (Solo(main) && Mods.Company is Company company && company.Owns(main))
            Mods.ReportTransaction(new Transaction(income, code, amount, main.money));
    }

    internal static void ApplyContent(mainScript main)
    {
        if (!Solo(main) || !main.tS_ || !main.genres_) return;
        var text = main.tS_;
        Mods.Try(() => Mods.MergeGames(ref text.npcGames, ref text.npcGameNameInUse,
            main.genres_.genres_LEVEL?.Length ?? 0));
    }

    public static void New(mainScript __instance)
    {
        ResetAddonOrders();
        Selection.Reset();
        Mods.Company = Solo(__instance) ? new Company(__instance) : null;
        if (Solo(__instance)) Mods.Start();
        ApplyContent(__instance);
    }

    static string FileFor(mainScript main, int slot) =>
        Path.Combine(Application.persistentDataPath, main.GetSavegameTitle() + slot + ".sav");

    public static void Save(mainScript ___mS_, int __0)
    {
        if (___mS_ && !___mS_.multiplayer) AddonState(___mS_, FileFor(___mS_, __0), true);
        if (Solo(___mS_)) Mods.Try(() => Mods.Save(FileFor(___mS_, __0), __0));
    }

    public static void Load(mainScript ___mS_, int __0)
    {
        ResetAddonOrders();
        Selection.Reset();
        if (___mS_ && !___mS_.multiplayer) AddonState(___mS_, FileFor(___mS_, __0), false);
        Mods.Company = Solo(___mS_) ? new Company(___mS_) : null;
        if (Solo(___mS_) && Mods.Try(() => Mods.Load(FileFor(___mS_, __0), __0)))
            ApplyContent(___mS_);
    }

    public static void Release(gameScript __instance)
    {
        if (Solo(__instance.mS_) && __instance.isOnMarket)
            Mods.Publish(new Release(__instance.myID, __instance.myName, __instance.developerID,
                __instance.publisherID, __instance.maingenre, __instance.gameMainTheme,
                __instance.gameSize, __instance.reviewTotal));
    }

    public static void WorkSpeed(characterScript __instance, ref float __result)
    {
        if (!Solo(__instance.mS_)) return;
        var w = new Work(__instance.myID, __instance.roomID,
            __instance.objectUsingID, __instance.s_motivation);
        __result = Mods.Speed(w, __result);
    }

    public static void Genre(publisherScript __instance, gameScript __0)
    {
        var npc = __instance;
        var game = __0;
        if (!npc || !game || !Solo(npc.mS_) || npc.isPlayer || npc.ownerID != -1 ||
            npc.myID == npc.mS_.myID || !npc.developer || !npc.genres_) return;
        if (Mods.Agents != null && AgentFor(npc, game) == null) return;
        var g = npc.genres_;
        var market = new GenreMarket(g.genres_UNLOCK, g.genres_BELIEBTHEIT, g.genres_MARKT);
        int original = game.maingenre;
        int next = Mods.PickGenre(Company.Read(npc), market, original);
        if (next == original) return;
        if (game.subgenre == next) game.subgenre = original;
        game.maingenre = next;
    }

    public static void Weeks(publisherScript __instance, int __0)
    {
        if (__0 != 0 || !Solo(__instance.mS_)) return;
        int n = __instance.isPlayer ? Mods.Schedule(__instance.myID, __instance.newGameInWeeks)
            : Mods.Plan(Company.Read(__instance));
        __instance.newGameInWeeks = __instance.newGameInWeeksORG = n;
    }
}
