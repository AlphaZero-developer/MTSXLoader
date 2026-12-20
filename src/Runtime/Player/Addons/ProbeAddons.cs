using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Mgs.Host;

public sealed partial class ModTest : ModuleProbe
{
    public override void Run()
    {
        var picker = Resources.FindObjectsOfTypeAll<Menu_Dev_AddonSelectGame>().First();
        var menu = Resources.FindObjectsOfTypeAll<Menu_Dev_AddonDo>().First();
        typeof(Menu_Dev_AddonSelectGame).GetMethod("FindScripts", Flags).Invoke(picker,null);
        typeof(Menu_Dev_AddonDo).GetMethod("FindScripts", Flags).Invoke(menu,null);
        var main = (mainScript)typeof(Menu_Dev_AddonDo).GetField("mS_", Flags).GetValue(menu);
        var holder = new GameObject("Test addon studio");
        holder.SetActive(false);
        var room = holder.AddComponent<roomScript>();
        picker.Init(room);
        picker.Init(room);
        Check(picker.GetComponentsInChildren<AddonControls>(true).Length == 1, "ADDON reopen");
        var c = AddonQueue.Current;
        Check(c && !c.Auto.isOn && !c.Count.interactable, "ADDON default off");
        c.Auto.isOn = true;
        c.Count.text = "3";
        Check(c.Total == 3 && c.Count.interactable, "ADDON total");
        RenderAddons(c);
        var db = (games)typeof(Menu_Dev_AddonDo).GetField("games_", Flags).GetValue(menu);
        var game = db.CreateNewGame(false,true);
        var tech = holder.AddComponent<engineFeatures>();
        tech.engineFeatures_RES_POINTS = new[] {10000};
        typeof(gameScript).GetField("eF_", Flags).SetValue(game,tech);
        game.gameEngineFeature = new[] {0,0,0,0};
        game.engineFeature_DevDone = new[] {true,true,true,true};
        game.gamePlatform = new[] {-1,-1,-1,-1};
        game.myID = 4321;
        game.typ_standard = game.isOnMarket = true;
        game.inDevelopment = false;
        game.ownerID = game.developerID = main.myID;
        game.gameMainTheme = 0;
        game.mainIP = -1;
        game.gameTyp = 0;
        game.gameSize = 1;
        game.gameLanguage[0] = true;
        game.costs_entwicklung = 100000;
        main.money = 5000000;
        main.gameSpeed = 1;
        typeof(mainScript).GetField("pauseGame", Flags).SetValue(main, false);
        menu.gS_ = game;
        var type = typeof(Menu_Dev_AddonDo);
        type.GetField("rS_", Flags).SetValue(menu,room);
        var content = new bool[8];
        content[0] = true;
        type.GetField("buttonAdds", Flags).SetValue(menu,content);
        type.GetField("sprachen", Flags).SetValue(menu,game.gameLanguage.ToArray());
        menu.g_GameGameplayFeatures = game.gameGameplayFeatures.ToArray();
        menu.g_GameSubTheme = -1;
        menu.g_GameAP_Gameplay = menu.g_GameAP_Grafik = menu.g_GameAP_Sound = menu.g_GameAP_Technik = 5;
        for(int i=42;i<=45;i++) menu.uiObjects[i].GetComponent<Slider>().SetValueWithoutNotify(5);
        var input = menu.uiObjects[12].GetComponent<InputField>();
        input.SetTextWithoutNotify("Expansion 1");
        menu.BUTTON_Start();
        gameScript Find(int i) => Resources.FindObjectsOfTypeAll<gameScript>()
            .First(g => g.originalGameID == game.myID && g.GetNameSimple() == "Expansion " + i);
        Check(AddonQueue.Remaining(room) == 2, "ADDON native first creation");
        var first = Find(1);
        Check(first.devPointsStart_Gesamt > 0, "ADDON planned development work");
        first.isOnMarket = true;
        AddonQueue.Tick(10);
        Check(AddonQueue.Remaining(room) == 2, "ADDON busy room");
        room.taskID = -1;
        input.SetTextWithoutNotify("Other");
        main.sandbox_unlimitedMoney = false;
        main.money = 0;
        AddonQueue.Tick(12);
        Write($"ADDON balance={main.money} task={room.taskID} cost={first.costs_entwicklung}");
        Check(room.taskID == -1 && main.money == 0, "ADDON insufficient funds");
        main.money = 1000000;
        AddonQueue.Tick(14);
        var second = Find(2);
        Check(room.taskID != -1 && AddonQueue.Remaining(room) == 1, "ADDON automatic second");
        Check(second.costs_entwicklung == first.costs_entwicklung && input.text == "Other" &&
            second.devPointsStart_Gesamt == first.devPointsStart_Gesamt, "ADDON template");
        room.taskID = -1;
        AddonQueue.Tick(16);
        Check(room.taskID == -1, "ADDON awaiting release");
        second.isOnMarket = true;
        AddonQueue.Tick(18);
        Check(Find(3) && AddonQueue.Remaining(room) == 0 &&
            main.money == 1000000 - 2 * first.costs_entwicklung, "ADDON stop at three");
        picker.Init(room);
        Check(!c.Auto.isOn && !c.Count.interactable, "ADDON finished queue resets");
        c.Auto.isOn = true;
        c.Count.text = "4";
        Plugin.AddonStarted(menu, Find(3));
        Check(AddonQueue.Remaining(room) == 3, "ADDON new queue");
        picker.Init(room);
        c.Auto.isOn = false;
        Check(AddonQueue.Remaining(room) == 0, "ADDON cancel");
        picker.Init(room);
        c.Auto.isOn = true;
        var third = Find(3);
        third.ownerID = main.myID + 1;
        Plugin.AddonStarted(menu, third);
        Check(AddonQueue.Remaining(room) == 0, "ADDON reject foreign addon");
        third.ownerID = main.myID;
        picker.Init(room);
        c.Auto.isOn = true;
        Plugin.AddonStarted(menu, third);
        Check(AddonQueue.Remaining(room) == 2, "ADDON local queue");
        third.ownerID = main.myID + 1;
        AddonQueue.Tick(20);
        Check(AddonQueue.Remaining(room) == 0, "ADDON stop on owner change");
        AddonQueue.Clear();
    }
}
