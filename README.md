<h1 align="center">MTSXLoader</h1>

В этой ветке доступен [MTSX Installer для Windows 11 x64](docs/MTSXInstaller.md).
Команда `./tools/Installer/Build.ps1 -Game $game` собирает два EXE в `artifacts`.
В комплект входит локальная версия MTSXLoader 0.29.1.

<p align="center">
  Загрузчик модов для <strong>Mad Games Tycoon 2</strong> на Windows
</p>

<p align="center">
  <a href="https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/v0.29.0"><img alt="MTSXLoader 0.29.0" src="https://img.shields.io/badge/MTSXLoader-0.29.0-2563eb?style=flat-square"></a>
  <img alt="Steam Build 20855306" src="https://img.shields.io/badge/Steam-20855306-24364b?style=flat-square">
  <a href="#моды"><img alt="10 модов" src="https://img.shields.io/badge/%D0%9C%D0%BE%D0%B4%D1%8B-10-0f766e?style=flat-square"></a>
</p>

<p align="center">
  <strong><a href="https://github.com/AlphaZero-developer/MTSXLoader/releases/download/v0.29.0/MGS-Setup-0.29.0.zip">Скачать установщик MTSXLoader 0.29.0 для Windows (.zip)</a></strong>
  <br>
  <a href="docs/SDK.md">Документация SDK</a> · <a href="#установка">Установка</a> · <a href="#моды">Моды</a> · <a href="#управление">Управление</a> · <a href="https://github.com/AlphaZero-developer/MTSXLoader/releases">Все релизы</a>
</p>

## Зачем нужен MTSXLoader

Установи загрузчик один раз и запускай игру через Steam как обычно. В комплекте уже есть автоматизация аддонов, расширенный выбор стран и исторические флаги. Ещё семь модов можно добавить по отдельности.

- **Таблица модов.** В главном меню открой «Моды», чтобы сравнить версии и выбрать, что загрузится при следующем запуске.
- **Можно отключить один мод или сразу все.** Для отдельного мода нажми «Отключить» в таблице. Для всех модов доступен безопасный режим.
- **Компоненты обновляются независимо.** MTSXUpdater проверяет подписи файлов и устанавливает обновления после выхода из игры.
- **Можно вернуться к исходной сборке.** Установщик сохраняет копию игровой библиотеки и восстанавливает её при удалении загрузчика.

## Моды

Нажми на название мода, чтобы открыть его релиз. В последнем столбце указано, как его установить.

