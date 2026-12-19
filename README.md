<h1 align="center">MTSXLoader</h1>

<p align="center">
  Загрузчик модов для <strong>Mad Games Tycoon 2</strong> на Windows
</p>

<p align="center">
  <a href="https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/v0.28.1"><img alt="MTSXLoader 0.28.1" src="https://img.shields.io/badge/MTSXLoader-0.28.1-2563eb?style=flat-square"></a>
  <img alt="Steam Build 20855306" src="https://img.shields.io/badge/Steam-20855306-24364b?style=flat-square">
  <a href="#моды"><img alt="10 модов" src="https://img.shields.io/badge/%D0%9C%D0%BE%D0%B4%D1%8B-10-0f766e?style=flat-square"></a>
</p>

<p align="center">
  <strong><a href="https://github.com/AlphaZero-developer/MTSXLoader/releases/download/v0.28.1/MTSXLoader-0.28.1.zip">Скачать MTSXLoader 0.28.1 для Windows (.zip)</a></strong>
  <br>
  <a href="#установка">Установка</a> · <a href="#моды">Моды</a> · <a href="#управление">Управление</a> · <a href="https://github.com/AlphaZero-developer/MTSXLoader/releases">Все релизы</a>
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
| [**More Logo**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/MoreLogo-v1.0.0) | 1.0.0 | Добавляет [100 логотипов студий](docs/MoreLogo/gallery.png) без надписей. | [Отдельно](docs/MoreLogo.md) |

Для сетевой партии установите одинаковые версии Countries, BetterSpeed и MarketEvents у всех участников, если используете эти моды. Для сохранений с ГДР оставь включёнными Countries и CountryEras.

## Установка

В исходниках 0.29.0 появился [установщик для Windows](docs/Setup.md).
Его можно собрать в PowerShell 7 командой `./Build-Setup.ps1 -Game $game`,
где `$game` указывает папку игры. Распакуй архив из artifacts и запусти Mgs.Setup.exe.
Для запуска установщика достаточно .NET Framework 4.7.2.
Порядок установки из ранее опубликованного архива 0.28.1 приведён ниже.

[Справочник SDK](docs/SDK.html) открывается локально в браузере.
[WeeklyReport](examples/WeeklyReport/WeeklyReport.cs) показывает применение событий
OnStudioWeek и OnSales. Сборка примера выполняется из корня исходников
командой `dotnet build examples/WeeklyReport -c Release`.

> [!IMPORTANT]
> Проверенная конфигурация — **Windows, Steam Build 20855306, RealismMod, Unity 2022.3.2f1**. Установщик сверяет хеш игровой сборки. Поддержка других сборок в этом выпуске не заявлена.

Понадобятся **PowerShell 7** и **.NET 11**. Для фоновой проверки обновлений нужен также **.NET Framework 4.7.2** или новее.

1. Закрой игру. Скачай [MTSXLoader-0.28.1.zip](https://github.com/AlphaZero-developer/MTSXLoader/releases/download/v0.28.1/MTSXLoader-0.28.1.zip) и распакуй архив вне папки игры.
2. Открой PowerShell 7 в папке с `Install-Native.ps1`. Подставь свой путь к игре и проверь план установки.

   ```powershell
   $game = 'D:\SteamLibrary\steamapps\common\Mad Games Tycoon 2'
   ./Install-Native.ps1 -Game $game
   ```

3. Если путь и список изменений верны, выполни в том же окне команду установки.

   ```powershell
   ./Install-Native.ps1 -Game $game -Apply
   ```

4. Запусти игру через Steam. Под «Настройками» появится кнопка «Моды».

**Сохрани файл `MgsNative/original.bin`** до удаления загрузчика. В нём хранится исходная библиотека `Assembly-CSharp.dll`.

## Управление

В таблице «Моды» нажми заголовок для сортировки. Повторное нажатие меняет порядок.
В списке видно девять строк, остальные доступны при прокрутке.
«При запуске» показывает выбор для следующего запуска игры.
Перезапусти игру после включения или отключения мода.

В сборке из исходников 0.28.2 проверка версий выполняется при запуске игры.
Таблица сохраняет результат до выхода из игры. В выпусках с версии 0.28.1
кнопка «Проверить версии» сравнивает версии файлов с подписанным каталогом MTSX.
«Нет данных» означает, что для мода нет подтверждённой версии.
Кнопка не устанавливает обновлений.

Чтобы вручную обновить уже установленный загрузчик до 0.28.1, закрой игру,
распакуй ZIP и проверь план обновления перед применением.

```powershell
./Install-Native.ps1 -Game $game -Upgrade
./Install-Native.ps1 -Game $game -Upgrade -Apply
```

<details>
<summary><strong>Как добавить мод</strong></summary>

Закрой игру и открой релиз нужного мода из [таблицы](#моды). Если в архиве есть папка `mods`, распакуй её в корень игры. Если в архиве только папка мода, помести её внутрь `mods`. Например, файл PerkFilter должен оказаться в `mods/PerkFilter/PerkFilter.mgs.dll`.

**MarketEvents** устанавливается отдельно из папки с установщиком загрузчика. Здесь и далее `$game` — путь из [шага установки](#установка).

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

Если установлен MTSXLoader 0.21.0 или новее и обновления включены, дождись главного меню, закрой игру и запусти её снова. Нужны доступ к GitHub и права на запись в папку игры.

Помощник сравнивает установленные версии с [каталогом](updates.txt), проверяет подписи и контрольные суммы, а после выхода заменяет файлы. Отключённые и изменённые вручную моды пропускаются. Для обновления EnginePort и PerkFilter нужен [MTSXUpdater 1.4.0](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/MTSXUpdater-v1.4.0) или новее. Для Live Market нужен [MTSXUpdater 1.5.0](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/MTSXUpdater-v1.5.0) или новее. Обновляется DLL, оба каталога сохраняются.

Журнал проверок — `MgsNative/update.log`. [Как работают проверка подписей, резервные копии и восстановление](docs/Updater.md).

</details>

<details>
<summary><strong>Как удалить загрузчик или перейти с SDK 0.20.0</strong></summary>

Закрой игру. Если установлен MarketEvents, сначала выполни в папке с установщиком нового выпуска команду удаления мода.

```powershell
./Install-MarketEvents.ps1 -Game $game -Uninstall -Apply
```

Затем удали загрузчик. Эту же команду используй перед переходом с SDK 0.20.0.

```powershell
./Install-Native.ps1 -Game $game -Uninstall -Apply
```

Установщик проверит изменения файлов и восстановит `Assembly-CSharp.dll` из `MgsNative/original.bin`.

</details>

<details>
<summary><strong>Как собрать проект из исходников</strong></summary>

В корне репозитория укажи путь к установленной игре в переменной `$game` и запусти сборку.

```powershell
./Build.ps1 -Game $game
```

Игровые библиотеки берутся из локальной установки. Лицензии на флаги, данные Unicode и Mono.Cecil находятся в [docs](docs).

</details>
