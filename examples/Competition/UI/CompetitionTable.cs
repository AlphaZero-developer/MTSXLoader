using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Competition;

internal sealed partial class CompetitionPanel
{
    static readonly int[] widths={222,175,88,84,89,116,100,128};
    void Show(int id)
    {
        Close();
        tab.SetActive(false);
        if (selection!=id) { sort=id<0?5:7; reverse=false; }
        selection=id;
        engine.ById.TryGetValue(id,out var focus);
        var shade=Box(canvas,"Competition.Screen",0,0,0,0,new Color(0,0,0,.62f));
        screen=shade.gameObject;
        shade.anchorMin=Vector2.zero; shade.anchorMax=Vector2.one;
        shade.offsetMin=shade.offsetMax=Vector2.zero;
        panel=Box(shade,"Market",0,0,1040,606,Paper);
        panel.anchorMin=panel.anchorMax=panel.pivot=new Vector2(.5f,.5f);
        panel.localScale=Vector3.one*Mathf.Min(1,canvas.rect.width/1060,canvas.rect.height/630);
        if (frame) Apply(panel.GetComponent<Image>(),frame);
        var titleBar=Box(panel,"Title",8,8,1024,48,Ink);
        if (header) Apply(titleBar.GetComponent<Image>(),header);
        string title=focus==null ? T("Рынок платных игр","Paid games market") : focus.Game.Name;
        if (config.ShadowMode) title+=T("  /  Прогноз","  /  Forecast");
        Label(panel,title,28,8,540,48,24,Color.white).fontStyle=FontStyle.Bold;
        ButtonAt(panel,T("Жанры и студии","Genres & studios"),567,12,190,39,()=>Show(-2));
        ButtonAt(panel,T("Весь рынок","All games"),765,12,189,39,()=>Show(-1));
        ButtonAt(panel,"X",972,12,44,39,Close);
        var data=new List<Rival>();
        long total=0;
        foreach (var e in engine.Rows) total+=e.Actual.Copies;
        if (focus==null)
        {
            foreach (var e in engine.Rows)
                data.Add(new Rival(e,e.Net,total>0?(double)e.Actual.Copies/total:0));
        }
        else data=engine.Rivals(focus);
        if (id==-2) { Breakdown(total); return; }
        data.Sort(Compare);
        Summary(focus,total,data);
        var heads=new[]{T("Название","Title"),T("Студия","Studio"),T("Оценка","Rating"),
            T("Цена","Price"),T("Недель","Weeks"),focus==null?T("Доля","Share"):
            T("ЦА донора","Overlap"),T("Сила","Strength"),T("Δ спроса","Demand Δ")};
        int x=18;
        for(int i=0;i<8;i++)
        {
            int column=i;
            ButtonAt(panel,heads[i]+(i==sort?(reverse?" +":" -"):""),x,157,widths[i]-1,37,()=>
            {
                reverse=sort==column && !reverse;
                sort=column; Show(id);
            });
            x+=widths[i];
        }
        var view=Box(panel,"Viewport",18,195,1002,390,Color.white);
        view.gameObject.AddComponent<RectMask2D>();
        scroll=Box(view,"Rows",0,0,1002,Math.Max(data.Count*48,390),Clear);
        var sc=view.gameObject.AddComponent<ScrollRect>();
        sc.horizontal=false; sc.viewport=view; sc.content=scroll;
        sc.movementType=ScrollRect.MovementType.Clamped; sc.scrollSensitivity=40;
        if(data.Count==0) Label(scroll,T("Нет прямых конкурентов","No direct competitors"),
            20,0,940,70,19,Ink);
        for(int i=0;i<data.Count;i++) Row(data[i],focus,i);
    }
    int Compare(Rival a,Rival b)
    {
        ref readonly var x=ref a.Other.Game;
        ref readonly var y=ref b.Other.Game;
        int n=sort switch
        {
            0 => string.CompareOrdinal(x.Name,y.Name),
            1 => string.CompareOrdinal(x.Studio,y.Studio),
            2 => y.Rating.CompareTo(x.Rating),
            3 => CompetitiveStrength.Price(y).CompareTo(CompetitiveStrength.Price(x)),
            4 => y.Age.CompareTo(x.Age),
            5 => b.Overlap.CompareTo(a.Overlap),
            6 => b.Other.Strength.CompareTo(a.Other.Strength),
            _ => Math.Abs(b.Flow).CompareTo(Math.Abs(a.Flow))
        };
        if (n==0) return x.Id.CompareTo(y.Id);
        return reverse?-n:n;
    }

