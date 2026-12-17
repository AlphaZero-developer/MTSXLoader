using System;
using System.Reflection;
using Mgs.ModApi;

namespace MarketEvents;

public sealed class MarketEventsMod : Mod
{
    public override string Id => "mgs.market-events";
    public static bool Active { get; private set; }
    FieldInfo slot;
    Func<gameScript, float, float> callback;

    public override void Load(Context context)
    {
        if (callback != null) return;
        slot = typeof(gameScript).GetField("MgsWeeklyDemand", BindingFlags.Public | BindingFlags.Static);
        if (slot?.FieldType != typeof(Func<gameScript, float, float>))
        {
            context.Log("Missing gameScript.SellGame weekly demand hook. Run Install-MarketEvents.ps1.");
            return;
        }
        if (slot.GetValue(null) != null)
            throw new InvalidOperationException("Weekly demand hook is already in use");
        callback = new SalesPatch(context.Log).Adjust;
        slot.SetValue(null, callback);
        Active = true;
        context.Log("Weekly demand hook active");
    }

    public override void Unload()
    {
        if (callback != null && ReferenceEquals(slot.GetValue(null), callback))
            slot.SetValue(null, null);
        Active = false;
        callback = null;
        slot = null;
    }
}
