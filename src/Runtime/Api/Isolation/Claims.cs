using System;
using System.Collections.Generic;
using System.Linq;

namespace Mgs.ModApi;

public sealed partial class Context
{
    internal HashSet<string> Conflicts, Exclusive;
}

public sealed partial class Runtime
{
    void CheckClaims(Mod mod, Context incoming)
    {
        static HashSet<string> Read(IEnumerable<string> keys) =>
            new(keys.Select(Context.Key), StringComparer.OrdinalIgnoreCase);
        incoming.Conflicts = Read(mod.Conflicts);
        incoming.Exclusive = Read(mod.Exclusive);
        foreach (var owner in registered)
        {
            string key = incoming.Exclusive.FirstOrDefault(owner.Exclusive.Contains);
            if (key == null && !owner.Conflicts.Contains(incoming.Id) &&
                !incoming.Conflicts.Contains(owner.Id)) continue;
            throw new InvalidOperationException(
                $"Conflict mod={incoming.Id} owner={owner.Id} feature={key ?? "mod"}");
        }
    }

    internal Action<int> GuardCommand(Context c, string label, Action<int> handler)
    {
        bool enabled = true;
        return id =>
        {
            if (!enabled || !c.Ready) return;
            try { handler(id); }
            catch (Exception ex)
            {
                enabled = false;
                c.Commands.Remove(label);
                Fault(c, "RoomAction", ex);
            }
        };
    }
}
