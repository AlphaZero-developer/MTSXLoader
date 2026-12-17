using Mono.Cecil;
using Mono.Cecil.Cil;
using static Mono.Cecil.Cil.OpCodes;

internal static class AddonPatch
{
    internal static void Install(Func<string,string,MethodDefinition> method, Func<string,MethodReference> import,
        Action<string,string,string> bind)
    {
        var start = method("Menu_Dev_AddonDo", "BUTTON_Start");
        var code = start.Body.Instructions;
        var assign = code.SingleOrDefault(i => i.OpCode == Stfld && i.Operand is FieldReference f &&
            f.FullName == "System.Int32 roomScript::taskID");
        if (assign == null || start.Body.Variables.Count < 4 ||
            start.Body.Variables[3].VariableType.Name != "gameScript" || code.Last().OpCode != Ret ||
            assign.Next?.Next?.Next?.Operand is not MethodReference close || close.Name != "CloseMenu")
        {
            Console.Error.WriteLine("Auto addons disabled: incompatible Menu_Dev_AddonDo.BUTTON_Start");
            return;
        }
        bind("Menu_Dev_AddonSelectGame","Init","AddonPicker");
        var il = start.Body.GetILProcessor();
        var next = assign.Next;
        il.InsertBefore(next, Instruction.Create(Ldarg_0));
        il.InsertBefore(next, Instruction.Create(Ldloc_3));
        il.InsertBefore(next, Instruction.Create(Call, import("AddonStarted")));
        il.InsertBefore(next, Instruction.Create(Brtrue, code.Last()));
    }
}
