using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mgs.ModApi;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LiveMarket;

public sealed class LiveMarketMod : Mod
{
    public override string Id => "mgs.live-market";
    Context host;
    int generation;

    public override void Load(Context context)
    {
        host = context;
        context.OnEvent = notice =>
        {
            if (notice.Signal != Signal.Loaded && notice.Signal != Signal.NewGame) return;
            int token = ++generation;
            var main = Object.FindObjectOfType<mainScript>();
            if (!main || main.multiplayer) return;
            main.StartCoroutine(AfterSettings(main, token, notice.Signal == Signal.NewGame));
        };
    }

    public override void Unload()
    {
        generation++;
        if (host != null) host.OnEvent = null;
        host = null;
    }

    IEnumerator AfterSettings(mainScript main, int token, bool newGame)
    {
        // InitNewGame fires before the settings menu advances the calendar.
        yield return null;
        if (!main || main.multiplayer || generation != token) yield break;
        try
        {
            if (newGame) Seed(main);
            // The HUD keeps a separate text cache even when the weekly table is current.
            if (main.guiMain_ && main.games_ && main.games_.chartsWeekList != null)
                main.guiMain_.UpdateCharts();
        }
        catch (Exception ex) { host.Log(ex.ToString()); }
    }

    void Seed(mainScript main)
    {
        var folder = Path.GetDirectoryName(typeof(LiveMarketMod).Assembly.Location);
        var catalog = Catalog.Parse(File.ReadLines(Path.Combine(folder, "games.txt")));
        var studios = main.arrayPublisherScripts.Where(p => p && p.myID != main.myID &&
            p.developer && p.publisher && p.isUnlocked && !p.onlyMobile && !p.Geschlossen())
            .ToArray();
        int sold = 0, announced = 0;
        var titles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var plan = Series.Plan(Catalog.Opening(catalog, main.year), main.year,
            File.ReadLines(Path.Combine(folder, "series.txt")));
        var created = new Dictionary<Catalog, gameScript>();
        foreach (var item in plan)
        {
            gameScript parent = null;
            if (item.Previous != null && !created.TryGetValue(item.Previous, out parent))
                continue;
            var studio = studios.FirstOrDefault(p =>
                string.Equals(p.name_EN, item.Studio, StringComparison.OrdinalIgnoreCase));
            var pending = studio && item.Week > 0 ? studio.FindGameInDevelopment() : null;
            bool reuse = pending && !pending.angekuendigt && pending.typ_standard &&
                !pending.auftragsspiel && !pending.pubAngebot && !pending.sonderIP &&
                pending.ownerID == studio.myID && !pending.HasUnreleasedPlattform();
            if (!studio || item.Genre >= main.genres_.genres_LEVEL.Length ||
                main.games_.arrayGamesScripts.Any(g => g && g != pending && g.myName == item.Title)
                || (pending && !reuse))
            {
                var reason = !studio ? "unavailable studio" : pending ?
                    $"busy {pending.myName} contract={pending.auftragsspiel} " +
                    $"standard={pending.typ_standard} pub={pending.pubAngebot}" :
                    "duplicate title or unavailable genre";
                host.Log($"Skipped {item.Studio} / {item.Title}: {reason}");
                continue;
            }
            var game = reuse ? pending : main.games_.CreateNewGame(false, true);
            try
            {
                game.SetMyName(item.Title);
                Franchise.Connect(game, item, parent);
                game.maingenre = item.Genre;
                game.subgenre = -1;
                if (!reuse) Prepare(game, studio, item);
                created.Add(item, game);
                if (parent)
                {
                    parent.nachfolger_created = true;
                    parent.script_nachfolger = game;
                }
                titles.Add(item.Title);
                if (item.Week > 0)
                {
                    game.angekuendigt = true;
                    studio.newGameInWeeks = studio.newGameInWeeksORG = item.Week;
                    var news = main.tS_.GetText(2058).Replace("<NAME1>", studio.GetName())
                        .Replace("<NAME2>", game.GetNameWithTag());
                    if (main.newsSetting[10]) main.guiMain_.CreateTopNewsGameAnkuendigung(news);
                    announced++;
                    continue;
                }
                game.CalcReview(false);
                main.reviewText_.GetReviewText(game);
                if (item.Archive)
                {
                    Franchise.Archive(game, item.Year);
                    continue;
                }
                game.SetOnMarket();
                game.SellGame();
                if (game.isOnMarket) sold++;
            }
            catch (Exception ex)
            {
                host.Log(item.Title + " " + ex);
                if (!reuse && !game.isOnMarket && !game.angekuendigt)
                {
                    if (parent)
                    {
                        parent.nachfolger_created = false;
                        parent.script_nachfolger = null;
                    }
                    game.gameObject.tag = "GameRemoved";
                    Object.Destroy(game.gameObject);
                    main.games_.FindGames();
                }
                break;
            }
        }
        if (sold > 0) main.games_.UpdateChartsWeek();
        Reserve(main.tS_.npcGames, ref main.tS_.npcGameNameInUse, titles);
        Reserve(main.tS_.npcIPs, ref main.tS_.npcIPsInUse, titles);
        int series = created.Keys.Where(x => x.Previous != null).Select(x => x.Brand)
            .Distinct().Count();
        host.Log($"year={main.year} market={sold} announced={announced} series={series}");
    }

    static void Reserve(string[] rows, ref bool[] used, HashSet<string> titles)
    {
        if (rows == null || titles.Count == 0) return;
        if (used == null || used.Length < rows.Length) Array.Resize(ref used, rows.Length);
        for (int i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            if (string.IsNullOrEmpty(row)) continue;
            int cut = row.IndexOf('<');
            if (titles.Contains((cut < 0 ? row : row.Substring(0, cut)).Trim())) used[i] = true;
        }
    }

    static void Prepare(gameScript game, publisherScript studio, Catalog item)
    {
        game.developerID = game.publisherID = game.ownerID = studio.myID;
        game.devS_ = game.pS_ = game.ownerS_ = studio;
        game.gameTyp = 0;
        game.gameSize = game.date_start_year >= 2020 ? 5 : game.date_start_year >= 1990 ? 4 :
            game.date_start_year >= 1986 ? 3 : game.date_start_year >= 1982 ? 2 : 0;
        game.gameMainTheme = game.gameSubTheme = -1;
        game.gameZielgruppe = 4;
        game.hype = UnityEngine.Random.Range(studio.stars * 0.5f, studio.stars);
        game.costs_marketing = Mathf.RoundToInt(game.hype * 7500f);
        game.finanzierung_Grundkosten = game.finanzierung_Technology = game.finanzierung_Kontent = 100;
        game.gameAP_Gameplay = game.gameAP_Grafik = game.gameAP_Sound = game.gameAP_Technik = 5;
        studio.ResetDataForAuftragsspiel(game);
        if (game.gamePlatform[0] < 0 || game.HasUnreleasedPlattform())
            throw new InvalidOperationException("No released platform for " + item.Title);
        game.SetVerkaufspreisNPC();
        game.SetAsGameInDevelopmentNPC();
    }
}
