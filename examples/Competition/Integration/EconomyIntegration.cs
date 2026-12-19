using System;
using System.Collections.Generic;
using Mgs.Economy;

namespace Competition;

internal sealed class EconomyIntegration : MarketHandler
{
    readonly CompetitionEngine engine;
    readonly CompetitionConfig config;
    readonly Dictionary<int,int> previous = new();
    readonly Action<string> log;
    internal CompetitionPanel Panel;
    mainScript main;
    bool valid;
    int count, weeks;
    internal EconomyIntegration(CompetitionEngine engine,CompetitionConfig config,Action<string> log)
    {
        this.engine=engine; this.config=config; this.log=log;
    }
    internal void Reset()
    {
        engine.Clear(); previous.Clear();
        weeks=0; valid=false; main=null;
    }
    public override void CompetitionCalculating(MarketPlan draft)
    {
        valid=false; count=0;
        var companies = new CommercialMarket();
        if (!main) main = UnityEngine.Object.FindObjectOfType<mainScript>();
        if (main && main.arrayPublisherScripts != null)
        {
            if (main.arrayPlatformsScripts != null)
                foreach (var device in main.arrayPlatformsScripts)
                    if (device) companies.Types[device.myID]=device.typ;
            foreach (var p in main.arrayPublisherScripts)
                if (p) companies.Reputation[p.myID] = p.stars*.01;
            if (main.myPubS_) companies.Reputation[main.myID] = main.myPubS_.stars*.01;
            if (main.genres_) companies.Fans[main.myID] = Math.Max(0,main.genres_.GetAmountFans());
        }
        engine.Compute(draft.Snapshot,draft,companies);
        double total=0, error=0;
        foreach (var row in engine.Rows)
        {
            var g = row.Game;
            float next=(float)Math.Max(0,row.Forecast);
            total+=g.Base;
            error+=(double)next-g.Base;
            if (config.ShadowMode) continue;
            draft.SetDemand(g.Id,next);
            draft.ReplaceMutualPressure(g.Id);
        }
        if (!(Math.Abs(error)<=1e-7*total+1e-6))
            throw new ArithmeticException("Transfer rounding limit");
        valid=true;
    }
    public override float DemandCalculating(Quote product,float demand)
    {
        if (!valid || product.Multiplayer || product.Release>0 ||
            !engine.ById.TryGetValue(product.Id,out var row)) return demand;
        row.EffectivePressure=row.PressureAt(demand);
        return config.ShadowMode ? demand : (float)(demand*(1-row.EffectivePressure));
    }
    public override void GameSold(Sale result)
    {
        if (!valid || !engine.ById.TryGetValue(result.Id,out var row)) return;
        row.Actual=result;
        count++;
    }
    public override void MarketWeekFinished(Market market)
    {
        bool complete=valid && count==engine.Rows.Count;
        valid=false;
        if (!complete)
        {
            if (weeks++<3) log("Incomplete week, no report: "+count+"/"+engine.Rows.Count);
            engine.Clear();
            return;
        }
        weeks++;
        double error=0,gross=0;
        engine.Rows.Sort((a,b) => a.Actual.Copies == b.Actual.Copies ?
            a.Game.Id.CompareTo(b.Game.Id) : b.Actual.Copies.CompareTo(a.Actual.Copies));
        int rank=0;
        foreach (var e in engine.Rows)
        {
            error+=(double)e.Actual.AppliedBase-e.Actual.OriginalBase;
            gross+=e.Gain;
            e.Rank=++rank;
            if (previous.TryGetValue(e.Game.Id,out int prior)) e.Movement=prior-rank;
        }
        previous.Clear();
        foreach (var e in engine.Rows) previous.Add(e.Game.Id,e.Rank);
        if (config.DebugLogging && (weeks<=3 || weeks%48==0))
            log($"week={weeks} games={count} pairs={engine.Pairs} flow={gross:F2} residual={error:F5}");
        if (Panel) Panel.Refresh();
        if (config.TelemetryEnabled || config.ShadowMode)
            CompetitionTelemetry.Export(market,engine,config.ShadowMode);
    }
}
