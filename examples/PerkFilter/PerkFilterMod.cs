using System;
using Mgs.ModApi;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PerkFilter;

public sealed class PerkFilterMod : Mod
{
    public override string Id => "mgs.perk-filter";
    Context host;
    MarketFilters filters;

    public override void Load(Context context)
    {
        host = context;
        context.OnEvent = notice =>
        {
            if (notice.Signal != Signal.NewGame && notice.Signal != Signal.Loaded) return;
            if (filters) return;
            var menu = Object.FindObjectOfType<Menu_Arbeitsmarkt>(true);
            if (!menu)
            {
                context.Log("Menu_Arbeitsmarkt unavailable");
                return;
            }
            filters = menu.gameObject.AddComponent<MarketFilters>();
            filters.Log = context.Log;
        };
    }

    public override void Unload()
    {
        if (host != null) host.OnEvent = null;
        if (filters)
        {
            filters.Restore();
            Object.Destroy(filters);
        }
        host = null;
    }
}
