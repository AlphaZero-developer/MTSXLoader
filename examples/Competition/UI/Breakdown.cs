using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Competition;

internal sealed partial class CompetitionPanel
{
    Image frame,header;
    void FindStyle()
    {
        frame=null; header=null;
        if(!review) return;
        foreach(var image in review.GetComponentsInChildren<Image>(true))
        {
            if(!image.sprite || image.type!=Image.Type.Sliced) continue;
            var size=image.rectTransform.rect.size;
            if(size.x<420 || size.x>900) continue;
            if(size.y>=500 && size.y<900 && !frame) frame=image;
            if(size.y>=36 && size.y<=68 && !header) header=image;
        }
    }
    static void Apply(Image target,Image source)
    {
        target.sprite=source.sprite;
        target.type=source.type;
        target.color=source.color;
    }

    sealed class Group
    {
        internal Entry Leader;
        internal int Rivals, Releases;
        internal long Sold;
        internal double Pressure, Net;
        internal string Name;
    }

    void Breakdown(long total)
    {
        var genres=new Dictionary<int,Group>();
        var studios=new Dictionary<int,Group>();
        foreach(var row in engine.Rows)
        {
            var g=row.Game;
            if(!genres.TryGetValue(g.Genre,out var group))
                genres[g.Genre]=group=new Group { Leader=row, Name=Genre(g.Genre) };
            group.Rivals+=row.GenreLinks;
            group.Releases++; group.Sold+=row.Actual.Copies;
            if(!g.Local) continue;
            foreach(var pair in engine.Rivals(row))
            {
                var other=pair.Other;
                if(other.Game.Developer==g.Developer) continue;
                if(!studios.TryGetValue(other.Game.Developer,out var rival))
                    studios[other.Game.Developer]=rival=new Group
                        { Leader=other, Name=other.Game.Studio };
                rival.Pressure+=Math.Abs(pair.Flow);
                rival.Net+=pair.Flow;
                rival.Rivals++;
            }
        }
        var sorted=new List<Group>(genres.Values);
        sorted.Sort((a,b)=>b.Rivals.CompareTo(a.Rivals));
        var companies=new List<Group>(studios.Values);
        companies.Sort((a,b)=>b.Pressure.CompareTo(a.Pressure));
        Label(panel,T("Жанры по числу пересечений","Genres by overlap count"),22,68,580,40,21,Ink);
        Label(panel,T("Соперники твоих игр","Your games’ rivals"),620,68,390,40,21,Ink);
        Label(panel,T("Жанр  /  лидер по копиям","Genre  /  copies leader"),22,109,365,31,16,Blue);
        Label(panel,T("Связи       Доля","Links       Share"),440,109,165,31,16,Blue);
        Label(panel,T("Студия                        Пары       Δ спроса",
            "Developer                   Pairs       Demand Δ"),620,109,402,31,16,Blue);
        var view=Box(panel,"Breakdown",18,145,1002,440,Color.white);
        view.gameObject.AddComponent<RectMask2D>();
        int count=Math.Max(sorted.Count,companies.Count);
        var body=Box(view,"Rows",0,0,1002,Math.Max(440,count*45),Clear);
        var sc=view.gameObject.AddComponent<ScrollRect>();
        sc.horizontal=false;sc.viewport=view;sc.content=body;sc.scrollSensitivity=40;
        sc.movementType=ScrollRect.MovementType.Clamped;
        for(int i=0;i<count;i++)
        {
            var line=Box(body,"Row",0,i*45,1002,45,i%2==0?Paper:Color.white);
            if(i<sorted.Count)
            {
                var g=sorted[i];
                Label(line,g.Name+" / "+g.Leader.Game.Name,6,0,395,45,17,Ink);
                Label(line,g.Rivals.ToString(),423,0,70,45,17,Blue);
                Label(line,(g.Sold/(double)Math.Max(1L,total)).ToString("P1"),505,0,82,45,17,Ink);
            }
            if(i<companies.Count)
            {
                var g=companies[i];
                Label(line,g.Name,602,0,208,45,17,Ink);
                Label(line,g.Rivals.ToString(),817,0,62,45,17,Blue);
                Label(line,g.Net.ToString("+0.0;-0.0;0"),882,0,110,45,17,Ink);
            }
        }
        if(companies.Count==0)
            Label(body,T("Нет пересечений","No overlaps"),602,0,380,45,17,Ink);
    }
}
