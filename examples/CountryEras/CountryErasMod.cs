using Mgs.ModApi;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CountryEras;

public sealed class CountryErasMod : Mod
{
    public override string Id => "mgs.country-eras";
    /// <summary>True after this mod has completed loading and until unload.</summary>
    public static bool Active { get; private set; }
    CountryCalendar calendar;
    Context context;

    public override void Load(Context context)
    {
        this.context = context;
        SceneManager.sceneLoaded += Attach;
        context.OnEvent = notice =>
        {
            if (calendar && (notice.Signal == Signal.Loaded || notice.Signal == Signal.NewGame))
                calendar.Invalidate();
        };
        Attach(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        Active = true;
    }

    void Attach(Scene scene, LoadSceneMode mode)
    {
        var main = Object.FindObjectOfType<mainScript>();
        if (!main || main.gameObject.scene != scene || main.GetComponent<CountryCalendar>()) return;
        calendar = main.gameObject.AddComponent<CountryCalendar>();
        calendar.Log = context.Log;
    }

    public override void Unload()
    {
        Active = false;
        SceneManager.sceneLoaded -= Attach;
        if (context != null) context.OnEvent = null;
        if (calendar)
        {
            calendar.enabled = false;
            Object.Destroy(calendar);
        }
    }
}
