using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Mgs.Content;
using Mgs.ModApi.AI;

namespace Mgs.ModApi;

public sealed partial class Runtime
{
    internal readonly Dictionary<string, ITextModel> Planners = new(StringComparer.OrdinalIgnoreCase);
    public void SetPlannerModel(string pack, ITextModel model)
    {
        Context.Key(pack);
        if (model == null) Planners.Remove(pack);
        else Planners[pack] = model;
    }

    public static async Task<(string Prompt, string Event, string Source)> PreviewPlanAsync(
        string path, int year, long balance, ITextModel model, CancellationToken token)
    {
        if (model == null) throw new ArgumentNullException(nameof(model));
        token.ThrowIfCancellationRequested();
        var (plan, options, prompt) = PreparePlan(path, year, balance);
        if (options.Count == 0) return (prompt, "skip", "local");
        string answer = await model.CompleteAsync(prompt, token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        return EventPlanner.Resolve(options, answer, out string id)
            ? (prompt, id, "model") : (prompt, EventPlanner.Local(plan, options), "fallback");
    }

    public static (string Prompt, string Event, string Source) PreviewPlan(string path,
        int year, long balance, string reply = null)
    {
        var (plan, options, prompt) = PreparePlan(path, year, balance);
        if (options.Count == 0) return (prompt, "skip", "local");
        if (reply != null && EventPlanner.Resolve(options, reply, out string id))
            return (prompt, id, "model");
        return (prompt, EventPlanner.Local(plan, options), reply == null ? "local" : "fallback");
    }

    static (ContentPack.Planner, List<ContentPack.Rule>, string) PreparePlan(
        string path, int year, long balance)
    {
        if (year < 1 || year > 9999) throw new ArgumentOutOfRangeException(nameof(year));
        var plan = ContentPack.Read(path).Plan ?? throw new InvalidDataException("Missing Planner");
        var options = plan.Options.FindAll(r => EventPlanner.Available(r, year, balance));
        var prompt = EventPlanner.Prompt(options, year, balance);
        return (plan, options, prompt);
    }
}

public sealed partial class Context
{
    internal ITextModel PlannerModel => runtime.Planners.TryGetValue(Id, out var model) ? model : null;
    internal void PlanLog(string message, bool fallback = false)
    {
        string code = fallback ? "PLANNER_FALLBACK" : "PLANNER";
        runtime.StrategyLog($"{code} mod={Id} {message}");
    }
}

internal sealed class EventPlanner
{
    readonly ContentPack.Planner plan;
    readonly Context c;
    readonly List<ContentPack.Rule> available = new();
    int wait, epoch;
    string next = "skip";
    bool disabled, pending, busy;

    internal EventPlanner(Context context, ContentPack.Planner spec)
    {
        c = context;
        plan = spec;
    }

    internal static bool Available(ContentPack.Rule r, int year, long money) =>
        year >= r.Year && (r.Balance < 0 || money >= r.Balance);

    internal static string Prompt(List<ContentPack.Rule> options, int year, long balance)
    {
        string funds = balance < 0 ? "debt" : balance < 20000 ? "low" :
            balance < 100000 ? "medium" : "high";
        var text = new StringBuilder(FormattableString.Invariant(
            $"Plan next week. Year {year}, funds {funds}. Improve studio performance and avoid debt. Return only one integer. 0 skip."));
        int i = 0;
        foreach (var r in options)
        {
            text.Append(FormattableString.Invariant($" {++i} {r.Action} {r.Amount}"));
            if (r.Room.Length != 0) text.Append(" department only");
            if (r.Action == "Productivity") text.Append(" percent");
            if (r.Action == "Productivity" || r.Action == "NpcDelay")
                text.Append(FormattableString.Invariant($" for {r.Duration} weeks"));
            if (r.Action == "Motivate")
                text.Append(FormattableString.Invariant($" job {r.Job} below {r.Below}"));
            text.Append('.');
        }
        return text.ToString();
    }

    internal static bool Resolve(List<ContentPack.Rule> options, string reply, out string id)
    {
        id = "skip";
        if (!int.TryParse(reply?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture,
            out int n) || n < 0 || n > options.Count) return false;
        if (n != 0) id = options[n - 1].Id;
        return true;
    }

    internal static string Local(ContentPack.Planner spec, List<ContentPack.Rule> options) =>
        spec.First && options.Count > 0 ? options[0].Id : "skip";

    internal void Restore(bool loaded)
    {
        epoch++;
        disabled = pending = busy = false;
        next = "skip";
        wait = 0;
        if (!loaded) return;
        next = c.Get("planner.next", "skip");
        if (next != "skip" && Array.IndexOf(plan.Ids, next) < 0) next = "skip";
        if (!int.TryParse(c.Get("planner.wait", "0"), out wait) || wait < 0 || wait > 520)
        {
            disabled = true;
            c.RuleError("Planner", new FormatException("Invalid planner state"));
        }
    }

    internal void Save()
    {
        if (disabled) return;
        c.Set("planner.next", next);
        c.Set("planner.wait", wait.ToString(CultureInfo.InvariantCulture));
    }

    internal string Take()
    {
        epoch++;
        if (pending) c.PlanLog("reason=week_elapsed", true);
        pending = false;
        string selected = next;
        next = "skip";
        return disabled ? "skip" : selected;
    }

    internal void Schedule(Func<ContentPack.Rule, bool> eligible)
    {
        if (disabled || (wait > 0 && --wait > 0)) return;
        wait = plan.Interval;
        available.Clear();
        foreach (var rule in plan.Options)
            if (eligible(rule)) available.Add(rule);
        if (available.Count == 0) return;
        next = Local(plan, available);
        var model = c.PlannerModel;
        if (model == null) return;
        if (busy) { c.PlanLog("reason=previous_request", true); return; }
        Request(model);
    }

    void Request(ITextModel model)
    {
        int generation = epoch;
        bool Current() => generation == epoch && ReferenceEquals(model, c.PlannerModel);
        string prompt = Prompt(available, c.Company.Year, c.Company.Money);
        pending = c.StrategyRequest(model, prompt, answer =>
        {
            busy = false;
            if (!Current()) return;
            pending = false;
            if (Resolve(available, answer, out string id))
            {
                next = id;
                c.PlanLog("next=" + id);
            }
            else c.PlanLog("reason=invalid_choice", true);
        }, error =>
        {
            busy = false;
            if (!Current()) return;
            pending = false;
            string reason = error is OperationCanceledException ? "timeout" : error.GetType().Name;
            c.PlanLog("reason=" + reason, true);
        });
        busy = pending;
        if (!pending) c.PlanLog("reason=queue_full", true);
    }
}
