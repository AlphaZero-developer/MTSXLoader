# Справочник MGS SDK 0.21.0

[Руководство и рецепты](SDK.md) · [Пример WeeklyReport](../examples/WeeklyReport/WeeklyReport.cs)

Публичные члены 72 типов. Для поиска по сигнатурам [скачай HTML](https://github.com/AlphaZero-developer/MTSXLoader/releases/download/v0.29.0/SDK.html).

## Mgs.ModApi 0.21.0

[ChatModel](#type-0) · [DensePolicy](#type-1) · [ITextModel](#type-2) · [PolicyReport](#type-3) · [PolicyTrainer](#type-4) · [AgentLeague](#type-5) · [AgentResult](#type-6) · [AgentTraits](#type-7) · [Bonus](#type-8) · [BonusReview](#type-9) · [Budget](#type-10) · [CoachPolicy](#type-11) · [Context](#type-12) · [Department](#type-13) · [DepartmentTrial](#type-14) · [DeskModel](#type-15) · [Employee](#type-16) · [Expense](#type-17) · [GameFormat](#type-18) · [GameSales](#type-19) · [GenreMarket](#type-20) · [GenrePolicy](#type-21) · [ICompany](#type-22) · [IDepartments](#type-23) · [IFinance](#type-24) · [INpcCatalog](#type-25) · [IPayroll](#type-26) · [IStudio](#type-27) · [ITeam](#type-28) · [IWorld](#type-29) · [Income](#type-30) · [Kind](#type-31) · [Mod](#type-32) · [ModState](#type-33) · [Notice](#type-34) · [PlatformContext](#type-35) · [PlatformMode](#type-36) · [PlatformPolicy](#type-37) · [PolicyRecorder](#type-38) · [PriceContext](#type-39) · [PriceTier](#type-40) · [PricingPolicy](#type-41) · [ProductionContext](#type-42) · [ProductionPlan](#type-43) · [ProductionPolicy](#type-44) · [ProjectKind](#type-45) · [Release](#type-46) · [Rival](#type-47) · [RivalPolicy](#type-48) · [RoomInfo](#type-49) · [Runtime](#type-50) · [SaveInspector](#type-51) · [Signal](#type-52) · [StudioSnapshot](#type-53) · [Transaction](#type-54) · [TrialWeek](#type-55) · [Variant](#type-56) · [Work](#type-57)

<a id="type-0"></a>

### Mgs.ModApi.AI.ChatModel

```csharp
ChatModel(Uri endpoint, string model, string bearerToken = null)
Task<string> CompleteAsync(string prompt, CancellationToken token)
Task<string> CompleteWithGrammarAsync(string prompt, string grammar, CancellationToken token)
static ChatModel FromEnvironment()
void Dispose()
```

<a id="type-1"></a>

### Mgs.ModApi.AI.DensePolicy

```csharp
DensePolicy(int inputs, float[] weights, float[] biases, float[] output, float[] offsets)
int Decide(float[] input, float[] scratch, float[] scores)
int Hidden { get; }
int Inputs { get; }
int Outputs { get; }
```

<a id="type-2"></a>

### Mgs.ModApi.AI.ITextModel

```csharp
Task<string> CompleteAsync(string prompt, CancellationToken token)
```

<a id="type-3"></a>

### Mgs.ModApi.AI.PolicyReport

```csharp
IReadOnlyList<string> Errors { get; }
PolicyReport()
int TestCorrect { get; }
int TestCount { get; }
int TrainCorrect { get; }
int TrainCount { get; }
override string ToString()
```

<a id="type-4"></a>

### Mgs.ModApi.AI.PolicyTrainer

```csharp
static PolicyReport Evaluate(string pack, string target, string csv)
static PolicyReport Train(string pack, string target, string csv, string output, CancellationToken token = default(CancellationToken))
```

<a id="type-5"></a>

### Mgs.ModApi.AgentLeague

```csharp
AgentResult[] History(int studio)
AgentTraits Traits(int studio)
PlatformMode Platform(PlatformContext studio, PlatformMode current)
ProductionPlan Production(ProductionContext studio, ProductionPlan current)
ProjectKind Project(Rival npc, ProjectKind current)
float Forecast(int studio, int genre, int topic = -1)
float Investment(Rival npc, int genre)
int Attempts(int studio)
int BusinessModel(Rival npc, int original)
int Cap { get; }
int Capacity { get; }
int Count { get; }
int Genre(Rival npc, GenreMarket market, int current)
int Price(PriceContext game, int current)
int Schedule(Rival npc, int current)
int Theme(Rival npc, int genre, bool[,] fits, int current)
static AgentLeague Load(string path)
static AgentResult[] ReadHistory(string packPath, string save, int studio)
void Design(Rival npc, int genre, int[] focus, int[] direction, int[,] targets)
void Observe(Release release)
void Sales(int developer, int publisher, AgentResult result)
```

<a id="type-6"></a>

### Mgs.ModApi.AgentResult

```csharp
AgentResult()
AgentResult(int game, int genre, int topic, int review, int week = 0, long profit = 0)
readonly int Game
readonly int Genre
readonly int Review
readonly int Topic
readonly int Week
readonly long Profit
```

<a id="type-7"></a>

### Mgs.ModApi.AgentTraits

```csharp
AgentTraits()
readonly int Loyalty
readonly int Pace
readonly int Risk
readonly int Scale
```

<a id="type-8"></a>

### Mgs.ModApi.Bonus

```csharp
Bonus()
readonly int Boost
readonly int Cost
readonly long Total
```

<a id="type-9"></a>

### Mgs.ModApi.BonusReview

```csharp
abstract Budget Budget { get; }
abstract bool TryAward(int boost, int cost, long reserve, long cap)
abstract float Lowest { get; }
abstract float Mean { get; }
abstract int Count { get; }
```

<a id="type-10"></a>

### Mgs.ModApi.Budget

```csharp
Budget()
Budget(long balance, long monthProfit, long previousMonthProfit, long yearProfit, long previousYearProfit, int year, int month, int week)
readonly int Month
readonly int Week
readonly int Year
readonly long Balance
readonly long MonthProfit
readonly long PreviousMonthProfit
readonly long PreviousYearProfit
readonly long YearProfit
```

<a id="type-11"></a>

### Mgs.ModApi.CoachPolicy

```csharp
Bonus Decide(long balance, long monthProfit, int count, float mean, float lowest)
int Below { get; }
int Cap { get; }
int Interval { get; }
int Job { get; }
int Reserve { get; }
static CoachPolicy Load(string file)
string Room { get; }
```

<a id="type-12"></a>

### Mgs.ModApi.Context

```csharp
Action<GameSales> OnSales { get; set; }
Action<Notice> OnEvent { get; set; }
Action<Release> OnRelease { get; set; }
Action<StudioSnapshot> OnStudioWeek { get; set; }
Action<Transaction> OnTransaction { get; set; }
Action<string> Log { get; }
Func<PlatformContext, PlatformMode, PlatformMode> ChoosePlatform { get; set; }
Func<PriceContext, int, int> SetPrice { get; set; }
Func<ProductionContext, ProductionPlan, ProductionPlan> PlanProduction { get; set; }
Func<Rival, GenreMarket, int, int> ChooseGenre { get; set; }
Func<Rival, int, int> PlanRelease { get; set; }
Func<Work, float> WorkFactor { get; set; }
Func<int, int, int> ReleaseWeeks { get; set; }
ICompany Company { get; }
IDepartments Departments { get; }
IFinance Finance { get; }
INpcCatalog Catalog { get; }
IPayroll Payroll { get; }
ITeam Team { get; }
IWorld World { get; }
StudioSnapshot CaptureStudio()
Variant AssignedRoom(int room)
bool Background<T>(Func<CancellationToken, Task<T>> work, Action<T> apply, int timeoutMs = 10000)
bool GenerateNpcGame(ITextModel model, int genre, string prompt, Action<bool> completed = null, int timeoutMs = 30000)
string Get(string key, string fallback = "")
void AttachModel(string desk, DeskModel model)
void NpcGame(string title, int genre)
void Register(string key, Kind kind, int baseType, string name, int price, float factor)
void RoomAction(string label, Action<int> action)
void SaveSchema(int version, Action<int, ModState> upgrade)
void Set(string key, string value)
```

<a id="type-13"></a>

### Mgs.ModApi.Department

```csharp
Department()
bool Matches(int room, string variant)
readonly bool Valid
readonly int Room
readonly string Variant
static Department Single(int room)
static Department Specialization(string variant)
```

<a id="type-14"></a>

### Mgs.ModApi.DepartmentTrial

```csharp
static TrialWeek[] Run(string path, string room, int weeks, long balance, int employees, int motivation, int job = 0, int year = 2000)
```

<a id="type-15"></a>

### Mgs.ModApi.DeskModel

```csharp
(float X, float Y, float Z) Point(int index)
bool Replace { get; }
float Scale { get; }
float X { get; }
float Y { get; }
float Yaw { get; }
float Z { get; }
int Color(int part)
int Parts { get; }
int Triangles { get; }
int Vertices { get; }
int[] Indices(int part)
static DeskModel Load(string path, bool replace = false, float scale = 1, float x = 0, float y = 0, float z = 0, float yaw = 0)
string FileName { get; }
```

<a id="type-16"></a>

### Mgs.ModApi.Employee

```csharp
Employee()
Employee(int id, int room, int job, int sick, float motivation, float design, float programming, float graphics, float sound, float marketing, float testing, float tech, float research)
readonly float Design
readonly float Graphics
readonly float Marketing
readonly float Motivation
readonly float Programming
readonly float Research
readonly float Sound
readonly float Tech
readonly float Testing
readonly int Id
readonly int Job
readonly int Room
readonly int Sick
```

<a id="type-17"></a>

### Mgs.ModApi.Expense

```csharp
EngineFeature = 2
Expense()
Furniture = 1
Payroll = 9
Room = 0
SubsidiaryAdmin = 30
Subsidy = 33
```

<a id="type-18"></a>

### Mgs.ModApi.GameFormat

```csharp
Arcade = 2
GameFormat()
Mobile = 1
Standard = 0
```

<a id="type-19"></a>

### Mgs.ModApi.GameSales

```csharp
GameSales()
GameSales(int id, string name, int developer, int publisher, int weeks, long sales, long revenue, long marketing, int review)
readonly int Developer
readonly int Id
readonly int Publisher
readonly int Review
readonly int Weeks
readonly long Marketing
readonly long Revenue
readonly long Sales
readonly string Name
```

<a id="type-20"></a>

### Mgs.ModApi.GenreMarket

```csharp
GenreMarket()
GenreMarket(bool[] unlocked, float[] popularity, int[] saturation)
bool TryGet(int id, out float demand, out int supply)
int Count { get; }
```

<a id="type-21"></a>

### Mgs.ModApi.GenrePolicy

```csharp
float Rate(float popularity, int saturation, bool favorite, bool current, bool mobile)
int Choose(int favorite, int current, bool mobile, GenreMarket market)
int Favorite { get; }
int[] Candidates { get; }
static GenrePolicy Load(string file)
```

<a id="type-22"></a>

### Mgs.ModApi.ICompany

```csharp
bool TryPay(int amount, Kind category)
int Id { get; }
int Month { get; }
int Week { get; }
int Year { get; }
long Money { get; }
```

<a id="type-23"></a>

### Mgs.ModApi.IDepartments

```csharp
BonusReview Review(Department target, int job, int below)
RoomInfo[] Rooms()
bool HasWorkers(Department target, int job = -1, int below = 101)
int Motivate(Department target, int delta, int job = -1, int below = 101)
```

<a id="type-24"></a>

### Mgs.ModApi.IFinance

```csharp
Budget? Snapshot()
bool TryEarn(Budget expected, long amount, Income category)
bool TrySpend(Budget expected, long amount, Expense category)
```

<a id="type-25"></a>

### Mgs.ModApi.INpcCatalog

```csharp
bool TryAddGame(string title, int genre)
```

<a id="type-26"></a>

### Mgs.ModApi.IPayroll

```csharp
BonusReview Review(int job, int below)
```

<a id="type-27"></a>

### Mgs.ModApi.IStudio

```csharp
StudioSnapshot Capture()
```

<a id="type-28"></a>

### Mgs.ModApi.ITeam

```csharp
int Motivate(int delta, int job = -1, int below = 101)
```

<a id="type-29"></a>

### Mgs.ModApi.IWorld

```csharp
Employee[] Employees()
Rival[] Rivals()
bool TryMotivate(Employee expected, float delta)
bool TryReschedule(Rival expected, int weeks)
```

<a id="type-30"></a>

### Mgs.ModApi.Income

```csharp
FurnitureSale = 0
GameSales = 3
Income()
```

<a id="type-31"></a>

### Mgs.ModApi.Kind

```csharp
Desk = 1
Kind()
Room = 0
```

<a id="type-32"></a>

### Mgs.ModApi.Mod

```csharp
abstract string Id { get; }
abstract void Load(Context context)
virtual IEnumerable<string> Conflicts { get; }
virtual IEnumerable<string> Exclusive { get; }
virtual IEnumerable<string> Requires { get; }
virtual void Unload()
```

<a id="type-33"></a>

### Mgs.ModApi.ModState

```csharp
bool Remove(string key)
string Get(string key, string fallback = "")
void Rename(string oldKey, string newKey)
void RenameVariant(string oldKey, string newKey)
void Set(string key, string value)
```

<a id="type-34"></a>

### Mgs.ModApi.Notice

```csharp
Notice()
Notice(Signal signal, int id = 0, string name = "", int owner = -1)
readonly Signal Signal
readonly int Id
readonly int Owner
readonly string Name
```

<a id="type-35"></a>

### Mgs.ModApi.PlatformContext

```csharp
PlatformContext()
PlatformContext(int studio, int genre, int year, float stars, int speed, bool publisher, bool mobileUnlocked)
bool Allows(PlatformMode mode)
bool Valid { get; }
readonly bool MobileUnlocked
readonly bool Publisher
readonly float Stars
readonly int Genre
readonly int Speed
readonly int Studio
readonly int Year
```

<a id="type-36"></a>

### Mgs.ModApi.PlatformMode

```csharp
Arcade = 4
Exclusive = 1
Mobile = 5
PlatformMode()
Retro = 3
Standard = 0
```

<a id="type-37"></a>

### Mgs.ModApi.PlatformPolicy

```csharp
PlatformMode? Decide(PlatformContext studio)
int Genre { get; }
static PlatformPolicy Load(string file)
```

<a id="type-38"></a>

### Mgs.ModApi.PolicyRecorder

```csharp
int Count { get; }
void Export(string path)
```

<a id="type-39"></a>

### Mgs.ModApi.PriceContext

```csharp
PriceContext()
PriceContext(int game, int developer, int publisher, int genre, int review, int size, float hype, float popularity, int saturation, GameFormat format)
bool Allows(int price)
bool Valid { get; }
readonly GameFormat Format
readonly float Hype
readonly float Popularity
readonly int Developer
readonly int Game
readonly int Genre
readonly int Publisher
readonly int Review
readonly int Saturation
readonly int Size
```

<a id="type-40"></a>

### Mgs.ModApi.PriceTier

```csharp
PriceTier()
int For(GameFormat format)
readonly int Arcade
readonly int Id
readonly int Mobile
readonly int Standard
```

<a id="type-41"></a>

### Mgs.ModApi.PricingPolicy

```csharp
PriceTier? Decide(PriceContext game)
int Genre { get; }
static PricingPolicy Load(string file)
```

<a id="type-42"></a>

### Mgs.ModApi.ProductionContext

```csharp
ProductionContext()
ProductionContext(int studio, int genre, int year, float stars, int speed, PlatformMode mode, int[] costs, int difficulty = 0)
bool Allows(ProductionPlan plan)
bool Valid { get; }
int MaxSize { get; }
int SizeCost(int size)
long Total(ProductionPlan plan)
readonly PlatformMode Mode
readonly float Stars
readonly int Genre
readonly int Speed
readonly int Studio
readonly int Year
```

<a id="type-43"></a>

### Mgs.ModApi.ProductionPlan

```csharp
ProductionPlan()
ProductionPlan(int size, int marketing)
float Hype { get; }
readonly int Marketing
readonly int Size
```

<a id="type-44"></a>

### Mgs.ModApi.ProductionPolicy

```csharp
(int Tier, ProductionPlan Plan)? Decide(ProductionContext studio)
(string Prompt, int Tier, ProductionPlan Plan, string Source) PreviewAdvice(ProductionContext studio, string reply = null)
Task<(int Tier, ProductionPlan Plan, string Source)> PreviewAdviceAsync(ProductionContext studio, ITextModel model, CancellationToken token)
int Cap { get; }
int Genre { get; }
static ProductionPolicy Load(string file)
```

<a id="type-45"></a>

### Mgs.ModApi.ProjectKind

```csharp
Addon = 2
AddonBundle = 12
ArcadePort = 10
Budget = 4
Bundle = 5
DesktopPort = 11
GameOfTheYear = 8
MobilePort = 9
OnlineAddon = 3
Original = 6
ProjectKind()
Remaster = 1
Sequel = 0
Spinoff = 7
```

<a id="type-46"></a>

### Mgs.ModApi.Release

```csharp
Release()
Release(int id, string name, int developer, int publisher, int genre, int topic, int size, int review)
readonly int Developer
readonly int Genre
readonly int Id
readonly int Publisher
readonly int Review
readonly int Size
readonly int Topic
readonly string Name
```

<a id="type-47"></a>

### Mgs.ModApi.Rival

```csharp
Rival()
Rival(int id, int owner, int genre, int country, int weeks, int developmentSpeed, float stars, float relation, long value, bool developer, bool publisher, bool mobileOnly)
readonly bool Developer
readonly bool MobileOnly
readonly bool Publisher
readonly float Relation
readonly float Stars
readonly int Country
readonly int DevelopmentSpeed
readonly int Genre
readonly int Id
readonly int Owner
readonly int Weeks
readonly long Value
```

<a id="type-48"></a>

### Mgs.ModApi.RivalPolicy

```csharp
(PlatformMode Mode, ProductionPlan Plan, long Total, int Price) Preview(PlatformContext studio, int[] costs, int review, float popularity, int saturation)
static RivalPolicy Load(string file)
```

<a id="type-49"></a>

### Mgs.ModApi.RoomInfo

```csharp
RoomInfo()
RoomInfo(int id, int type, int task, int employees, string name, string variant)
readonly int Employees
readonly int Id
readonly int Task
readonly int Type
readonly string Name
readonly string Variant
```

<a id="type-50"></a>

### Mgs.ModApi.Runtime

```csharp
AgentLeague Agents { get; }
ICompany Company { get; set; }
IEnumerable<KeyValuePair<string, Action<int>>> Actions { get; }
IEnumerable<Variant> Variants { get; }
PlatformMode PickPlatform(PlatformContext studio, PlatformMode current)
PolicyRecorder RecordPolicy(string pack, string target)
PolicyRecorder Recording { get; }
ProductionPlan PlanProject(ProductionContext studio, ProductionPlan current)
Runtime(Action<string> log)
Variant Assigned(Kind kind, int id)
bool Convert(string key, int id, int baseType, Func<int, bool> purchase)
bool HasPlatforms { get; }
bool HasPricing { get; }
bool HasProduction { get; }
bool Profiling { get; set; }
bool ReportingTransaction { get; }
bool Try(Action action)
float Speed(Work w, float speed)
int ActiveCount { get; }
int Count { get; }
int Errors { get; }
int MergeGames(ref string[] games, ref bool[] used, int genreCount)
int Pending { get; }
int PickGenre(Rival npc, GenreMarket market, int original)
int Plan(Rival rival)
int Price(PriceContext game, int original)
int Schedule(int publisher, int weeks)
static (string Prompt, string Event, string Source) PreviewPlan(string path, int year, long balance, string reply = null)
static Task<(string Prompt, string Event, string Source)> PreviewPlanAsync(string path, int year, long balance, ITextModel model, CancellationToken token)
static bool InsertGame(ref string[] games, ref bool[] used, int genreCount, string title, int genre)
static int Predict(string path, Rival npc, int year, int weeks)
void Dispose()
void Load(string file, int slot)
void LoadFolder(string path)
void LoadModDirectories(string path)
void Notify(Notice e)
void Publish(Release release)
void Pump()
void Register(Mod mod)
void ReportPerformance()
void ReportSales(GameSales item)
void ReportTransaction(Transaction item)
void Save(string file, int slot)
void SetPlannerModel(string pack, ITextModel model)
void SetProductionModel(string pack, ITextModel model)
void SetStrategyModel(string pack, ITextModel model)
void Start()
void StopRecording()
void Tick()
```

<a id="type-51"></a>

### Mgs.ModApi.SaveInspector

```csharp
static string Inspect(string file)
static string Snapshot(string file, string destination)
```

<a id="type-52"></a>

### Mgs.ModApi.Signal

```csharp
Converted = 4
GameReleased = 1
Loaded = 3
NewGame = 0
Saving = 2
Signal()
WeekChanged = 5
```

<a id="type-53"></a>

### Mgs.ModApi.StudioSnapshot

```csharp
(int Genre, int Topic, int WeakGenre, int WeakTopic, int Weeks) Trends { get; }
(int Id, int Weeks) GlobalEvent { get; }
(int Year, int Month, int Week) Date { get; }
IReadOnlyList<(int Id, int Type, string Name, int TaskId)> Rooms { get; }
IReadOnlyList<(int Id, string Name, int Owner, int Revenue, float Share)> Engines { get; }
IReadOnlyList<(int Id, string Name, int Owner, int Units, float Share, long Revenue)> Platforms { get; }
IReadOnlyList<GameSales> Games { get; }
StudioSnapshot(int companyId, (int, int, int) date, (int, int, int, int, int) trends, (int, int) globalEvent, IEnumerable<(int, int, string, int)> rooms, IEnumerable<(int, string, int, int, float)> engines, IEnumerable<(int, string, int, int, float, long)> platforms, IEnumerable<GameSales> games)
int CompanyId { get; }
```

<a id="type-54"></a>

### Mgs.ModApi.Transaction

```csharp
Transaction()
Transaction(bool isIncome, int code, long amount, long balance)
readonly bool IsIncome
readonly int Code
readonly long Amount
readonly long Balance
```

<a id="type-55"></a>

### Mgs.ModApi.TrialWeek

```csharp
TrialWeek()
readonly float ControlSpeed
readonly float Speed
readonly int ControlMotivation
readonly int Motivation
readonly int Week
readonly long Balance
readonly long Payroll
```

<a id="type-56"></a>

### Mgs.ModApi.Variant

```csharp
DeskModel Model { get; }
Kind Kind { get; }
float Productivity { get; }
int BaseType { get; }
int Price { get; }
string Id { get; }
string Name { get; }
```

<a id="type-57"></a>

### Mgs.ModApi.Work

```csharp
Work()
Work(int employee, int room, int desk, float motivation)
readonly float Motivation
readonly int Desk
readonly int Employee
readonly int Room
```

## Mgs.Sdk 0.21.0

[Addition](#type-58) · [Catalog](#type-59) · [Change](#type-60) · [Doctor](#type-61) · [Edit](#type-62) · [Entry](#type-63) · [Field](#type-64) · [Finding](#type-65) · [GameData](#type-66) · [GameText](#type-67) · [Patch](#type-68) · [Plan](#type-69) · [Profile](#type-70) · [Validation](#type-71)

<a id="type-58"></a>

### Mgs.Sdk.Addition

```csharp
Addition(string Catalog, int From, int Id, Dictionary<string, string> Fields)
Dictionary<string, string> Fields { get; init; }
int From { get; init; }
int Id { get; init; }
override bool Equals(object? obj)
override int GetHashCode()
override string ToString()
static bool operator !=(Addition? left, Addition? right)
static bool operator ==(Addition? left, Addition? right)
string Catalog { get; init; }
virtual Addition <Clone>$()
virtual bool Equals(Addition? other)
void Deconstruct(out string Catalog, out int From, out int Id, out Dictionary<string, string> Fields)
```

<a id="type-59"></a>

### Mgs.Sdk.Catalog

```csharp
Catalog(string name, GameText text)
Entry Get(int id)
IReadOnlyDictionary<int, Entry> Entries { get; }
string Name { get; }
```

<a id="type-60"></a>

### Mgs.Sdk.Change

```csharp
Change(string File, string Before, string After)
override bool Equals(object? obj)
override int GetHashCode()
override string ToString()
static bool operator !=(Change? left, Change? right)
static bool operator ==(Change? left, Change? right)
string After { get; init; }
string Before { get; init; }
string File { get; init; }
virtual Change <Clone>$()
virtual bool Equals(Change? other)
void Deconstruct(out string File, out string Before, out string After)
```

<a id="type-61"></a>

### Mgs.Sdk.Doctor

```csharp
static List<Finding> Run(string game, Profile profile, string? sdk = null)
```

<a id="type-62"></a>

### Mgs.Sdk.Edit

```csharp
Edit(string File, string Expected, string Value, int? Id = null, string? Key = null, int? Line = null)
int? Id { get; init; }
int? Line { get; init; }
override bool Equals(object? obj)
override int GetHashCode()
override string ToString()
static bool operator !=(Edit? left, Edit? right)
static bool operator ==(Edit? left, Edit? right)
string Expected { get; init; }
string File { get; init; }
string Value { get; init; }
string? Key { get; init; }
virtual Edit <Clone>$()
virtual bool Equals(Edit? other)
void Deconstruct(out string File, out string Expected, out string Value, out int? Id, out string? Key, out int? Line)
```

<a id="type-63"></a>

### Mgs.Sdk.Entry

```csharp
Entry(int Id, int Line, IReadOnlyList<Field> Fields)
Field Get(string key)
IReadOnlyList<Field> Fields { get; init; }
int Id { get; init; }
int Line { get; init; }
override bool Equals(object? obj)
override int GetHashCode()
override string ToString()
static bool operator !=(Entry? left, Entry? right)
static bool operator ==(Entry? left, Entry? right)
virtual Entry <Clone>$()
virtual bool Equals(Entry? other)
void Deconstruct(out int Id, out int Line, out IReadOnlyList<Field> Fields)
```

<a id="type-64"></a>

### Mgs.Sdk.Field

```csharp
Field(int Line, string Key, string Value)
int Line { get; init; }
override bool Equals(object? obj)
override int GetHashCode()
override string ToString()
static bool operator !=(Field? left, Field? right)
static bool operator ==(Field? left, Field? right)
string Key { get; init; }
string Value { get; init; }
virtual Field <Clone>$()
virtual bool Equals(Field? other)
void Deconstruct(out int Line, out string Key, out string Value)
```

<a id="type-65"></a>

### Mgs.Sdk.Finding

```csharp
Finding(string Level, string Code, string Subject, string Message)
override bool Equals(object? obj)
override int GetHashCode()
override string ToString()
static bool operator !=(Finding? left, Finding? right)
static bool operator ==(Finding? left, Finding? right)
string Code { get; init; }
string Level { get; init; }
string Message { get; init; }
string Subject { get; init; }
virtual Finding <Clone>$()
virtual bool Equals(Finding? other)
void Deconstruct(out string Level, out string Code, out string Subject, out string Message)
```

<a id="type-66"></a>

### Mgs.Sdk.GameData

```csharp
GameData(string game, Profile profile)
GameText Read(string path)
IReadOnlyDictionary<string, Catalog> Catalogs { get; }
Profile Profile { get; }
int CheckTexts()
static IReadOnlyList<string> Names { get; }
string Game { get; }
string Root { get; }
string? AssemblyHash { get; }
```

<a id="type-67"></a>

### Mgs.Sdk.GameText

```csharp
GameText(byte[] bytes)
byte[] Bytes()
int Count { get; }
string EncodingName { get; }
string this[int line] { get; }
```

<a id="type-68"></a>

### Mgs.Sdk.Patch

```csharp
Addition[]? Additions { get; init; }
Edit[] Edits { get; init; }
Patch(string Profile, Edit[] Edits, Addition[]? Additions = null)
Plan Preview(GameData game)
override bool Equals(object? obj)
override int GetHashCode()
override string ToString()
static Patch Load(string file)
static bool operator !=(Patch? left, Patch? right)
static bool operator ==(Patch? left, Patch? right)
string Profile { get; init; }
virtual Patch <Clone>$()
virtual bool Equals(Patch? other)
void Deconstruct(out string Profile, out Edit[] Edits, out Addition[]? Additions)
```

<a id="type-69"></a>

### Mgs.Sdk.Plan

```csharp
IReadOnlyList<Change> Changes { get; }
static Plan Restore(GameData game, string backup)
void Export(string destination)
void Install(string backup)
```

<a id="type-70"></a>

### Mgs.Sdk.Profile

```csharp
Extern = 0
Profile()
RealismMod = 1
```

<a id="type-71"></a>

### Mgs.Sdk.Validation

```csharp
static IEnumerable<string> Issues(GameData game)
```
