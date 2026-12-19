using System;

namespace MarketEvents;

internal sealed class SalesPatch
{
    readonly Action<string> log;
    mainScript lastWorld;
    int lastYear;
    bool warned;

    internal SalesPatch(Action<string> log) => this.log = log;

    internal float Adjust(gameScript game, float demand)
    {
        var main = game.mS_;
        if (!main || game.releaseDate > 0) return demand;
        Observe(main);
        return Legacy(game,main,demand);
    }

    internal void Observe(mainScript main)
    {
        if (lastWorld != main || lastYear != main.year)
        {
            bool ended = lastWorld == main && lastYear == 1991 && main.year == 1992;
            lastWorld = main;
            lastYear = main.year;
            if (main.year == 1991 || ended)
            {
                try { News(main, ended); }
                catch (Exception ex) { log("Market news unavailable: " + ex.Message); }
            }
        }
    }

    float Legacy(gameScript game, mainScript main, float demand)
    {
        if (main.year != 1991 || demand <= 0 || game.developerID < 0) return demand;
        try
        {
            var studio = game.devS_;
            if (main.myPubS_ && main.myPubS_.myID == game.developerID)
                studio = main.myPubS_;
            else if (!studio || studio.myID != game.developerID)
            {
                game.FindMyDeveloper();
                studio = game.devS_;
            }
            return studio && studio.myID == game.developerID && studio.country == 8
                ? demand * .3f : demand;
        }
        catch (Exception ex)
        {
            if (!warned) log("Developer unavailable: " + ex.Message);
            warned = true;
            return demand;
        }
    }

    void News(mainScript main, bool ended)
    {
        log(ended ? "1992 Russia: normal demand" : "1991 Russia: game demand -70%");
        if (!main.officeLoaded || !main.guiMain_ || !main.settings_) return;
        bool ru = main.settings_.language == 9 || (main.settings_.language == 0 &&
            main.tS_ && main.tS_.country_EN?.Length > 0 && main.tS_.country_EN[0]?.Trim() == "США");
        string news = ended
            ? (ru ? "Спрос на игры российских студий восстановился."
                  : "Demand for games from Russian studios has recovered.")
            : (ru ? "Кризис в России. До конца 1991 года спрос на игры российских студий упал на 70%."
                  : "Crisis in Russia. Demand for games from Russian studios is down 70% through 1991.");
        if (main.history != null && !main.history.Exists(line =>
                line != null && line.EndsWith(news, StringComparison.Ordinal)))
            main.guiMain_.CreateTopNewsInfo(news);
    }
}
