using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Cecil.Rocks;
using static Mono.Cecil.Cil.OpCodes;

if (args.Length != 2 || File.Exists(args[1]))
    throw new ArgumentException("Expected installed assembly and a new output file");
using var module = ModuleDefinition.ReadModule(args[0]);
var game = module.GetType("gameScript");
var sale = game.Methods.Single(m => m.FullName == "System.Void gameScript::SellGame()");
const string name = "MgsWeeklyDemand";
if (sale.IsStatic || game.Fields.Any(f => f.Name == name) ||
    !module.AssemblyReferences.Any(r => r.Name == "Mgs.Player"))
    throw new InvalidDataException("Expected MTSXLoader without the weekly demand hook");

var body = sale.Body;
var code = body.Instructions;
var read = code.Single(i => i.Previous?.OpCode == Stfld &&
    i.Previous.Operand is FieldReference { Name: "gamePass_AbosLetzteWoche" } &&
    i.OpCode == Ldloc_1 && i.Next.OpCode == Call && i.Next.Operand is MethodReference
    { FullName: "System.Int32 UnityEngine.Mathf::RoundToInt(System.Single)" } &&
    i.Next.Next.Operand is VariableDefinition { VariableType.MetadataType: MetadataType.Int32 });
var types = module.TypeSystem;
if (body.Variables[1].VariableType.MetadataType != MetadataType.Single)
    throw new InvalidDataException("Expected weekly demand as a float");

var func = new TypeReference("System", "Func`3", module, types.CoreLibrary);
foreach (var parameter in new[] { "T1", "T2", "TResult" })
    func.GenericParameters.Add(new GenericParameter(parameter, func));
var signature = new GenericInstanceType(func);
signature.GenericArguments.Add(game);
signature.GenericArguments.Add(types.Single);
signature.GenericArguments.Add(types.Single);
var invoke = new MethodReference("Invoke", func.GenericParameters[2], signature) { HasThis = true };
invoke.Parameters.Add(new ParameterDefinition(func.GenericParameters[0]));
invoke.Parameters.Add(new ParameterDefinition(func.GenericParameters[1]));
var slot = new FieldDefinition(name, FieldAttributes.Public | FieldAttributes.Static, signature);
game.Fields.Add(slot);

// Preserve the shared branch target. Without a mod, load the original demand unchanged.
body.SimplifyMacros();
var il = body.GetILProcessor();
var round = read.Next;
var load = il.Create(Ldloc_1);
read.OpCode = Ldsfld;
read.Operand = slot;
foreach (var op in new[] {
    il.Create(Brfalse, load), il.Create(Ldsfld, slot), il.Create(Ldarg_0),
    il.Create(Ldloc_1), il.Create(Callvirt, invoke), il.Create(Stloc_1), load })
    il.InsertBefore(round, op);
body.OptimizeMacros();
module.Write(args[1]);
