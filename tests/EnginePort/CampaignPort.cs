using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

internal sealed partial class CampaignChecks
{
    partial void InspectFrames(GUI_Main gui, ref IEnumerator frames) => frames = CheckPort(gui);

    IEnumerator CheckPort(GUI_Main gui)
    {
        var main = Object.FindObjectOfType<mainScript>();
        var data = Object.FindObjectOfType<engineFeatures>();
        var menu = Object.FindObjectOfType<Menu_Dev_Engine>(true);
        var platforms = Object.FindObjectsOfType<platformScript>()
            .Where(p => p.tech >= 1 && p.name == "PLATFORM_" + p.myID).Take(2).ToArray();
        Check(platforms.Length == 2, "platforms");
        var room = new GameObject("Port test").AddComponent<roomScript>();
        room.enabled = false;
        room.myID = main.GetNewID();
        room.name = "Room_" + room.myID;
        var engine = data.CreateEngine();
        engine.myID = main.GetNewID();
        engine.ownerID = main.myID;
        engine.myName = "Test Engine";
        engine.spezialgenre = 0;
        engine.spezialplatform = platforms[0].myID;
        engine.features = new bool[data.engineFeatures_TYP.Length];
        engine.features[0] = true;
        engine.featuresInDev = new bool[engine.features.Length];
        engine.Init();
        main.FindEngines();
        menu.gameObject.SetActive(true);
        menu.InitUpdateEngine(room, engine);
        yield return null;
        var ok = menu.GetComponentsInChildren<Button>(true).Single(button =>
            Enumerable.Range(0, button.onClick.GetPersistentEventCount()).Any(i =>
                button.onClick.GetPersistentMethodName(i) == "BUTTON_OK" &&
                button.onClick.GetPersistentTarget(i) == menu));
        var balance = main.money;
        Check(menu.preis == 0 && !menu.features.Any(f => f), "no new features");
        ok.onClick.Invoke();
        Check(!engine.updating && menu.isActiveAndEnabled, "unchanged blocked");
        if (gui.uiObjects[40].activeSelf)
            gui.uiObjects[40].GetComponent<Menu_Messagebox>().BUTTON_Yes();
        menu.SetSpezialplatform(platforms[1].myID);
        yield return null;
        Check(menu.spezialplatform == platforms[1].myID, "new platform selected");
        ok.onClick.Invoke();
        Check(engine.updating && !menu.isActiveAndEnabled, "port started");
        Check(main.money == balance && engine.devPoints > 0 && engine.GetProzent() == 0,
            "price and progress");
        var task = Object.FindObjectsOfType<taskEngine>().Single(t => t.myID == room.taskID);
        task.Work(engine.devPoints);
        Check(!engine.updating && engine.spezialplatform == platforms[1].myID &&
            engine.features[0] && engine.features.Count(f => f) == 1, "port complete");
        if (stage != "create")
        {
            yield return null;
            menu.gameObject.SetActive(true);
            menu.InitUpdateEngine(room, engine);
            int destination = stage == "reload" ? platforms[0].myID : platforms[1].myID;
            menu.SetSpezialplatform(destination);
            int feature = Enumerable.Range(1, engine.features.Length - 1).First(i =>
                !menu.featuresLock[i] && data.engineFeatures_TECH[i] <= 1 &&
                data.GetDevCostsForEngine(i) > 0);
            menu.SetFeature(feature, true);
            int cost = menu.preis;
            ok.onClick.Invoke();
            Check(engine.updating && engine.featuresInDev[feature] && cost > 0 &&
                main.money == balance - cost, "normal feature cost");
            task = Object.FindObjectsOfType<taskEngine>().Single(t => t.myID == room.taskID);
            task.Work(engine.devPoints);
            Check(engine.features[feature] && engine.spezialplatform == destination,
                "normal feature complete");
            main.money = balance;
        }
        Object.Destroy(room.gameObject);
        Object.Destroy(engine.gameObject);
        yield return null;
        main.FindEngines();
    }
}
