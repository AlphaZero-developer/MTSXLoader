using Mono.Cecil;
using Mono.Cecil.Cil;

internal static class CountryPatch
{
    internal static void Install(Func<string,string,MethodDefinition> method, Func<string,MethodReference> import)
    {
        var change = method("mpMain", "DROPDOWN_Country");
        var read = change.Body.Instructions.Single(i => i.Operand is MethodReference m &&
            m.DeclaringType.FullName == "UnityEngine.UI.Dropdown" && m.Name == "get_value");
        read.OpCode = OpCodes.Call;
        read.Operand = import("CountryValue");
        // Do not publish an intermediate country when the lobby reopens.
        var init = method("mpMain", "InitDropdowns");
        var write = init.Body.Instructions.First(i => i.Operand is MethodReference m &&
            m.DeclaringType.FullName == "UnityEngine.UI.Dropdown" && m.Name == "set_value");
        if (write.Previous.OpCode != OpCodes.Ldc_I4_0 ||
            !init.Body.Instructions.TakeWhile(i => i != write).Any(i => i.Operand is FieldReference f && f.Name == "country_GE"))
            throw new InvalidDataException("Unsupported mpMain.InitDropdowns");
        var original = (MethodReference)write.Operand;
        var silent = new MethodReference("SetValueWithoutNotify", original.ReturnType, original.DeclaringType) { HasThis = true };
        silent.Parameters.Add(new ParameterDefinition(init.Module.TypeSystem.Int32));
        write.Operand = silent;
    }
}
