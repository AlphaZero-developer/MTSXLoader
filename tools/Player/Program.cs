using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Cecil.Rocks;
using static Mono.Cecil.Cil.OpCodes;
if (args.Length is not (3 or 4 or 5) || args[2] is not ("probe" or "play"))
    throw new ArgumentException("Expected source directory, new managed folder and mode");
var input = Path.GetFullPath(args[0]);
var output = Path.GetFullPath(args[1]);
if (Directory.Exists(output) || !Directory.Exists(input))
    throw new IOException("New managed directory required");
var runtime = Path.Combine(AppContext.BaseDirectory, "Mgs.Player.dll");
using var player = ModuleDefinition.ReadModule(runtime);
using var game = ModuleDefinition.ReadModule(NativeFiles.Source(input));
var plugin = player.GetType("Mgs.Host.Plugin");
var selection = player.GetType("Mgs.Host.Selection");
MethodReference Import(string name) =>
    game.ImportReference(plugin.Methods.Concat(selection.Methods).Single(m => m.Name == name));
MethodDefinition Method(string type, string name)
{
    var methods = game.GetType(type)?.Methods.Where(m => m.Name == name).ToArray();
    if (methods?.Length != 1 || !methods[0].HasBody || methods[0].IsStatic)
        throw new InvalidDataException($"Unsupported game method {type}.{name}");
    return methods[0];
}
foreach (var reference in player.GetMemberReferences())
{
    if (reference.DeclaringType.IsArray || reference.DeclaringType.Scope.Name != "Assembly-CSharp")
        continue;
    var owner = game.GetType(reference.DeclaringType.FullName);
    if (owner == null || !owner.Fields.Cast<MemberReference>().Concat(owner.Methods)
        .Any(m => m.FullName == reference.FullName))
        throw new InvalidDataException($"Game member missing: {reference.FullName}");
}
void Boot(string type, string method)
{
    var m = Method(type, method);
    m.Body.Instructions.Insert(0, Instruction.Create(Call, Import("Boot")));
}
Boot("settingsScript", "Awake");
Boot("mainScript", "Start");
if (args[2] == "probe")
{
    foreach (var m in new[] {Method("settingsScript", "SaveSettings"), Method("savegameScript", "Save")})
        m.Body.Instructions.Insert(0, Instruction.Create(Ret));
}
void Bind(string type, string name, string handler)
{
    var m = Method(type, name);
    var body = m.Body;
    body.SimplifyMacros();
    var callback = Import(handler);
    var parameters = plugin.Methods.Concat(selection.Methods).Single(f => f.Name == handler).Parameters;
    foreach (var p in parameters)
    {
        var typeName = p.Name switch
        {
            "__instance" => type,
            "__state" => "System.Int32[]",
            "__result" => m.ReturnType.FullName + "&",
            "__1" => m.Parameters.ElementAtOrDefault(1)?.ParameterType.FullName,
            "__0" => m.Parameters.FirstOrDefault()?.ParameterType.FullName,
            _ => m.DeclaringType.Fields.FirstOrDefault(f => f.Name == p.Name[3..])?.FieldType.FullName
        };
        if (p.ParameterType.FullName != typeName)
            throw new InvalidDataException($"Incompatible {type}.{name} parameter {p.Name}");
    }
    var result = m.ReturnType.FullName == "System.Void" ? null : new VariableDefinition(m.ReturnType);
    if (result != null) body.Variables.Add(result);
    VariableDefinition state = null;
    if (handler == "Created")
    {
        state = new VariableDefinition(new ArrayType(game.TypeSystem.Int32));
        body.Variables.Add(state);
        body.Instructions.Insert(0, Instruction.Create(Ldarg_0));
        body.Instructions.Insert(1, Instruction.Create(Ldloca, state));
        body.Instructions.Insert(2, Instruction.Create(Call, Import("Capture")));
    }
    var il = body.GetILProcessor();
    var returns = body.Instructions.Where(i => i.OpCode == Ret).ToArray();
    foreach (var ret in returns)
    {
        ret.OpCode = Nop;
        var cursor = ret;
        void Emit(Instruction i) { il.InsertAfter(cursor, i); cursor = i; }
        if (result != null) Emit(Instruction.Create(Stloc, result));
        foreach (var param in parameters)
        {
            switch (param.Name)
            {
                case "__instance": Emit(Instruction.Create(Ldarg_0)); break;
                case "__state": Emit(Instruction.Create(Ldloc, state)); break;
                case "__result": Emit(Instruction.Create(Ldloca, result)); break;
                case "__1": Emit(Instruction.Create(Ldarg, m.Parameters[1])); break;
                case "__0": Emit(Instruction.Create(Ldarg, m.Parameters[0])); break;
                default:
                    var field = m.DeclaringType.Fields.Single(f => f.Name == param.Name[3..]);
                    Emit(Instruction.Create(Ldarg_0));
                    Emit(Instruction.Create(Ldfld, field));
                    break;
            }
        }
        Emit(Instruction.Create(Call, callback));
        if (result != null) Emit(Instruction.Create(Ldloc, result));
        Emit(Instruction.Create(Ret));
    }
    body.OptimizeMacros();
}
if (args.Length < 4 || args[3] != "off") AddonPatch.Install(Method, Import, Bind);
if (args.Length == 5 && args[4] == "world")
{
    Bind("GUI_Main", "Awake", "CountryFlags");
    Bind("textScript", "GetCountry", "CountryName");
    Bind("mpMain", "InitDropdowns", "CountryPicker");
    CountryPatch.Install(Method, Import);
}
Bind("mainScript","InitNewGame","New");
Bind("mainScript","Pay","Paid");
Bind("mainScript","Earn","Earned");
Bind("savegameScript","Save","Save");
Bind("savegameScript","Load","Load");
Bind("characterScript","GetWorkSpeed","WorkSpeed");
Bind("publisherScript","SetNewGameInWeeks","Weeks");
if (args.Length >= 4 && AgentRolls.Enabled(args[3]))
{
    Bind("publisherScript","SetTheme","AgentTheme");
    Bind("publisherScript","SetDesignSlider","AgentDesign");
    AgentRolls.Install(Method, Import);
    Bind("gameScript","SellGame","AgentSales");
    InstallAgentChoice(Method("publisherScript", "CreateNewGame2"), Import("AgentProject"));
    InstallBusiness(Method("publisherScript", "SetMMOorF2P"), Import("AgentBusiness"));
}
Bind("publisherScript","SetGameSize","Production");
Bind("publisherScript","SetPlatformTyp","Platform");
Bind("publisherScript","SetGenre","Genre");
Bind("gameScript","SetVerkaufspreisNPC","PriceGame");
Bind("gameScript","SetOnMarket","Release");
Bind("roomButtonScript","BUTTON_Main","Room");
Bind("Menu_BuildRoom","BUTTON_SelectRoom","Build");
Bind("Menu_BuildRoom","GetRoomPrice","Price");
Bind("Menu_BuildRoom","OnDisable","Cancel");
Bind("buildRoomScript","CreateRoom","Created");
Bind("Item_InventarKaufen","BUTTON_Click","Buy");
Bind("objectScript","PlatziereObject","Placed");
Bind("objectScript","Start","DeskStarted");
Directory.CreateDirectory(output);
foreach (var source in Directory.GetFiles(input))
{
    if (Path.GetFileName(source) is "Assembly-CSharp.dll" or "Mgs.Player.dll" or "Mgs.ModApi.dll") continue;
    File.Copy(source, Path.Combine(output, Path.GetFileName(source)));
}
File.Copy(runtime, Path.Combine(output, "Mgs.Player.dll"));
File.Copy(Path.Combine(AppContext.BaseDirectory,"Mgs.ModApi.dll"), Path.Combine(output,"Mgs.ModApi.dll"));
using var dest = new FileStream(Path.Combine(output,"Assembly-CSharp.dll"), FileMode.CreateNew);
game.Write(dest);
// Replace the initial project roll before pending DLC and forced contract overrides.
// Preserve the branch target by reusing the existing load of the publisher.
static void InstallAgentChoice(MethodDefinition method, MethodReference handler)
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
static void InstallBusiness(MethodDefinition method, MethodReference handler)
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
