<h1 align="center">MTSXLoader</h1>

<p align="center"><a href="README.md">English</a> · <strong>Русский</strong></p>

<p align="center">
  Загрузчик модов для <strong>Mad Games Tycoon 2</strong> на Windows
</p>

<p align="center">
  <a href="https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/installer-1.0.0-l10n"><img alt="MTSXLoader 0.29.1" src="https://img.shields.io/badge/MTSXLoader-0.29.1-2563eb?style=flat-square"></a>
  <img alt="Steam Build 20855306" src="https://img.shields.io/badge/Steam-20855306-24364b?style=flat-square">
  <a href="#моды"><img alt="12 модов" src="https://img.shields.io/badge/%D0%9C%D0%BE%D0%B4%D1%8B-12-0f766e?style=flat-square"></a>
</p>

<p align="center">
  <strong><a href="https://github.com/AlphaZero-developer/MTSXLoader/releases/download/installer-1.0.0-l10n/MTSXInstaller-Offline.exe">Скачать MTSX Installer для Windows 11 x64</a></strong>
  <br>
  <a href="https://github.com/AlphaZero-developer/MTSXLoader/releases/download/installer-1.0.0-l10n/MTSXInstaller.exe">Сетевая версия</a> · <a href="https://github.com/AlphaZero-developer/MTSXLoader/releases/download/installer-1.0.0-l10n/MGS-SDK-0.21.0.zip">Скачать SDK для разработки</a> · <a href="docs/SDK.md">Документация</a>
</p>

## Установка

Установщик учитывает языковые предпочтения Windows. Над выбором темы доступны **Системный**, **Русский** и **English**. Язык можно поменять без перезапуска.

