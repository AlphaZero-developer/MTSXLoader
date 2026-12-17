using System.IO;
using System.Xml.Linq;
using Mgs.ModApi;

namespace Mgs.Host;

internal sealed partial class PlayerProbe
{
    void TestRival(mainScript main, publisherScript npc, gameScript g, int[] costs, string folder)
    {
        CompareRival(main, npc, g, costs, folder, "trained");
        CompareRival(main, npc, g, costs, folder, "original");
    }

    void CompareRival(mainScript main, publisherScript npc, gameScript g, int[] costs, string folder, string source)
    {
        var pack = new XElement("Pack", new XAttribute("id", "test.rival"), new XAttribute("version", "1"));
        foreach (var name in new[] { "Vector", "Slate", "Tariff" })
            pack.Add(XElement.Load(Path.Combine(folder, source == "trained" ? "." : "original", name + ".mgs.xml")).Elements());
        string dir = Directory.CreateDirectory(Path.Combine(folder, "combined-" + source)).FullName;
        string path = Path.Combine(dir, "Rival.mgs.xml");
        pack.Save(path);
        var preview = RivalPolicy.Load(path);
        var previous = Plugin.Mods;
        using var mods = new Runtime(Write);
        var unlock = npc.unlock_;
        var publisher = npc.publisher;
        var mobile = npc.onlyMobile;
        var catalog = main.genres_;
        var unlocked = catalog.genres_UNLOCK;
        var pop = catalog.genres_BELIEBTHEIT;
        var market = catalog.genres_MARKT;
        try
        {
            Plugin.Mods = mods;
            mods.Company = new Company(main);
            mods.LoadFolder(dir);
            mods.Start();
            costs[0] = 0;
            main.year = 2024;
            main.difficulty = 0;
            npc.publisher = true;
            npc.onlyMobile = false;
            npc.unlock_ = main.gameObject.AddComponent<unlockScript>();
            npc.unlock_.unlock = new bool[66];
            g.publisherID = npc.myID;
            g.devS_ = g.pS_ = npc;
            g.verkaufspreis = new int[4];
            g.reviewTotal = 95;
            catalog.genres_UNLOCK = new[] { false, false, false, true };
            catalog.genres_BELIEBTHEIT = new[] { 0f, 0f, 0f, 80f };
            catalog.genres_MARKT = new[] { 0, 0, 0, 1 };
            foreach (int stars in new[] { 1, 3, 5 })
            foreach (bool phones in new[] { false, true })
            {
                npc.stars = stars;
                npc.unlock_.unlock[65] = phones;
                g.exklusiv = g.arcade = g.handy = g.retro = false;
                g.gameSize = 0;
                g.hype = 3;
                g.costs_marketing = 22500;
                g.costs_entwicklung = 0;
                var studio = new PlatformContext(npc.myID, 3, main.year, stars, 2, true, phones);
                var expected = preview.Preview(studio, costs, 95, 80, 1);
                var mode = (int)typeof(publisherScript).GetMethod("SetPlatformTyp", Flags)
                    .Invoke(npc, new object[] { g, false });
                foreach (var method in new[] { "SetGameSize", "SetGameplayFeatures" })
                    typeof(publisherScript).GetMethod(method, Flags).Invoke(npc, new object[] { g });
                g.SetVerkaufspreisNPC();
                Check(mods.Count == 1 && mods.Errors == 0 && mode == (int)expected.Mode &&
                    g.gameSize == expected.Plan.Size && g.costs_marketing == expected.Plan.Marketing &&
                    g.hype == expected.Plan.Hype && g.costs_entwicklung + g.costs_marketing == expected.Total &&
                    g.verkaufspreis[0] == expected.Price,
                    $"rival preview {source} stars={stars} phones={phones} mode={mode} size={g.gameSize} price={g.verkaufspreis[0]}");
            }
        }
        finally
        {
            Plugin.Mods = previous;
            npc.unlock_ = unlock;
            npc.publisher = publisher;
            npc.onlyMobile = mobile;
            catalog.genres_UNLOCK = unlocked;
            catalog.genres_BELIEBTHEIT = pop;
            catalog.genres_MARKT = market;
        }
    }
}
