<h1 align="center">MTSXLoader</h1>

<p align="center"><strong>English</strong> · <a href="README.ru.md">Русский</a></p>

<p align="center">
  A mod loader for <strong>Mad Games Tycoon 2</strong> on Windows
</p>

<p align="center">
  <a href="https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/installer-1.0.0-l10n"><img alt="MTSXLoader 0.29.1" src="https://img.shields.io/badge/MTSXLoader-0.29.1-2563eb?style=flat-square"></a>
  <img alt="Steam Build 20855306" src="https://img.shields.io/badge/Steam-20855306-24364b?style=flat-square">
  <a href="#mods"><img alt="12 mods" src="https://img.shields.io/badge/Mods-12-0f766e?style=flat-square"></a>
</p>

<p align="center">
  <strong><a href="https://github.com/AlphaZero-developer/MTSXLoader/releases/download/installer-1.0.0-l10n/MTSXInstaller-Offline.exe">Download MTSX Installer for Windows 11 x64</a></strong>
  <br>
  <a href="https://github.com/AlphaZero-developer/MTSXLoader/releases/download/installer-1.0.0-l10n/MTSXInstaller.exe">Online installer</a> · <a href="https://github.com/AlphaZero-developer/MTSXLoader/releases/download/installer-1.0.0-l10n/MGS-SDK-0.21.0.zip">Download the SDK</a> · <a href="docs/SDK.md">SDK guide (Russian)</a>
</p>

## Installation

The installer follows your Windows language preferences. Switch between **System**, **Русский** and **English** above the theme selector without restarting.

The offline installer includes all 12 mods. The online installer downloads some components from GitHub as needed. Players can install mods without a terminal, Rust, Visual Studio, or the .NET SDK.

