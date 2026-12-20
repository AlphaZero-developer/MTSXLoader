using UnityEngine.SceneManagement;
using Mgs.ModApi;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PerkFilter;

public sealed class PerkFilterMod : Mod
{
    public override string Id => "mgs.perk-filter";
    System.Action<string> log;
    MarketFilters filters;

    public override void Load(Context context)
    {
        log = context.Log;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Attach();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

    // Multiplayer sessions do not emit the solo NewGame and Loaded signals.
    void Attach()
    {
        if (filters) return;
        var menu = Object.FindObjectOfType<Menu_Arbeitsmarkt>(true);
        if (!menu) return;
        filters = menu.gameObject.AddComponent<MarketFilters>();
        filters.Log = log;
    }

    public override void Unload()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (filters)
        {
            filters.Restore();
            Object.Destroy(filters);
        }
        filters = null;
        log = null;
    }
}
