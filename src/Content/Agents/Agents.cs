using System.Collections.Generic;
using System.Xml.Linq;

#nullable enable
namespace Mgs.Content;

internal sealed partial class ContentPack
{
    internal sealed class AgentSpec
    {
        internal int Seed, Memory, Cap;
        internal readonly Dictionary<int, (int Risk, int Loyalty, int Scale, int Pace)> Overrides = new();
    }

    internal AgentSpec? Agents;

    void AddAgents(XElement element)
    {
        if (Agents != null) throw Error(element, "Duplicate Agents");
        Check(element, "seed", "memory", "cap");
        var a = new AgentSpec
        {
            Seed = Number(element, "seed", 0, int.MaxValue),
            Memory = Number(element, "memory", 1, 32),
            Cap = Number(element, "cap", 0, int.MaxValue)
        };
        foreach (var e in element.Elements())
        {
            if (e.Name != "Studio" || e.HasElements) throw Error(e, "Expected Studio");
            Check(e, "id", "risk", "loyalty", "scale", "pace");
            int id = Number(e, "id", 0, 99999);
            if (a.Overrides.ContainsKey(id)) throw Error(e, "Duplicate studio " + id);
            a.Overrides.Add(id, (Number(e, "risk", 0, 100), Number(e, "loyalty", 0, 100),
                Number(e, "scale", 0, 100), Number(e, "pace", 0, 100)));
        }
        Agents = a;
    }

    void CheckAgents(XElement root)
    {
        if (Agents != null && (Production != null || Platforms != null || Pricing != null ||
            Market != null || Strategies.Count != 0 || Pace.Count != 0))
            throw Error(root, "Agents owns NPC decisions. Use a separate pack for other NPC policies");
    }
}