| Мод | Версия | Что меняется в игре | Установка |
| :--- | :--- | :--- | :--- |
| [**AutoAddons**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/AutoAddons-v1.0.0) | 1.0.0 | Создаёт и выпускает платные аддоны по образцу первого. Сохраняет очередь между запусками. Только для одиночной игры. | В комплекте |
| [**Countries**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/Countries-v1.2.0) | 1.2.0 | Даёт выбор из 250 стран и территорий с флагами, поиском и сортировкой, в том числе в лобби. | [В комплекте](docs/Countries.md) |
| [**CountryEras**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/CountryEras-v1.3.0) | 1.3.0 | Меняет названия и флаги стран по игровому году. Например, до 1990 года можно выбрать ФРГ или ГДР. | [В комплекте](docs/Countries.md#countryeras) |
| [**Live Market**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/LiveMarket-v1.1.0) | 1.1.0 | Добавляет на старте игры конкурентов, историю франшиз и анонсы ближайших релизов. | [Отдельно](docs/LiveMarket.md) |
| [**EnginePort**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/EnginePort-v1.0.0) | 1.0.0 | Позволяет перенести движок на другую совместимую платформу, даже если новых функций пока нет. | [Отдельно](docs/EnginePort.md#engineport) |
| [**PerkFilter**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/PerkFilter-v1.0.0) | 1.0.0 | Ищет кандидатов по перку и профессии. Кнопка «Все» выбирает только тех, кто прошёл фильтр. | [Отдельно](docs/EnginePort.md#perkfilter) |
| [**BetterSpeed**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/BetterSpeed-v1.1.0) | 1.1.0 | Добавляет скорости ×5, ×10 и ×25 в одиночной и сетевой игре. | [Отдельно](docs/BetterSpeed.md) |
| [**Currencies**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/Currencies-v1.2.0) | 1.2.0 | Подбирает валюту по стране студии и дате. Вручную можно выбрать одну из 18 валют. | [Отдельно](docs/Currencies.md) |
| [**MarketEvents**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/MarketEvents-v1.1.0) | 1.1.0 | В 1991 году снижает недельный спрос на игры российских студий на 70%. Кризис затрагивает и конкурентов. | [Через скрипт](docs/MarketEvents.md) |
| [**More Events**](docs/MoreEvents.md) | 1.0.0 | 50 событий для одиночной кампании. Меняют штат, бюджет, проекты и сроки конкурентов. | [Сборка и установка](docs/MoreEvents.md) |
| [**More Logo**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/MoreLogo-v1.0.0) | 1.0.0 | Добавляет [100 логотипов студий](docs/MoreLogo/gallery.png) без надписей. | [Отдельно](docs/MoreLogo.md) |

Для сетевой партии установите одинаковые версии Countries, BetterSpeed и MarketEvents у всех участников, если используете эти моды. Для сохранений с ГДР оставь включёнными Countries и CountryEras.

## Установка

1. Закрой игру и распакуй [MGS-Setup-0.29.0.zip](https://github.com/AlphaZero-developer/MTSXLoader/releases/download/v0.29.0/MGS-Setup-0.29.0.zip) вне папки Steam.
2. Запусти **Mgs.Setup.exe**. Нажми «Обзор…» и выбери файл Mad Games Tycoon 2.exe.
3. Нажми «Проверить установку», сверь список файлов и выбери «Применить».
4. Запусти игру через Steam и открой «Моды» под «Настройками».

Для обновления до 0.29.0 используй тот же установщик. Он обновляет загрузчик вместе с API.
Для возврата последней операции выбери «Проверить откат». [Совместимость и восстановление](docs/Setup.md).

Установщику нужен .NET Framework 4.7.2 или новее. Проверено на Windows x86, Steam 20855306,
RealismMod и Unity 2022.3.2f1. Для других сборок Unity 2022.3 x86 предусмотрена статическая проверка.

## Для авторов модов

[Руководство SDK 0.21](docs/SDK.md) · [Справочник API](docs/Reference.md) · [Скачать SDK](https://github.com/AlphaZero-developer/MTSXLoader/releases/download/v0.29.0/MGS-SDK-0.21.0.zip) · [HTML с поиском](https://github.com/AlphaZero-developer/MTSXLoader/releases/download/v0.29.0/SDK.html)

Пример [WeeklyReport](examples/WeeklyReport/WeeklyReport.cs) показывает подписку на события
`OnStudioWeek` и `OnSales`. Для сборки выполни `dotnet build examples/WeeklyReport -c Release`
из корня репозитория или распакованного SDK.

## Управление

В таблице «Моды» нажми заголовок для сортировки. Повторное нажатие меняет порядок.
В списке видно девять строк, остальные доступны при прокрутке.
«При запуске» показывает выбор для следующего запуска игры.
Перезапусти игру после включения или отключения мода.

Проверка версий выполняется при запуске игры. Результат сохраняется до выхода.
Кнопка «Проверить версии» сравнивает версии файлов с подписанным каталогом MTSX.
«Нет данных» означает, что для мода нет подтверждённой версии.
Кнопка не устанавливает обновлений.

<details>
<summary><strong>Как добавить мод</strong></summary>

Закрой игру и открой релиз нужного мода из [таблицы](#моды). Если в архиве есть папка `mods`, распакуй её в корень игры. Если в архиве только папка мода, помести её внутрь `mods`. Например, файл PerkFilter должен оказаться в `mods/PerkFilter/PerkFilter.mgs.dll`.

**MarketEvents** устанавливается отдельно из папки с установщиком загрузчика. Для команд PowerShell ниже нужна [сборка из исходников](#сборка-из-исходников). Переменная `$game` содержит путь к игре.

```powershell
./Install-MarketEvents.ps1 -Game $game -Apply
```

Внешние пакеты `*.mgs.xml` и `*.mgs.dll` размещай в отдельных папках внутри `mods`. DLL выполняются с правами текущего пользователя. Устанавливай моды только из доверенных источников.

</details>

<details>
<summary><strong>Как отключить мод, включить безопасный режим или остановить обновления</strong></summary>

Закрой игру и создай пустой файл по нужному пути относительно папки игры. Чтобы отменить действие, удали этот файл и запусти игру снова.

| Что сделать | Какой файл создать |
| --- | --- |
| Отключить один мод на примере AutoAddons | `mods/AutoAddons/disabled.flag` |
| Запустить игру в безопасном режиме | `mods/safe-mode.flag` |
| Отключить обновления только для Countries | `mods/Countries/offline.flag` |
| Отключить все проверки обновлений | `MgsNative/offline.flag` |

</details>

<details>
<summary><strong>Как обновить загрузчик и моды</strong></summary>

Для перехода на 0.29.0 скачай [установщик](#установка). Автоматическая проверка использует версии из подписанного каталога.

Помощник сравнивает установленные версии с [каталогом](updates.txt), проверяет подписи и контрольные суммы, а после выхода заменяет файлы. Отключённые и изменённые вручную моды пропускаются. Для обновления EnginePort и PerkFilter нужен [MTSXUpdater 1.4.0](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/MTSXUpdater-v1.4.0) или новее. Для Live Market нужен [MTSXUpdater 1.5.0](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/MTSXUpdater-v1.5.0) или новее. Обновляется DLL, оба каталога сохраняются.

Журнал проверок — `MgsNative/update.log`. [Как работают проверка подписей, резервные копии и восстановление](docs/Updater.md).

</details>

<details>
<summary><strong>Как удалить загрузчик или перейти с SDK 0.20.0</strong></summary>

Для отката установки через EXE используй [инструкцию](docs/Setup.md). Для старой установки через PowerShell собери проект из исходников и закрой игру. Если установлен MarketEvents, сначала выполни в папке с установщиком нового выпуска команду удаления мода.

```powershell
./Install-MarketEvents.ps1 -Game $game -Uninstall -Apply
```

Затем удали загрузчик. Эту же команду используй перед переходом с SDK 0.20.0.

```powershell
./Install-Native.ps1 -Game $game -Uninstall -Apply
```

Установщик проверит изменения файлов и восстановит `Assembly-CSharp.dll` из `MgsNative/original.bin`.

</details>

## Сборка из исходников

Понадобятся PowerShell 7, .NET SDK 11 и установленная игра. В корне репозитория выполни

```powershell
$game = 'D:\SteamLibrary\steamapps\common\Mad Games Tycoon 2'
./Build.ps1 -Game $game
./Build-Setup.ps1 -Game $game
dotnet run --project tests/Studio -c Release
```

Установщик появится в папке `artifacts`. Игровые библиотеки берутся из локальной установки.
Лицензии на флаги, данные Unicode и Mono.Cecil находятся в [docs](docs).
