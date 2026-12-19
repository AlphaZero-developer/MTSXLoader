# MGS SDK 0.21.0

[Скачать SDK](https://github.com/AlphaZero-developer/MTSXLoader/releases/download/v0.29.1/MGS-SDK-0.21.0.zip) · [Справочник API](Reference.md) · [HTML с поиском](https://github.com/AlphaZero-developer/MTSXLoader/releases/download/v0.29.1/SDK.html)

[Выбор инструментов](#start) · [Первый мод](#first) · [Установка и откат](#setup) · [События](#events) · [Снимок студии](#snapshot) · [Рецепты C#](#recipes) · [Изменение данных](#data) · [Конфликты](#conflicts) · [Диагностика](#errors)

<a id="start"></a>

[Быстрый старт SDK с примером WeeklyReport](../README.md#быстрый-старт-sdk)

## Разработка модов

| Задача | С чего начать |
| --- | --- |
| Поставить готовый мод | [MTSX Installer и каталог mods](#setup) |
| Реагировать на продажи, выпуск и смену недели | [Мод C# на Mgs.ModApi 0.21](#first) |
| Менять цены, жанры и локализацию в файлах | [Mgs.Sdk 0.21 и CLI](#data) |
| Задать поведение без компиляции | XML-пакет *.mgs.xml. Примеры в папке examples |

В этом выпуске добавлены снимок студии, события продаж, проверка конфликтов и установщик для Windows. Моды с новым API требуют обновления **обеих** библиотек, Mgs.Player и Mgs.ModApi. Для старых модов новые свойства необязательны. Формат сохранений прежний.

<a id="first"></a>

## Первый мод за один пример

WeeklyReport записывает в журнал выручку игр твоей студии на рынке и один раз сообщает о 10 000 проданных копий каждой игры. Открой `examples/WeeklyReport/WeeklyReport.cs`.

```csharp
using System.Linq;
using Mgs.ModApi;

public sealed class WeeklyReport : Mod
{
    public override string Id => "examples.weekly";

    public override void Load(Context c)
    {
        c.OnStudioWeek = studio =>
        {
            var games = studio.Games.Where(g => g.Developer == studio.CompanyId);
            long revenue = games.Sum(g => g.Revenue);
            c.Log($"year={studio.Date.Year} games={games.Count()} revenue={revenue}");
        };
        c.OnSales = game =>
        {
            if (game.Developer != c.Company?.Id || game.Sales < 10000) return;
            string key = "milestone." + game.Id;
            if (c.Get(key) == "1") return;
            c.Set(key, "1");
            c.Log($"game={game.Id} sales>=10000");
        };
    }
}
```

Класс наследует `Mod`. Сохраняй постоянный `Id` между версиями. В `Load` зарегистрируй обработчики. Состояние партии читай уже внутри них. Сумма выручки накопительная и охватывает только игры, которые сейчас на рынке.

### Сборка и запуск

1. Установи .NET SDK для разработки. Пример проверен с SDK 11. Проект мода рассчитан на netstandard2.0.
2. Выполни из корня SDK команду `dotnet build examples/WeeklyReport -c Release`.
3. Закрой игру. Скопируй только `WeeklyReport.mgs.dll` из `examples/WeeklyReport/bin/Release/netstandard2.0/` в новую папку `mods/WeeklyReport/` рядом с EXE игры. Если папка уже есть, сначала проверь её содержимое.
4. Запусти одиночную партию. После смены недели открой `MgsDiagnostics/session.log`. Ищи идентификатор `examples.weekly`.

В тестовой студии с одной игрой и выручкой 55 555 проверяется строка

```text
examples.weekly: year=2001 games=1 revenue=55555
```

Для своего проекта измени `AssemblyName`, имя класса и `Id`. Расширение сборки должно оставаться `.mgs.dll`. Не поставляй библиотеки игры вместе с модом.

<a id="setup"></a>

## Установка и откат

На Windows 11 x64 следуй [инструкции MTSX Installer](MTSXInstaller.md).

Для прежнего установщика распакуй папку Setup целиком, запусти `Mgs.Setup.exe` и выбери EXE игры. Требуется .NET Framework 4.7.2 или новее. Для установки PowerShell и .NET 11 не нужны.

Закрой игру. Нажми «Проверить установку», сверь список изменений и нажми «Применить». Для возврата последней операции выбери «Проверить откат». Если после установки изменились файлы, сначала выясни причину. Не удаляй original.bin и setup-*.undo.

Проверено на Steam 20855306 с RealismMod и Unity 2022.3.2f1 x86. Для других сборок Unity 2022.3 x86 проверяются сигнатуры и места подключения. Незнакомая сборка требует подтверждения. Статическая проверка не гарантирует работу в игре.

В главном меню открой «Моды». Столбец «При запуске» показывает выбор на следующий запуск. Фактическую загрузку проверяй по журналу. Проверка версий выполняется в фоне.

<a id="events"></a>

## Когда вызывается код

| Обработчик | Момент и данные |
| --- | --- |
| Load(Context) | Один раз при регистрации. Опиши команды и схему состояния. |
| OnEvent | NewGame, Loaded, Saving, WeekChanged, Converted, GameReleased. При NewGame и Loaded очисти локальный кэш. Для Loaded и Saving поле Id задаёт слот. |
| OnStudioWeek | Смена наблюдаемой даты после первого кадра. Один общий снимок перед WeekChanged. Пропущенные недели отдельно не воспроизводятся. |
| OnRelease | Выход игры. Доступны разработчик, издатель, жанр, тема и оценка. |
| OnSales | После расчёта продаж игры, оставшейся на рынке, кроме издательских предложений. Возможны повторы в одну неделю. При подсчёте прироста вычитай прошлое значение. |
| OnTransaction | Сумма, направление, категория и баланс после операции. |
| WorkFactor | Частый вызов. Верни множитель 0,1...5. Итоговый множитель ограничен диапазоном 0,05...10. |
| Unload() | Освободи внешние ресурсы и собственные подписки. Учитывай неполную инициализацию. |

<a id="snapshot"></a>

## Снимок студии

`c.CaptureStudio()` вызывай на игровом потоке. Вне активного одиночного офиса результат может быть `null`. Чтение копирует данные. Не запрашивай снимок для каждого сотрудника. Для еженедельной логики используй `OnStudioWeek`.

| StudioSnapshot | Что содержит |
| --- | --- |
| CompanyId, Date | ID студии, Year, Month, Week. Используй ID вместо позиции в массиве. |
| Trends, GlobalEvent | Жанр, тема, антитренды, оставшиеся недели. У события есть Id и Weeks. |
| Rooms | Id, Type, Name и TaskId. Для состава отдела смотри Departments.Rooms(). |
| Games | Игры на рынке. Sales в копиях, Revenue до вычета затрат, Marketing отдельно. Все три накопительные. |
| Engines | Открытые движки, владелец, выручка и рыночное доминирование. |
| Platforms | Открытые платформы, владелец, Units, Share, Revenue. Доля передаётся в исходной шкале игры. |

Снимок доступен только для чтения. Для действий используй сервисы Context. При повторном входе в партию запроси свежие данные.

<a id="recipes"></a>

## Рецепты C#

Методы взяты из `examples/WeeklyReport/Recipes.cs`. Для проверки вызови нужный метод внутри Load, например `Recipes.Staff(c);`. Присваивание второго обработчика свойству заменяет первый в пределах твоего контекста.

### Поднять мотивацию в выбранном отделе

Команда затронет сотрудников с мотивацией ниже 60. В журнал попадёт количество реально изменённых сотрудников.

```csharp
internal static void Staff(Context c)
{
    c.RoomAction("Поддержать команду", room =>
    {
        var department = Department.Single(room);
        int changed = c.Departments?.Motivate(department, 5, below: 60) ?? 0;
        c.Log($"employees={changed}");
    });
}
```

### Повысить цену успешной игры NPC

Для разных форматов действуют разные пределы цены. При выходе за допустимую границу сохраняй предложенное значение.

```csharp
internal static void Pricing(Context c)
{
    c.SetPrice = (game, price) =>
    {
        int target = game.Review >= 90 ? price + 1 : price;
        return game.Allows(target) ? target : price;
    };
}
```

### Учитывать поступления от продаж

```csharp
internal static void Budget(Context c)
{
    c.OnTransaction = item =>
    {
        if (item.IsIncome && item.Code == (int)Income.GameSales)
            c.Log($"sales={item.Amount} balance={item.Balance}");
    };
}
```

### Восстановить счётчик при загрузке партии

Данные хранятся рядом с сохранением в *.sav.mgs.xml. Ключи изолированы по Id мода. Схема начинается с 1. При переходе на 2 перенеси прежнее имя ключа. Ошибка миграции приостанавливает мод и зависящие от него пакеты для этого слота.

```csharp
internal static void Saves(Context c)
{
    c.SaveSchema(2, (from, state) =>
    {
        if (from == 1) state.Rename("hits", "releases");
    });
    c.OnRelease = game =>
    {
        if (game.Developer != c.Company?.Id) return;
        int.TryParse(c.Get("releases"), out var count);
        c.Set("releases", (count + 1).ToString());
    };
}
```

### Вынести расчёт за пределы игрового потока

В фоновую функцию передавай только скопированные данные. Обращайся к игре из apply. На всю среду доступно восемь незавершённых заданий. Допустимый тайм-аут от 10 до 120000 мс. Учитывай отмену при смене партии.

```csharp
internal static void Ranking(Context c)
{
    c.OnStudioWeek = snapshot =>
    {
        bool queued = c.Background(token =>
        {
            token.ThrowIfCancellationRequested();
            var top = snapshot.Games.OrderByDescending(g => g.Sales).FirstOrDefault();
            return Task.FromResult(top.Name);
        }, name => c.Log(name ?? "No releases"));
        if (!queued) c.Log("Queue full");
    };
}
```

<a id="data"></a>

## Экспорт изменения данных

В `examples/realism.json` цена жанра с ID 0 меняется только при совпадении исходного значения.

```json
{
  "Profile": "RealismMod",
  "Edits": [
    { "File": "Text/DATA/Genres.txt", "Id": 0, "Key": "PRICE", "Expected": "30000", "Value": "25000" }
  ]
}
```

В распакованном SDK укажи корень игры. Последняя команда пишет в новый каталог вне Steam.

```powershell
$game = 'D:\SteamLibrary\steamapps\common\Mad Games Tycoon 2'
./cli/Mgs.Cli.exe preview $game RealismMod examples/realism.json
./cli/Mgs.Cli.exe export $game RealismMod examples/realism.json ./genre-export
```

Профили Extern и RealismMod независимы. При несовпадении Expected проверь профиль, ID и ключ. Не меняй порядок строк в построчных переводах. Для библиотечного вызова используй GameData, Patch.Load, Patch.Preview и Plan.Export.

<a id="conflicts"></a>

## Зависимости и конфликты

Пример свойств класса Mod. Указывай только реальные зависимости. Каждая строка может использоваться отдельно.

```csharp
public override IEnumerable<string> Requires => new[] { "market.core" };
public override IEnumerable<string> Conflicts => new[] { "old.prices" };
public override IEnumerable<string> Exclusive => new[] { "npc.pricing" };
```

Requires задаёт порядок загрузки. Conflicts проверяется в обе стороны. Первый успешно зарегистрированный мод занимает ключ Exclusive. Другой претендент получит отказ до Load. Согласуй имя ключа с другими авторами. Сравнение без учёта регистра. Допустимы латинские буквы, цифры, точка, дефис и подчёркивание, длина от 1 до 96.

Изоляция действует внутри API. DLL выполняются в процессе игры с правами пользователя. Загрузчик не предотвращает прямой доступ сторонней DLL к Unity, файлам и памяти процесса.

<a id="errors"></a>

## Если мод не работает

| В журнале | Что проверить |
| --- | --- |
| SKIP / SAFE_MODE | Файл .disabled, disabled.flag в папке или mods/safe-mode.flag. |
| REJECT | Ищи причину в reason. Проверь версию API, зависимости, конфликтующий ID и owner. |
| DISABLED | Ищи callback и тип исключения. Исправь обработчик и перезапусти игру. |
| SUSPENDED | Проверь схему и зависимости конкретного слота. Сохрани обе части сохранения. |
| Нет данных | Нет подтверждённой версии в каталоге. Проверь offline.flag и доступ к сети. |
