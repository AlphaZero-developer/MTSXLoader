using System;
using System.Collections.Generic;
using Mgs.ModApi.AI;

namespace Mgs.ModApi;

public sealed partial class Runtime
{
    internal sealed class Provider
    {
        internal readonly ITextModel Model;
        internal Provider(ITextModel model) => Model = model;
    }

    internal readonly Dictionary<string, Provider> ProductionModels = new(StringComparer.OrdinalIgnoreCase);
    public void SetProductionModel(string pack, ITextModel model)
    {
        Context.Key(pack);
        if (model == null) ProductionModels.Remove(pack);
        else ProductionModels[pack] = new Provider(model);
    }
}

public sealed partial class Context
{
    internal Runtime.Provider ProductionModel =>
        runtime.ProductionModels.TryGetValue(Id, out var provider) ? provider : null;
    internal void ProductionLog(string text, bool fallback = true) =>
        runtime.StrategyLog((fallback ? "PRODUCTION_FALLBACK" : "PRODUCTION_ADVICE") + $" mod={Id} " + text);
}

internal sealed class ProductionAdvisor
{
    readonly Context context;
    readonly ProductionPolicy policy;
    readonly int interval;
    Runtime.Provider provider;
    int wait, epoch;
    bool pending;
    int[] indexes;
    ProductionContext snapshot;

    internal ProductionAdvisor(Context context, ProductionPolicy policy, int interval)
    {
        this.context = context;
        this.policy = policy;
        this.interval = interval;
    }

    internal void Tick(Signal signal)
    {
        if (signal == Signal.NewGame || signal == Signal.Loaded)
        {
            pending = false;
            Reset();
        }
        else if (signal == Signal.WeekChanged && wait > 0 && --wait == 0) Reset();
    }

    void Reset()
    {
        epoch++;
        wait = 0;
        indexes = null;
    }

    bool Matches(ProductionContext studio)
    {
        if (studio.Year != snapshot.Year) return false;
        for (int i = 0; i < 6; i++)
            if (studio.SizeCost(i) != snapshot.SizeCost(i)) return false;
        return true;
    }

    internal (int Tier, ProductionPlan Plan)? Decide(ProductionContext studio)
    {
        var current = context.ProductionModel;
        if (!ReferenceEquals(current, provider))
        {
            provider = current;
            Reset();
        }
        if (current == null || context.Company == null) return policy.Decide(studio);
        if (wait == 0 && !pending)
        {
            int mask = policy.Options(studio);
            if ((mask & (mask - 1)) != 0) Request(studio, current, mask);
        }
        if (indexes != null && Matches(studio) && policy.Suggested(studio, indexes) is { } choice)
            return choice;
        return policy.Decide(studio);
    }

    void Request(ProductionContext studio, Runtime.Provider source, int mask)
    {
        int generation = epoch;
        snapshot = studio;
        wait = interval;
        bool Current() => generation == epoch && ReferenceEquals(source, context.ProductionModel);
        pending = context.StrategyRequest(source.Model, policy.Prompt(studio, mask), answer =>
        {
            pending = false;
            if (!Current()) return;
            indexes = policy.ParseAdvice(answer, mask);
            if (indexes == null) context.ProductionLog("reason=invalid_choice");
            else context.ProductionLog($"weeks={wait}", false);
        }, error =>
        {
            pending = false;
            if (Current()) context.ProductionLog("reason=" +
                (error is OperationCanceledException ? "timeout" : error.GetType().Name));
        });
        if (!pending) context.ProductionLog("reason=queue_full");
    }
}
