using System;
using System.Collections;
using System.Reflection;
using UnityEngine.UI;
using System.Linq;
using Mgs.ModApi;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class SpeedProbe : Mod
{
    public override string Id => "speed-probe";
    public override void Load(Context context)
    {
        if (!Application.isBatchMode) throw new InvalidOperationException();
        var go = new GameObject("Speed test");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<SpeedChecks>().Log = context.Log;
    }
}

internal sealed class SpeedChecks : MonoBehaviour
{
    internal Action<string> Log;
    IEnumerator Start()
    {
        SceneManager.LoadScene(2);
        yield return null;
        yield return null;
        var test = Run();
        try
        {
            while (true)
            {
                try { if (!test.MoveNext()) break; }
                catch (Exception ex) { Log("FAIL " + ex); yield break; }
                yield return test.Current;
            }
            Log("COMPLETE");
        }
        finally { Application.Quit(); }
    }

    IEnumerator Run()
    {
        var gui = FindObjectOfType<GUI_Main>(true);
        var main = FindObjectOfType<mainScript>();
        var parent = gui.uiObjects[205].transform.parent;
        var refresh = typeof(GUI_Main).GetMethod("UpdateGameSpeedButtons",
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        for(var p=parent; p; p=p.parent) p.gameObject.SetActive(true);
        gui.menuOpen = false;
        yield return null;
        yield return null;
        var clock = typeof(mainScript).GetMethod("UpdateTime",
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        var row = new[]{5,10,25}.Select(x=>parent.Find("BetterSpeed"+x)).ToArray();
        foreach(var factor in new[]{1,5,10,25,1})
        {
            if(factor==1) gui.uiObjects[204].GetComponent<Button>().onClick.Invoke();
            else parent.Find("BetterSpeed"+factor).GetComponent<Button>().onClick.Invoke();
            refresh.Invoke(gui, null);
            Log("requested " + factor + " actual " + main.GetGameSpeed());
            if(main.GetGameSpeed()!=factor) throw new Exception("Click");
            main.dayTimer=0;
            main.speedSetting=.01f;
            clock.Invoke(main,null);
            var rate=main.dayTimer/(Time.deltaTime*main.speedSetting);
            Log("clock "+rate);
            if(!(Mathf.Abs(rate-factor)<.001f)) throw new Exception("Clock");
            main.PauseGame(true);
            if(main.GetGameSpeed()!=0) throw new Exception("Pause");
            main.PauseGame(false);
            if(main.GetGameSpeed()!=factor) throw new Exception("Resume");
            yield return null;
            if (factor == 25) SpeedPreview.Render(parent);
            if (factor > 1 && gui.uiObjects[14].GetComponent<Image>().enabled)
                throw new Exception("Fast indicator");
            if (row.Any(x => !x.gameObject.activeInHierarchy)) throw new Exception("Hidden");
        }
        main.multiplayer = true;
        yield return null;
        if (row.Any(x => x.gameObject.activeSelf)) throw new Exception("Network controls");
        main.multiplayer = false;
        yield return null;
        if (row.Any(x => !x.gameObject.activeSelf)) throw new Exception("Restore");
        gui.uiObjects[205].GetComponent<Button>().onClick.Invoke();
        yield return null;
        if (main.GetGameSpeed() != 3 || !gui.uiObjects[14].GetComponent<Image>().enabled)
            throw new Exception("Stock fast speed");
    }
}
