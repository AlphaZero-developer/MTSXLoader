using Mgs.ModApi;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BetterSpeed;

public sealed class BetterSpeedMod : Mod
{
    public override string Id => "mgs.better-speed";
    public static bool Active { get; private set; }
    SpeedBar bar;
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
        if (!main || main.gameObject.scene != scene || main.GetComponent<SpeedBar>()) return;
        bar = main.gameObject.AddComponent<SpeedBar>();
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
