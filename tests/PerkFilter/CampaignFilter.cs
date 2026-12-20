using System.Linq;
using UnityEngine;
using UnityEngine.UI;

internal sealed partial class CampaignChecks
{
    partial void CheckManager(Menu_Start menu, ref System.Collections.IEnumerator wait)
    {
        var market = Object.FindObjectOfType<Menu_Arbeitsmarkt>(true);
        Check(market && market.GetComponent("MarketFilters"), "attached before solo events");
    }

    partial void InspectFrames(GUI_Main gui, ref System.Collections.IEnumerator frames)
        => frames = CheckMarket(gui);

    System.Collections.IEnumerator CheckMarket(GUI_Main gui)
    {
        gui.DROPDOWN_Arbeitsmarkt();
        yield return new WaitForSecondsRealtime(0.5f);
        var menu = gui.uiObjects[30].GetComponent<Menu_Arbeitsmarkt>();
        var ui = menu.uiObjects;
        var panel = ui[1].transform.parent;
        var perk = panel.Find("PerkFilter")?.GetComponent<Dropdown>();
        var job = panel.Find("JobFilter")?.GetComponent<Dropdown>();
        Check(perk && job && job.options.Count == 9, "filters");
        Check(perk.options[3].text == "Безошибочный", "NoBug label");
        MenuCapture.Hud(perk.GetComponent<Image>(), PathFor(stage + "-all.png"));
        Item_Arbeitsmarkt[] Rows() => ui[0].GetComponentsInChildren<Item_Arbeitsmarkt>();
        var all = Rows().Select(r => r.charAM_).ToArray();
        Check(all.Length >= 3, "applicants");
        var old = all.Select(c => c.perks[3]).ToArray();
        var profession = all[0].beruf;
        var previousJob = all[1].beruf;
        for (int i = 0; i < all.Length; i++) all[i].perks[3] = i < 2;
        all[1].beruf = (profession + 1) % 8;
        perk.value = 3;
        Check(Rows().Length == 2 && Rows().All(r => r.charAM_.perks[3]), "NoBug all jobs");
        var main = Object.FindObjectOfType<mainScript>();
        main.multiplayer = true;
        try
        {
            job.value = profession + 1;
            Check(Rows().Single().charAM_ == all[0], "multiplayer local filters");
            job.value = 0;
            Check(Rows().Length == 2, "multiplayer reset profession");
        }
        finally { main.multiplayer = false; }
        job.value = profession + 1;
        Check(Rows().Single().charAM_ == all[0], "NoBug one job");
        ui[5].GetComponent<Toggle>().isOn = true;
        Check(menu.GetAmountSelected() == 1, "select visible only");
        ui[5].GetComponent<Toggle>().isOn = false;
        yield return new WaitForSecondsRealtime(0.3f);
        MenuCapture.Hud(perk.GetComponent<Image>(), PathFor(stage + "-filtered.png"));
        perk.Show();
        yield return new WaitForSecondsRealtime(0.3f);
        MenuCapture.Hud(perk.GetComponent<Image>(), PathFor(stage + "-picker.png"));
        perk.Hide();
        yield return new WaitForSecondsRealtime(0.3f);
        job.value = (profession + 2) % 8 + 1;
        Check(Rows().Length == 0 && ui[6].activeSelf, "no results");
        all[1].beruf = previousJob;
        for (int i = 0; i < all.Length; i++) all[i].perks[3] = old[i];
        job.value = 0;
        perk.value = 0;
        Check(Rows().Length == all.Length, "reset");
        yield return null;
        ui[38].GetComponent<Toggle>().isOn = true;
        yield return null;
        Check(Rows().Length == all.Count(c => !c.HasNegativPerk()), "negative filter");
        ui[38].GetComponent<Toggle>().isOn = false;
        yield return null;
        menu.BUTTON_Close();
        yield return null;
        gui.DROPDOWN_Arbeitsmarkt();
        yield return null;
        Check(Rows().Length == all.Length &&
            panel.GetComponentsInChildren<Dropdown>().Count(d => d.name == "PerkFilter") == 1,
            "reopen");
        menu.BUTTON_Close();
    }
}