1. Close Mad Games Tycoon 2 and run [MTSXInstaller-Offline.exe](https://github.com/AlphaZero-developer/MTSXLoader/releases/download/installer-1.0.0-l10n/MTSXInstaller-Offline.exe).
2. Check the game folder and select **Continue** (Продолжить). If MTSXLoader is already installed, select **Modify components** (Изменить компоненты).
3. Choose your mods, select **Review changes** (Проверить план), then **Install** (Установить).
4. Select **Launch game** (Запустить игру). You can launch the game through Steam as usual from now on.

[Browse all 12 mods](#mods) · [Game detection, repair, and rollback](docs/MTSXInstaller.en.md)

## What MTSXLoader does

- **Manage mods in the game.** Open **Mods** (Моды) from the main menu to compare versions and choose which mods load next time.
- **Troubleshoot startup problems.** Disable individual mods or use safe mode to start without any mods.
- **Update components independently.** MTSXUpdater verifies file signatures and installs updates after you exit the game.
- **Restore the original game files.** The installer backs up the game assembly and restores it when you uninstall the loader.

## Mods

MTSX Installer 1.0.0 ships AutoAddons and PerkFilter 1.0.0. The updater installs 1.1.0 after you exit the game. The recommended preset includes AutoAddons, Countries, and CountryEras. You can choose any of the 12 mods on the **Components** (Компоненты) screen.

| Mod | Version | What it does | Preset |
| :--- | :--- | :--- | :--- |
| [**AutoAddons**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/AutoAddons-v1.1.0) | 1.1.0 | Queue and publish paid add-ons using the first one as a template. Multiplayer queues last one session. Single-player queues persist across saves. | Recommended |
| [**Countries**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/Countries-v1.2.0) | 1.2.0 | Choose from 250 countries and territories with flags, search, and sorting, including in multiplayer lobbies. | Recommended |
| [**CountryEras**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/CountryEras-v1.3.0) | 1.3.0 | Country names and flags change over time. Before 1990, you can start in East or West Germany. | Recommended |
| **Live Market** | 1.1.1 | Start a new game with competitors already selling games, established franchises, and upcoming releases on the calendar. | Optional |
| [**EnginePort**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/EnginePort-v1.0.0) | 1.0.0 | Port an existing engine to another compatible platform without adding a new feature. | Optional |
| [**PerkFilter**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/PerkFilter-v1.1.0) | 1.1.0 | Filter job applicants locally by perk and profession in solo and multiplayer games. Select All applies only to matching candidates. | Optional |
| [**BetterSpeed**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/BetterSpeed-v1.1.0) | 1.1.0 | Adds 5×, 10×, and 25× speeds in single-player and multiplayer. | Optional |
| **Currencies** | 1.3.0 | Set the currency automatically by studio location and date, or choose from 18 currencies. | Optional |
| **MarketEvents** | 1.2.0 | In 1991, weekly demand for games from Russian studios drops by 70%. This also affects competitors. | Optional |
| [**Competition**](examples/Competition) | 1.3.0 (alpha) | Simulates competition for buyers and adds sales analytics. Balance may change during the alpha. | Optional |
| [**More Events**](docs/MoreEvents.md) | 1.0.0 | Adds 50 single-player events that affect staffing, budgets, projects, and competitors’ schedules. | Optional |
| [**More Logo**](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/MoreLogo-v1.0.0) | 1.0.0 | Adds [100 studio logos](docs/MoreLogo/gallery.png) without lettering. | Optional |

**Multiplayer.** If you use Countries, BetterSpeed, or MarketEvents, make sure all players have the same version of each mod in use.

**East Germany saves.** Keep both Countries and CountryEras enabled for saves started in East Germany.

## Managing mods

Open **Mods** (Моды) in the main menu. Click a column heading to sort, then click again to reverse the order. Scroll past the first nine rows to see more mods. The **On startup** (При запуске) column shows what will load next time. Restart the game after enabling or disabling a mod.

The game checks versions at startup and keeps the result for the session. **Check versions** (Проверить версии) compares local files with the signed MTSX catalog without installing updates. **No data** (Нет данных) means there is no verified version for that mod.

<details>
<summary><strong>Add or remove individual mods</strong></summary>

Close the game, open MTSX Installer, and select **Modify components** (Изменить компоненты). Select the mods you want, review the plan, and confirm the installation. This also works for MarketEvents.

Clearing a checkbox leaves an installed mod in place. To remove it, choose **Remove** (Удалить).

</details>

<details>
<summary><strong>Disable a mod, start in safe mode, or pause updates</strong></summary>

Close the game and create an empty file at the path shown below, relative to the game folder. To undo the change, delete that file and restart the game.

| Action | File to create |
| --- | --- |
| Disable one mod, such as AutoAddons | `mods/AutoAddons/disabled.flag` |
| Start in safe mode | `mods/safe-mode.flag` |
| Pause updates for Countries only | `mods/Countries/offline.flag` |
| Disable all update checks | `MgsNative/offline.flag` |

</details>

<details>
<summary><strong>Update the loader and mods</strong></summary>

Use the [installer](#installation) to upgrade to 0.29.1. Automatic updates follow the versions in the [signed catalog](updates.txt).

MTSXUpdater compares installed versions, verifies signatures and checksums, and replaces files after you exit the game. It skips disabled mods and files you have edited manually.

- EnginePort and PerkFilter require [MTSXUpdater 1.4.0](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/MTSXUpdater-v1.4.0) or later for automatic updates.
- Live Market requires [MTSXUpdater 1.5.0](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/MTSXUpdater-v1.5.0) or later. Only the DLL is updated. Both catalog files are preserved.

Check `MgsNative/update.log` for details. [Signature checks, backups, and recovery (Russian)](docs/Updater.md)

</details>

<details>
<summary><strong>Uninstall the loader, roll back a change, or migrate from SDK 0.20.0</strong></summary>

In MTSX Installer, select **Remove** (Удалить), then **Remove the entire loader** (Удалить весь загрузчик). To undo only the most recent change, select **Roll back the last operation** (Откатить последнюю операцию).

For installations made with `Mgs.Setup.exe`, follow the [legacy setup guide (Russian)](docs/Setup.md).

For older PowerShell installations, [build from source](#building-from-source), close the game, and set `$game` to your game folder. If MarketEvents is installed, remove it first using the scripts from the new build.

```powershell
./Install-MarketEvents.ps1 -Game $game -Uninstall -Apply
```

Then remove the loader. Run this command before migrating from SDK 0.20.0 as well.

```powershell
./Install-Native.ps1 -Game $game -Uninstall -Apply
```

The installer checks for file changes and restores `Assembly-CSharp.dll` from `MgsNative/original.bin`.

</details>

## SDK quick start

1. [Download MGS SDK 0.21.0](https://github.com/AlphaZero-developer/MTSXLoader/releases/download/installer-1.0.0-l10n/MGS-SDK-0.21.0.zip) and extract the ZIP outside your Steam folder.
2. Install the .NET SDK for C# development (tested with version 11). Open a terminal in the folder containing the SDK’s `README.md` and build the sample.

   ```console
   dotnet build examples/WeeklyReport -c Release
   ```

3. [Install MTSXLoader](#installation), close the game, and create a `mods/WeeklyReport` folder next to the game executable.
4. Copy only `examples/WeeklyReport/bin/Release/netstandard2.0/WeeklyReport.mgs.dll` into that folder. Launch the game and look for WeeklyReport under **Mods** (Моды) in the main menu.

[Your first mod (Russian)](docs/SDK.md#first) · [API reference](docs/Reference.md) · [Searchable HTML guide](https://github.com/AlphaZero-developer/MTSXLoader/releases/download/installer-1.0.0-l10n/SDK.html)

The SDK archive still includes the legacy `Setup` folder. On Windows 11, use MTSX Installer. For the new economy features, use the [Economy API source](src/Runtime/Api/Economy) in this repository.

## Building from source

[Build MTSX Installer with Rust and WinUI 3](docs/MTSXInstaller.en.md)

The legacy installer requires PowerShell 7, .NET SDK 11, and a local game installation. Adjust the game path and run these commands from the repository root.

```powershell
$game = 'D:\SteamLibrary\steamapps\common\Mad Games Tycoon 2'
./Build.ps1 -Game $game
./Build-Setup.ps1 -Game $game
dotnet run --project tests/Studio -c Release
```

The installer is written to `artifacts`. The build reads game libraries from your local installation. See [docs](docs) for the flag, Unicode data, and Mono.Cecil licenses.
