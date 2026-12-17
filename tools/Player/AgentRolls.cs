using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Cecil.Rocks;
using static Mono.Cecil.Cil.OpCodes;

internal static class AgentRolls
{
    internal static bool Enabled(string folder)
    {
        if (folder == "agents") return true;
        if (folder == "off" || !Directory.Exists(folder)) return false;
        foreach (var file in Directory.EnumerateFiles(folder, "*.mgs.xml"))
        {
            if (File.Exists(file + ".disabled") || file.EndsWith(".sav.mgs.xml", StringComparison.OrdinalIgnoreCase)) continue;
            try
            {
                using var reader = System.Xml.XmlReader.Create(file);
                while (reader.Read())
                    if (reader.Depth == 1 && reader.IsStartElement("Agents")) return true;
            }
            catch (System.Xml.XmlException) { } // The pack loader reports malformed XML.
        }
        return false;
    }

    internal static void Install(Func<string, string, MethodDefinition> method, Func<string, MethodReference> import)
    {
        // Rule numbers shared with Plugin.AgentRoll. Leave payroll and difficulty checks intact.
        Patch("SetLanguages", (1, 0));
        Patch("SetLicence", (2, -1), (3, -1));
        Patch("SetGameplayFeatures", (4, 5), (0, -1));
        Patch("SetStudioAufwertungen", (5, 0), (6, 1), (7, 2), (8, -1));
        Patch("FindEngineForGameNew", (9, -1), (10, 5), (0, -1), (11, 5), (12, 5), (13, 5), (14, 5));

        void Patch(string name, params (int Rule, int Local)[] rules)
        {
            var target = method("publisherScript", name);
            var body = target.Body;
            body.SimplifyMacros();
            var rolls = body.Instructions.Where(x => x.OpCode == Call && x.Operand is MethodReference m &&
                m.DeclaringType.FullName == "UnityEngine.Random" && m.Name == "Range").ToArray();
            if (rolls.Length != rules.Length || target.Parameters[0].ParameterType.Name != "gameScript")
                throw new InvalidDataException("Unknown NPC decision layout in " + name);
            var il = body.GetILProcessor();
            for (int i = 0; i < rolls.Length; i++)
            {
                var (rule, local) = rules[i];
                if (rule == 0) continue;
                var call = rolls[i];
                var type = ((MethodReference)call.Operand).ReturnType.FullName;
                var handler = import(type == "System.Single" ? "AgentFloat" : "AgentRoll");
                if (handler.ReturnType.FullName != type ||
                    (local >= 0 && body.Variables[local].VariableType.FullName != "System.Int32"))
                    throw new InvalidDataException("Unknown NPC decision signature in " + name);
                call.OpCode = Ldarg_0;
                call.Operand = null;
                var cursor = call;
                void Add(Instruction x) { il.InsertAfter(cursor, x); cursor = x; }
                Add(Instruction.Create(Ldarg, target.Parameters[0]));
                Add(Instruction.Create(Ldc_I4, rule));
                Add(local < 0 ? Instruction.Create(Ldc_I4_0) : Instruction.Create(Ldloc, body.Variables[local]));
                Add(Instruction.Create(Call, handler));
            }
            body.OptimizeMacros();
        }
    }
}
