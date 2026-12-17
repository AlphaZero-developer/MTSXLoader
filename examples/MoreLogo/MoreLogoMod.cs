using System;
using System.Collections;
using Mgs.ModApi;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MoreLogo;

public sealed class MoreLogoMod : Mod
{
    public override string Id => "mgs.more-logo";
    public static bool Active { get; private set; }
    Context host;
    GUI_Main owner;
    Sprite[] original;
    Sprite[] extended;
    LogoSet icons;

    public override void Load(Context context)
    {
        if (host != null) return;
        if (typeof(GUI_Main).GetField("logoSprites")?.FieldType != typeof(Sprite[]) ||
            typeof(GUI_Main).GetMethod("GetCompanyLogo", new[] { typeof(int) })?.ReturnType
                != typeof(Sprite))
        {
            context.Log("Incompatible GUI_Main.logoSprites or GUI_Main.GetCompanyLogo(int).");
            return;
        }
        host = context;
        host.OnEvent = notice =>
        {
            if (notice.Signal == Signal.Loaded || notice.Signal == Signal.NewGame)
                Apply(Object.FindObjectOfType<GUI_Main>(true));
        };
        SceneManager.sceneLoaded += Attach;
        Attach(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void Attach(Scene scene, LoadSceneMode mode)
    {
        var main = Object.FindObjectOfType<mainScript>();
        if (main) main.StartCoroutine(AfterStart(host));
    }

    IEnumerator AfterStart(Context session)
    {
        // loadResources.Start replaces the entire array during scene startup.
        yield return null;
        if (host == session && host != null) Apply(Object.FindObjectOfType<GUI_Main>(true));
    }

    void Apply(GUI_Main gui)
    {
        if (!gui || gui.logoSprites == null || gui.logoSprites.Length == 0) return;
        if (gui == owner && gui.logoSprites == extended) return;
        var current = gui.logoSprites;
        if (current.Length != 273 && current.Length != 203)
        {
            host.Log($"Unexpected GUI_Main.logoSprites count {current.Length}, skipped More Logo.");
            return;
        }
        try
        {
            var combined = new Sprite[current.Length + LogoSet.Count];
            current.CopyTo(combined, 0);
            icons ??= new LogoSet();
            icons.CopyTo(combined, current.Length);
            Detach();
            owner = gui;
            original = current;
            gui.logoSprites = extended = combined;
            Active = true;
            host.Log($"Added {LogoSet.Count} logos, IDs {current.Length}..{combined.Length - 1}.");
        }
        catch (Exception ex)
        {
            host.Log("Logo registration failed: " + ex.Message);
        }
    }

    void Detach()
    {
        if (owner && owner.logoSprites == extended) owner.logoSprites = original;
        owner = null;
        original = extended = null;
        Active = false;
    }

    public override void Unload()
    {
        if (host == null) return;
        SceneManager.sceneLoaded -= Attach;
        host.OnEvent = null;
        host = null;
        Detach();
        icons?.Dispose();
        icons = null;
    }
}
