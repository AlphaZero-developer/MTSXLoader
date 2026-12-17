using Mgs.ModApi;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Currencies;

public sealed class CurrenciesMod : Mod
{
    public override string Id => "mgs.currencies";
    public static bool Active { get; private set; }
    CurrencyBar bar;
    Context host;

    public override void Load(Context context)
    {
        Active = true;
        host = context;
        SceneManager.sceneLoaded += Attach;
        Attach(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void Attach(Scene scene, LoadSceneMode mode)
    {
        var main = Object.FindObjectOfType<mainScript>();
        if (!main || main.gameObject.scene != scene || main.GetComponent<CurrencyBar>()) return;
        bar = main.gameObject.AddComponent<CurrencyBar>();
        bar.Log = host.Log;
    }

    public override void Unload()
    {
        SceneManager.sceneLoaded -= Attach;
        if (bar)
        {
            bar.enabled = false;
            Object.Destroy(bar);
        }
        Active = false;
        host = null;
    }
}
