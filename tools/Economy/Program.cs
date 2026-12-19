using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Cecil.Rocks;
using static Mono.Cecil.Cil.OpCodes;

if (args.Length != 3) throw new ArgumentException("Expected game, player, new output path");
using var module = ModuleDefinition.ReadModule(args[0]);
using var player = ModuleDefinition.ReadModule(args[1]);
var host = player.GetType("Mgs.Host.EconomyBridge");
MethodReference Hook(string name) =>
    module.ImportReference(host.Methods.Single(m => m.Name == name && m.IsPublic && m.IsStatic));
MethodDefinition Method(string owner, string name) =>
    module.GetType(owner).Methods.Single(m => m.FullName == $"System.Void {owner}::{name}()");
var sale = Method("gameScript", "SellGame");
var week = Method("games", "SellAllGames");
var game = sale.DeclaringType;
if (!game.Fields.Any(f => f.Name == "MgsWeeklyDemand") ||
    game.Fields.Any(f => f.Name == "MgsEconomyVersion"))
    throw new InvalidDataException("Expected MTSXLoader with legacy demand slot, before Economy");
var code = sale.Body.Instructions;
bool Field(Instruction i,string name) => i.Operand is FieldReference f && f.Name == name;
var early = code.Single(i => Field(i,"mainIP")).Previous.Previous;
var late = code.Single(i => i.OpCode == Stloc_1 && i.Previous.OpCode == Callvirt &&
    Field(i.Previous.Previous.Previous.Previous,"MgsWeeklyDemand")).Next;
var penalty = code.First(i => Field(i,"gameLicence")).Previous.Previous.Previous.Previous;
if (early.OpCode != Stloc_1 || late.OpCode != Ldloc_1 ||
    penalty.OpCode != Sub || penalty.Next.OpCode != Mul ||
    penalty.Previous.Operand is not VariableDefinition { VariableType.MetadataType: MetadataType.Single } ||
    sale.Body.Variables[1].VariableType.MetadataType != MetadataType.Single ||
    week.Body.ExceptionHandlers.Count != 0 || !code.Any(i => i.Operand is MethodReference
        {Name: "GetAmountGamesWithGenreAndTopic"}))
    throw new InvalidDataException("Unknown demand layout");
game.Fields.Add(new FieldDefinition("MgsEconomyVersion", FieldAttributes.Public |
    FieldAttributes.Static | FieldAttributes.Literal | FieldAttributes.HasDefault,
    module.TypeSystem.Int32) { Constant = 1 });

sale.Body.SimplifyMacros();
var il = sale.Body.GetILProcessor();
void Before(Instruction next, params Instruction[] ops)
{
    foreach (var op in ops) il.InsertBefore(next,op);
}
var demand = sale.Body.Variables[1];
Before(early.Next,il.Create(Ldloc,demand),il.Create(Ldarg_0),il.Create(Call,Hook("Base")),
    il.Create(Stloc,demand));
Before(penalty,il.Create(Ldarg_0),il.Create(Call,Hook("Pressure")));
// All legacy branches target the same load. Keep it as the branch destination.
Before(late.Next,il.Create(Ldarg_0),il.Create(Call,Hook("Late")),il.Create(Dup),
    il.Create(Stloc,demand));
foreach (var exit in code.Where(i => i.OpCode == Ret).ToArray())
{
    exit.OpCode = Ldarg_0;
    var sold = il.Create(Call,Hook("Sold"));
    il.InsertAfter(exit,sold);
    il.InsertAfter(sold,il.Create(Ret));
}
sale.Body.OptimizeMacros();

week.Body.SimplifyMacros();
var w = week.Body.GetILProcessor();
var end = week.Body.Instructions.Single(i => i.OpCode == Ret);
var first = week.Body.Instructions.First();
var main = week.DeclaringType.Fields.Single(f => f.Name == "mS_" && f.FieldType.Name == "mainScript");
w.InsertBefore(first,w.Create(Ldarg_0));
w.InsertBefore(first,w.Create(Ldfld,main));
w.InsertBefore(first,w.Create(Call,Hook("Begin")));
var finish = w.Create(Call,Hook("End"));
var done = w.Create(Ret);
end.OpCode = Leave;
end.Operand = done;
w.Append(finish);
w.Append(w.Create(Endfinally));
w.Append(done);
week.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Finally)
{
    TryStart = first, TryEnd = finish, HandlerStart = finish, HandlerEnd = done
});
week.Body.OptimizeMacros();
using var output = File.Open(args[2],FileMode.CreateNew);
module.Write(output);
