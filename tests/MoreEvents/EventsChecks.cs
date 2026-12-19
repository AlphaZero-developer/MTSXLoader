using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Mgs.ModApi;
using UnityEngine;
using Object = UnityEngine.Object;

internal sealed partial class CampaignChecks
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    static FieldInfo Field(object o, string key) => o.GetType().GetField(key, Hidden);
    static object Read(object o, string key) => Field(o, key).GetValue(o);
    static void Write(object o, string key, object x) => Field(o, key).SetValue(o, x);
    static object Call(object o, string name, object arg) =>
        o.GetType().GetMethod(name, Hidden).Invoke(o, new[] { arg });

    characterScript departed;

    partial void Inspect(mainScript main, GUI_Main gui, bool create)
    {
        var runtime = Read(api, "runtime");
        var mod = ((IDictionary)Read(runtime, "instances"))["mgs.more-events"];
        Check(mod != null, "More Events active");
        var context = (Context)Read(mod, "api");
        var work = new Work(1, 2, 3, 70);
        if (!create)
        {
            Check(context.Get("transfer").EndsWith(",8001,Tester1"), "transfer record");
            Check((int)Read(mod, "protection") == 52 && (int)Read(mod, "weeks") == 5
                && Math.Abs(context.WorkFactor(work) - .85f) < .001f, "saved effect and cooldown");
            return;
        }

        int mode = main.settings_randomEvents;
        main.settings_randomEvents = 2;
        context.OnEvent(new Notice(Signal.WeekChanged));
        Check((int)Read(mod, "wait") == 12, "random events switch respected");
        main.settings_randomEvents = mode;
        for (int i = 0; i < 11; i++) context.OnEvent(new Notice(Signal.WeekChanged));
        Check((int)Read(mod, "wait") == 1, "grace period");
        context.OnEvent(new Notice(Signal.WeekChanged));
        Check((int)Read(mod, "last") >= 0, "automatic event");
        Call(mod, "Prepare", main);
        var rivals = (publisherScript[])Read(mod, "rivals");
        Check(rivals.Length > 0, "native rivals " + rivals.Length);
        var rival = rivals[0];
        Write(mod, "rivals", new[] { rival });
        var team = new characterScript[4];
        var obj = new GameObject("project");
        obj.SetActive(false);
        var g = obj.AddComponent<gameScript>();
        g.myName = "Test";
        g.developerID = main.myID;
        g.inDevelopment = true;
        for (int i = 0; i < team.Length; i++)
        {
            var owner = new GameObject("worker" + i);
            owner.tag = "Character";
            var c = owner.AddComponent<characterScript>();
            c.enabled = false;
            c.mS_ = main;
            c.myName = "Tester" + i;
            c.myID = 8000 + i;
            c.roomID = 2;
            c.perks = new bool[64];
            c.perks[4] = i == 0;
            c.objectUsingID = c.objectBelegtID = c.legend = -1;
            c.gehalt = 1000;
            team[i] = c;
        }
        main.FindCharacters();
        var original = main.games_.arrayGamesScripts;
        main.games_.arrayGamesScripts = new[] { g };
        Call(mod, "Prepare", main);
        main.games_.arrayGamesScripts = original;
        Check(((characterScript[])Read(mod, "team")).Length == 4, "roster excludes CEO");
        Write(mod, "rivals", new[] { rival });
        string Apply(int id) => (string)Call(mod, "Apply", id);
        Check(Apply(0) == null, "dismissal protected");
        Write(mod, "protection", 0);
        var fans = main.genres_.genres_FANS;
        fans[0] = 1000;
        for (int id = 49; id >= 0; id--)
        {
            foreach (var c in team) c.s_motivation = 60 + c.myID - 8000;
            g.hype = g.points_grafik = g.points_technik = g.points_sound = 50;
            g.points_bugs = g.points_bugsInvis = 20;
            rival.newGameInWeeks = rival.newGameInWeeksORG = 18;
            rival.relation = 50;
            var balance = main.money;
            var audience = fans.Sum();
            string news = Apply(id);
            Check(!string.IsNullOrEmpty(news), $"event {id + 1} {news}");
            if (id >= 40) Check(main.money != balance, "balance changed");
            if (id >= 36 && id < 40) Check(fans.Sum() != audience, "fans changed");
            if (id == 20) Check(g.points_bugs == 26, "project bugs");
            if (id == 17) Check(team.Count(x =>
                context.WorkFactor(new Work(x.myID, 2, 3, 60)) < 1) == 1, "single worker");
        }
        departed = team[1];
        Check(rival.newGameInWeeks == 12 && context.Get("transfer").EndsWith(",8001,Tester1"),
            "loyal worker protected and rival gained six weeks");
        foreach (var c in team) if (c != departed) Object.Destroy(c.gameObject);
        Object.Destroy(obj);
        Apply(11);
        mod.GetType().GetMethod("Clear", Hidden).Invoke(mod, null);
    }

    partial void InspectFrames(GUI_Main gui, ref IEnumerator frames)
    {
        if (stage == "create") frames = VerifyDeparture(Object.FindObjectOfType<mainScript>());
    }

    IEnumerator VerifyDeparture(mainScript main)
    {
        yield return null;
        Check(!departed, "native employee object removed");
        main.FindCharacters();
        Check(main.arrayCharactersScripts.All(x => x.myID != 8001)
            && main.arrayCharactersScripts.Any(x => x.perks[0]), "roster and CEO after transfer");
    }
}
