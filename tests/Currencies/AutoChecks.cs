using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

internal static class AutoChecks
{
    internal static void Studio(mainScript main)
    {
        var root = new GameObject("Local studio");
        root.SetActive(false);
        main.myPubS_ = root.AddComponent<publisherScript>();
        main.myPubS_.myID = main.myID;
        main.myPubS_.mS_ = main;
        main.myPubS_.country = 8;
    }

    internal static IEnumerator Run(mainScript main, Button trigger, Transform grid,
        Text badge, string file, Action<string> log)
    {
        var auto = grid.parent.Find("Auto").GetComponent<Button>();
        void Choose(string code)
        {
            trigger.onClick.Invoke();
            var choice = code == "AUTO" ? auto : grid.Find(code).GetComponent<Button>();
            choice.onClick.Invoke();
            if (File.ReadAllText(file) != code) throw new Exception("Save " + code);
        }
        foreach (var sample in new[] {
            (8, 1976, "₽"), (19, 1989, "₽"), (19, 2001, "₴"), (0, 2001, "$"),
            (1, 2001, "¥"), (5, 1998, "$"), (5, 1999, "€"), (8, 2025, "₽") })
        {
            main.myPubS_.country = sample.Item1;
            main.year = sample.Item2;
            yield return null;
            log($"AUTO country={sample.Item1} year={main.year} unit={badge.text}");
            if (badge.text != sample.Item3) throw new Exception("Automatic currency");
        }
        Choose("GBP");
        main.myPubS_.country = 1;
        main.year = 1976;
        yield return null;
        if (badge.text != "£") throw new Exception("Manual override");
        Choose("AUTO");
        if (badge.text != "¥") throw new Exception("Restore auto");
        main.myPubS_.country = 8;
        main.year = 2025;
        yield return null;
        if (badge.text != "₽") throw new Exception("Russia");
        log("Manual override and AUTO restored");
    }
}