    void Row(Rival r,Entry focus,int i)
    {
        var e=r.Other;
        var g=e.Game;
        var line=Box(scroll,"Game "+g.Id,0,48*i,1002,48,i%2==0?Color.white:Paper);
        var open=line.gameObject.AddComponent<Button>();
        open.targetGraphic=line.GetComponent<Image>();
        open.onClick.AddListener(()=>Show(g.Id));
        string name=focus==null ? $"{e.Rank} ({e.Movement:+0;-0;0})  {g.Name}" : g.Name;
        var cells=new[]{name,g.Studio,g.Rating+"%",CompetitiveStrength.Price(g)+" USD",
            (g.Age+1).ToString(),r.Overlap.ToString("P1"),(e.Strength*100).ToString("F1"),
            r.Flow.ToString("+0.0;-0.0;0")};
        int x=0;
        for(int j=0;j<8;j++)
        {
            Color color=j==7 && r.Flow!=0 ? (r.Flow>0 ? new Color32(0,110,66,255) :
                new Color32(175,47,43,255)) : Ink;
            Label(line,cells[j],x+6,0,widths[j]-12,48,17,color,
                j<2?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter);
            x+=widths[j];
        }
    }

    void Summary(Entry e,long copies,List<Rival> data)
    {
        string one,two,three;
        if(e==null)
        {
            var genres=new Dictionary<int,int>();
            var leaders=new List<string>();
            int peak=-1,pressure=-1;
            foreach(var row in engine.Rows)
            {
                int g=row.Game.Genre;
                if(!genres.ContainsKey(g) && leaders.Count<3)
                    leaders.Add(Genre(g)+" / "+row.Game.Name);
                genres.TryGetValue(g,out int n);
                genres[g]=n+row.GenreLinks;
                if(genres[g]>pressure){peak=g;pressure=genres[g];}
            }
            one=T("Игры","Games")+"  "+data.Count+T("     Продано","     Copies")+"  "+copies;
            two=T("Лидеры жанров: ","Genre leaders: ")+string.Join("    ",leaders);
            three=T("Больше всего пересечений: ","Most overlaps: ")+
                (peak<0?"":Genre(peak))+"    •    "+
                T("Позиции по копиям за неделю","Ranks by weekly copies");
        }
        else
        {
            one=T("Сила","Strength")+$"  {100*e.Strength:F1}     "+T("Соперники","Rivals")+
                $"  {e.Count}     "+T("Базовый спрос","Base demand")+$"  {e.Game.Base:F1}     "+
                T("Приток","In")+$"  {e.Gain:F1}     "+T("Потери","Out")+$"  {e.Loss:F1}     "+
                T("Баланс","Net")+$"  {e.Net:+0.0;-0.0;0}";
            two=T("Цена","Price")+$"  {CompetitiveStrength.Price(e.Game)} USD    "+
                T("Оценка","Rating")+$"  {e.Game.Rating}%    "+T("Отзывы","Reviews")+
                $"  {e.User:P1}    "+T("Макс. пересечение","Peak overlap")+$"  {e.MaxOverlap:P1}    "+
                T("Насыщение","Saturation")+$"  {e.EffectivePressure:P1}";
            three=data.Count==0?"":Reasons(e,data[0].Other);
        }
        Label(panel,one,20,58,1000,34,21,Ink);
        Label(panel,two,20,93,1000,28,17,Ink);
        Label(panel,three,20,121,1000,28,16,Blue);
    }
    string Reasons(Entry a,Entry b)
    {
        var labels=new List<string>();
        void Factor(string text,double delta)
        {
            if (Math.Abs(delta)>.001) labels.Add((delta>0?"+ ":"− ")+text);
        }
        Factor(T("оценка","rating"),a.Game.Rating-b.Game.Rating);
        Factor(T("цена","price"),CompetitiveStrength.Price(b.Game)-CompetitiveStrength.Price(a.Game));
        Factor(T("отзывы","reviews"),a.User-b.User);
        Factor(T("новизна","freshness"),b.Game.Age-a.Game.Age);
        Factor("IP",a.Game.Fame-b.Game.Fame);
        Factor(T("хайп","hype"),a.Game.Hype-b.Game.Hype);
        return T("В сравнении с ","Compared with ")+b.Game.Name+"     "+string.Join("    ",labels);
    }
}
