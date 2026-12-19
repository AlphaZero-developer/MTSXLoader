using System.Linq;
using UnityEngine;

internal sealed partial class CampaignChecks
{
    partial void Inspect(mainScript main, GUI_Main gui, bool create)
    {
        var data = api.CaptureStudio();
        Check(data != null && data.CompanyId == main.myID && data.Date.Year == main.year,
            "studio snapshot");
        Check(data.Trends.Genre == main.trendGenre && data.GlobalEvent.Id == main.globalEvent,
            "market trends");
        Check(data.Rooms.Count == main.arrayRoomScripts.Count(r => r), "room tasks");
        Check(data.Games.Count == main.games_.arrayGamesScripts.Count(g => g && g.isOnMarket),
            "market sales");
        Check(data.Platforms.Count == main.arrayPlatformsScripts.Count(p => p && p.isUnlocked),
            "platform catalog");
        Check(data.Engines.Count == main.arrayEnginesScripts.Count(e => e && e.isUnlocked),
            "engine catalog");
        var fixture = new GameObject("SDK sales test");
        fixture.SetActive(false);
        try
        {
            var title = fixture.AddComponent<gameScript>();
            title.mS_ = main;
            title.isOnMarket = true;
            title.pubOffer = false;
            title.sellsTotal = 123;
            title.umsatzTotal = 456;
            int calls = 0;
            api.OnSales = s => { if (s.Sales == 123 && s.Revenue == 456) calls++; };
            var method = System.Type.GetType("Mgs.Host.Plugin, Mgs.Player", true)
                .GetMethod("AgentSales");
            method.Invoke(null, new object[] { title });
            title.isOnMarket = false;
            method.Invoke(null, new object[] { title });
            Check(calls == 1, "market sales callback");
        }
        finally { api.OnSales = null; Object.Destroy(fixture); }
    }
}