1. Закрой Mad Games Tycoon 2 и запусти [MTSXInstaller-Offline.exe](https://github.com/AlphaZero-developer/MTSXLoader/releases/download/installer-1.0.0-l10n/MTSXInstaller-Offline.exe).
2. Проверь найденную папку игры и нажми «Продолжить». Если загрузчик уже есть, выбери «Изменить компоненты».
3. Выбери моды, нажми «Проверить план», затем «Установить». В конце нажми «Запустить игру».

Все 12 модов входят в автономный EXE. Сетевой вариант загружает часть выбранных файлов с GitHub.
Для игры не нужны команды, Rust, Visual Studio или .NET SDK.
[Поиск игры, восстановление и откат](docs/MTSXInstaller.md) · [Список модов](#моды)

## Быстрый старт SDK

1. [Скачай MGS SDK 0.21.0](https://github.com/AlphaZero-developer/MTSXLoader/releases/download/installer-1.0.0-l10n/MGS-SDK-0.21.0.zip) и распакуй ZIP в отдельную папку вне Steam.
2. Для разработки на C# установи .NET SDK (проверено с 11). Открой терминал в папке с README.md из архива и собери пример.

   ```console
   dotnet build examples/WeeklyReport -c Release
   ```

3. Установи загрузчик по инструкции выше. Закрой игру и создай рядом с EXE игры папку `mods/WeeklyReport`.
4. Скопируй туда только `examples/WeeklyReport/bin/Release/netstandard2.0/WeeklyReport.mgs.dll`.
   Запусти игру и проверь WeeklyReport в главном меню «Моды».

[Первый мод](docs/SDK.md#first) · [Справочник API](docs/Reference.md) · [HTML с поиском](https://github.com/AlphaZero-developer/MTSXLoader/releases/download/installer-1.0.0-l10n/SDK.html)

В архиве SDK сохранена прежняя папка Setup. Для Windows 11 используй MTSX Installer.
Для новых функций экономики бери [исходники API](src/Runtime/Api/Economy) из репозитория.

## Зачем нужен MTSXLoader

Установи загрузчик один раз и запускай игру через Steam как обычно. В комплекте уже есть автоматизация аддонов, расширенный выбор стран и исторические флаги. Ещё девять модов можно добавить по отдельности.

- **Таблица модов.** В главном меню открой «Моды», чтобы сравнить версии и выбрать, что загрузится при следующем запуске.
- **Можно отключить один мод или сразу все.** Для отдельного мода нажми «Отключить» в таблице. Для всех модов доступен безопасный режим.
- **Компоненты обновляются независимо.** MTSXUpdater проверяет подписи файлов и устанавливает обновления после выхода из игры.
- **Можно вернуться к исходной сборке.** Установщик сохраняет копию игровой библиотеки и восстанавливает её при удалении загрузчика.

## Моды

MTSX Installer 1.0.0 ставит AutoAddons и PerkFilter 1.0.0. После выхода из игры помощник обновляет их до 1.1.0. Все моды можно выбрать в окне «Компоненты».

| Мод | Версия | Что меняется в игре | Набор |
| :--- | :--- | :--- | :--- |
| [**AutoAddons**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/AutoAddons-v1.1.0) | 1.1.0 | Создаёт и выпускает платные аддоны по образцу первого. В сети очередь действует один сеанс, в одиночной игре сохраняется. | Рекомендуемый |
| [**Countries**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/Countries-v1.2.0) | 1.2.0 | Даёт выбор из 250 стран и территорий с флагами, поиском и сортировкой, в том числе в лобби. | Рекомендуемый |
| [**CountryEras**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/CountryEras-v1.3.0) | 1.3.0 | Меняет названия и флаги стран по игровому году. Например, до 1990 года можно выбрать ФРГ или ГДР. | Рекомендуемый |
| **Live Market** | 1.1.1 | Добавляет на старте игры конкурентов, историю франшиз и анонсы ближайших релизов. | По выбору |
| [**EnginePort**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/EnginePort-v1.0.0) | 1.0.0 | Позволяет перенести движок на другую совместимую платформу, даже если новых функций пока нет. | По выбору |
| [**PerkFilter**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/PerkFilter-v1.1.0) | 1.1.0 | Фильтрует кандидатов по перку и профессии локально в одиночной и сетевой игре. Кнопка «Все» выбирает только тех, кто прошёл фильтр. | По выбору |
| [**BetterSpeed**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/BetterSpeed-v1.1.0) | 1.1.0 | Добавляет скорости ×5, ×10 и ×25 в одиночной и сетевой игре. | По выбору |
| **Currencies** | 1.3.0 | Подбирает валюту по стране студии и дате. Вручную можно выбрать одну из 18 валют. | По выбору |
| **MarketEvents** | 1.2.0 | В 1991 году снижает недельный спрос на игры российских студий на 70%. Кризис затрагивает и конкурентов. | По выбору |
| [**Competition**](examples/Competition) | 1.3.0 (альфа) | Моделирует конкуренцию за спрос и добавляет аналитику продаж. Баланс может измениться. | По выбору |
| [**More Events**](docs/MoreEvents.md) | 1.0.0 | 50 событий для одиночной кампании. Меняют штат, бюджет, проекты и сроки конкурентов. | По выбору |
| [**More Logo**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/MoreLogo-v1.0.0) | 1.0.0 | Добавляет [100 логотипов студий](docs/MoreLogo/gallery.png) без надписей. | По выбору |

Для сетевой партии установите одинаковые версии Countries, BetterSpeed и MarketEvents у всех участников, если используете эти моды. Для сохранений с ГДР оставь включёнными Countries и CountryEras.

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

Закрой игру, открой MTSX Installer и выбери «Изменить компоненты».
Отметь нужные моды, проверь план и подтверди установку. Это относится и к MarketEvents.
Снятие галочки сохраняет установленный мод. Для удаления используй «Удалить».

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

Для перехода на 0.29.1 скачай [установщик](#установка). Автоматическая проверка использует версии из подписанного каталога.

Помощник сравнивает установленные версии с [каталогом](updates.txt), проверяет подписи и контрольные суммы, а после выхода заменяет файлы. Отключённые и изменённые вручную моды пропускаются. Для обновления EnginePort и PerkFilter нужен [MTSXUpdater 1.4.0](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/MTSXUpdater-v1.4.0) или новее. Для Live Market нужен [MTSXUpdater 1.5.0](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/MTSXUpdater-v1.5.0) или новее. Обновляется DLL, оба каталога сохраняются.

Журнал проверок — `MgsNative/update.log`. [Как работают проверка подписей, резервные копии и восстановление](docs/Updater.md).

</details>

<details>
<summary><strong>Как удалить загрузчик или перейти с SDK 0.20.0</strong></summary>

В MTSX Installer нажми «Удалить» и выбери «Удалить весь загрузчик». Для отмены последнего изменения нажми «Откатить последнюю операцию». Для Mgs.Setup.exe используй [инструкцию](docs/Setup.md). Для старой установки через PowerShell собери проект из исходников и закрой игру. Если установлен MarketEvents, сначала выполни в папке с установщиком нового выпуска команду удаления мода.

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

[Сборка MTSX Installer на Rust и WinUI 3](docs/MTSXInstaller.md).

Для прежнего установщика понадобятся PowerShell 7, .NET SDK 11 и установленная игра. В корне репозитория выполни

```powershell
$game = 'D:\SteamLibrary\steamapps\common\Mad Games Tycoon 2'
./Build.ps1 -Game $game
./Build-Setup.ps1 -Game $game
dotnet run --project tests/Studio -c Release
```

Установщик появится в папке `artifacts`. Игровые библиотеки берутся из локальной установки.
Лицензии на флаги, данные Unicode и Mono.Cecil находятся в [docs](docs).
