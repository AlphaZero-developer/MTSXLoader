using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace Competition;

internal sealed partial class CompetitionPanel : MonoBehaviour
{
    static readonly FieldInfo gameField = typeof(Menu_Game_Umsatz).GetField("gS_",
        BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);
    mainScript world;
    GUI_Main gui;
    Menu_Review review;
    Menu_Game_Umsatz income;
    Menu_Statistics_WochenCharts charts;
    CompetitionEngine engine;
    CompetitionConfig config;
    RectTransform canvas, panel, scroll;
    GameObject tab, screen;
    Font font;
    bool ru, reverse;
    int sort, selection=-1;
    float next;
    static readonly Color Ink = new Color32(38,57,79,255);
    static readonly Color Paper = new Color32(240,245,249,255);
    static readonly Color Blue = new Color32(34,98,150,255);
    static readonly Color Clear = new Color(0,0,0,0);

    internal void Setup(CompetitionEngine e,CompetitionConfig c) { engine=e; config=c; }
    internal void ResetWorld()
    {
        Close();
        if (tab) Destroy(tab);
        tab=null; world=null; gui=null; charts=null; review=null; income=null;
    }
    void OnDestroy() => ResetWorld();
    string T(string russian,string english) => ru ? russian : english;
    bool FindWorld()
    {
        world=FindObjectOfType<mainScript>();
        if (!world || !world.officeLoaded || world.multiplayer) return false;
        gui=world.guiMain_;
        if (!gui || !gui.uiObjects[6]) return false;
        var sample=gui.uiObjects[6].GetComponent<Text>();
        canvas=(RectTransform)sample.GetComponentInParent<Canvas>().rootCanvas.transform;
        font=sample.font;
        ru=world.settings_.language==9 || (world.settings_.language==0 &&
            world.tS_ && world.tS_.country_EN?.Length>0 && world.tS_.country_EN[0]?.Trim()=="США");
        review=gui.uiObjects[46].GetComponent<Menu_Review>();
        income=gui.uiObjects[91].GetComponent<Menu_Game_Umsatz>();
        foreach (var o in gui.uiObjects)
            if (o && (charts=o.GetComponent<Menu_Statistics_WochenCharts>())) break;
        FindStyle();
        tab=ButtonAt(canvas,T("Конкуренция","Competition"),18,18,184,39,Open);
        tab.name="Competition.Tab";
        tab.SetActive(false);
        return true;
    }

    void LateUpdate()
    {
        if (Time.unscaledTime<next) return;
        next=Time.unscaledTime+.15f;
        if (engine==null || engine.Rows.Count==0)
        {
            if (tab && tab.activeSelf) tab.SetActive(false);
            if (screen) Close();
            return;
        }
        if ((!tab || !world) && !FindWorld()) return;
        bool active=!world.multiplayer && world.officeLoaded &&
            ((review && review.isActiveAndEnabled) || (income && income.isActiveAndEnabled) ||
             (charts && charts.isActiveAndEnabled));
        if (!active && screen) Close();
        if (active && !screen)
        {
            var rect=(RectTransform)tab.transform;
            bool card=review && review.isActiveAndEnabled && frame;
            var target=card ? frame.rectTransform : canvas;
            if(rect.parent!=target) rect.SetParent(target,false);
            rect.SetAsLastSibling();
            rect.anchorMin=rect.anchorMax=card ? Vector2.zero : new Vector2(0,1);
            rect.anchoredPosition=card ? new Vector2(25,57) : new Vector2(18,-18);
        }
        if (tab.activeSelf!=(active && !screen)) tab.SetActive(active && !screen);
    }
    void Open()
    {
        gameScript g=review && review.isActiveAndEnabled ? review.game_ :
            income && income.isActiveAndEnabled ? gameField?.GetValue(income) as gameScript : null;
        Show(g ? g.myID : -1);
    }
    internal void Refresh()
    {
        if (screen) Show(selection);
        if (!world && config.ShowCompetitionNotifications) FindWorld();
        if (!config.ShowCompetitionNotifications || config.ShadowMode || !world ||
            !world.officeLoaded || world.multiplayer) return;
        foreach (var e in engine.Rows)
            if (e.Game.Local && e.Game.Age==0 && e.Count>0)
            {
                gui.CreateTopNewsInfo(e.Game.Name+T(" · Конкуренты: "," · Rivals: ")+e.Count);
                break;
            }
    }
    string Genre(int id) => System.Text.RegularExpressions.Regex.Replace(
        world.genres_.GetName(id),"<[^>]*>","");

    void Close()
    {
        if (screen) { screen.SetActive(false); Destroy(screen); }
        screen=null;
    }

    RectTransform Box(Transform root,string name,float x,float y,float width,float height,Color color)
    {
        var o=new GameObject(name,typeof(RectTransform));
        o.layer=root.gameObject.layer;
        var r=(RectTransform)o.transform;
        r.SetParent(root,false);
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);
        r.anchoredPosition=new Vector2(x,-y);
        r.sizeDelta=new Vector2(width,height);
        if (color.a>0) o.AddComponent<Image>().color=color;
        return r;
    }

    Text Label(Transform root,string text,float x,float y,float width,float height,
        int size,Color color,TextAnchor align=TextAnchor.MiddleLeft)
    {
        var t=Box(root,"Text",x,y,width,height,Clear).gameObject.AddComponent<Text>();
        t.font=font; t.fontSize=size; t.color=color; t.alignment=align;
        t.supportRichText=false; t.raycastTarget=false; t.text=text;
        t.resizeTextForBestFit=true; t.resizeTextMinSize=11; t.resizeTextMaxSize=size;
        return t;
    }

    GameObject ButtonAt(Transform root,string text,float x,float y,float w,float h,
        Action click)
    {
        var r=Box(root,text,x,y,w,h,Blue);
        if (header) Apply(r.GetComponent<Image>(),header);
        var button=r.gameObject.AddComponent<Button>();
        button.targetGraphic=r.GetComponent<Image>();
        button.onClick.AddListener(()=>click());
        Label(r,text,4,0,w-8,h,17,Color.white,TextAnchor.MiddleCenter);
        return r.gameObject;
    }
}
