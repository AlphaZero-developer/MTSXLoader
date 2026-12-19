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

    // Replace the initial project roll before pending DLC and forced contract overrides.
    // Preserve the branch target by reusing the existing load of the publisher.
    internal static void InstallAgentChoice(MethodDefinition method, MethodReference handler)
    {
        var body = method.Body;
        body.SimplifyMacros();
        var code = body.Instructions;
        var field = code.FirstOrDefault(x => x.OpCode == Ldfld && x.Operand is FieldReference f &&
            f.Name == "nextGameAddon" && f.DeclaringType == method.DeclaringType);
        var anchor = field?.Previous;
        var dispatch = code.SingleOrDefault(x => x.OpCode == Switch && ((Instruction[])x.Operand).Length == 13);
        if (anchor?.OpCode != Ldarg || anchor.Operand != body.ThisParameter || anchor.Previous.OpCode != Stloc ||
            dispatch?.Previous.OpCode != Ldloc || dispatch.Previous.Operand != anchor.Previous.Operand ||
            method.Parameters.Count != 2 || method.Parameters[0].ParameterType.FullName != "System.Boolean" ||
            handler.ReturnType.FullName != "System.Int32")
            throw new InvalidDataException("Unsupported NPC project selection layout");
        var kind = (VariableDefinition)anchor.Previous.Operand;
        if (kind.VariableType.FullName != "System.Int32") throw new InvalidDataException("Unknown project kind");
        var il = body.GetILProcessor();
        il.InsertBefore(field, Instruction.Create(Ldloc, kind));
        il.InsertBefore(field, Instruction.Create(Ldarg, method.Parameters[0]));
        il.InsertBefore(field, Instruction.Create(Call, handler));
        il.InsertBefore(field, Instruction.Create(Stloc, kind));
        il.InsertBefore(field, Instruction.Create(Ldarg_0));
        body.OptimizeMacros();
    }
    internal static void InstallBusiness(MethodDefinition method, MethodReference handler)
    {
        var body = method.Body;
        body.SimplifyMacros();
        var check = body.Instructions.FirstOrDefault(x => x.OpCode == Call && x.Operand is MethodReference f &&
            f.Name == "IsTochterfirma");
        var anchor = check?.Previous;
        if (anchor?.OpCode != Ldarg || anchor.Operand != body.ThisParameter || anchor.Previous.OpCode != Stloc ||
            anchor.Previous.Operand is not VariableDefinition roll || roll.VariableType.FullName != "System.Int32" ||
            roll.Index != 0 || method.Parameters.Count != 2 || method.Parameters[0].ParameterType.Name != "gameScript")
            throw new InvalidDataException("Unsupported NPC business model layout");
        var il = body.GetILProcessor();
        il.InsertBefore(check, Instruction.Create(Ldloc, roll));
        il.InsertBefore(check, Instruction.Create(Ldarg, method.Parameters[0]));
        il.InsertBefore(check, Instruction.Create(Call, handler));
        il.InsertBefore(check, Instruction.Create(Stloc, roll));
        il.InsertBefore(check, Instruction.Create(Ldarg_0));
        body.OptimizeMacros();
    }
}
