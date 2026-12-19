# MTSX Installer for Windows 11 x64

[Русский](MTSXInstaller.md) · [Screenshots and test coverage](Installer/Localization.md)

## Install or change mods

1. Close Mad Games Tycoon 2. Run MTSXInstaller-Offline.exe for all 12 mods without
   a connection. MTSXInstaller.exe downloads selected files from GitHub as needed.
2. Check the detected folder. Choose another installation in the list, drop a folder
   or game executable onto the window, or use **Deep scan** under More search options.
3. Select **Continue** or **Modify components**. Minimal includes MTSXLoader,
   Mgs.ModApi and MTSXUpdater. Recommended adds AutoAddons, Countries and CountryEras.
   Choosing CountryEras also selects Countries. Competition is an alpha release.
4. Select **Review changes**. Expand **Files and backups** to check paths.
   Select **Install** and wait for verification. **Launch game** opens Steam.

Players do not need a compiler, PowerShell or a separate .NET SDK.
The verified Steam build is 20855306, app 1342330, Unity 2022.3.2f1 with 32-bit Mono.
The installer rejects unknown game assemblies and conflicting loaders.

## Language

Use the selector above the theme setting in the lower left. Choose **System**,
**Русский** or **English**. The first supported language in the Windows preference
list wins. For example, de-DE followed by ru-KZ selects Russian. Without a supported
entry the installer uses English. No location, IP address or currency setting is used.

The installer updates the current view in place, including the installation log.
It stores the preference in `%LOCALAPPDATA%\MTSXInstaller\language.txt`.
Select **System** to follow Windows again. Windows owns the file picker and UAC prompt
and controls their display language.

## Maintenance

- **Update** preselects available updates. Clearing a checkbox leaves the mod installed.
- **Repair** can replace edited DLLs tracked by the installer. Check the backup plan first.
- **Remove** lets you select individual mods or uninstall the loader. Keep required
  country mods enabled for saves that use them. Unknown mods and settings are preserved.
- **Cancel** requests a rollback during writes. After an interruption, reopen the installer
  under the same Windows account and choose **Finish recovery**.
- **Undo last operation** restores the previous state if the recorded hashes still match.
  Do not remove .mtsx-pending.zip or .mtsx-last.zip from the game folder during recovery.

## Architecture and resources

The Rust launcher verifies and extracts its embedded runtime into a per-build directory
under %LOCALAPPDATA%\MTSXInstaller. WinUI 3 sends newline-delimited JSON to a hidden Rust
process. A bounded Rayon pool handles independent tasks. Writes are serialized. A managed
Mono.Cecil bridge handles game assembly changes. The recovery journal uses Windows DPAPI.
The installer asks for elevation only after access is denied during application.

The signed catalog contains id, title (a desc.<id> resource key), version, channel and files.
Each file has a relative destination key, SHA-256 hash and size. An archive hash identifies
a complete local package. A remote flag permits a signed DLL download. LiveMarket also
includes games.txt and series.txt. Competition includes Competition.ini. The embedded
catalog signature is separate from signed updates and from Authenticode. The EXEs
are not Authenticode-signed.

Use the matching UI and core together. Errors now use an object such as
`{"error":{"code":"checksum","args":["Countries"]}}`. A successful game inspection
sets error to null. Status and step values are stable keys. Step arguments are in args.
Installed game metadata is unchanged.

WinUI reads GlobalizationPreferences.Languages. The bootstrapper uses
GetUserPreferredUILanguages before WinUI starts. UI/Strings contains UTF-8 files
split at the first equals sign. English is the fallback. Preserve composite format fields.
To add a locale, register its two resources in MTSX.csproj, extend Language.cs,
Bindings.cs and Boot/src/language.rs, and add plural and preference tests.

## Build and verify

Use PowerShell 7, .NET SDK 11, stable Rust for x86_64-pc-windows-msvc, MSVC 2022,
Windows SDK, Microsoft.VC143.CRT x64 and a local game installation. Restore packages
from NuGet and Cargo. Run these commands from the repository root.

```powershell
$game = 'D:\SteamLibrary\steamapps\common\Mad Games Tycoon 2'
./tools/Installer/Tests/Localization.ps1
cargo test --manifest-path tools/Installer/Core/Cargo.toml --release --locked
./tools/Installer/Build.ps1 -Game $game
$stage = Get-Content artifacts/installer-release.path
./tools/Installer/Tests/Integration.ps1 -Game $game -Stage $stage
./tools/Installer/Tests/Failures.ps1 -Game $game -Stage $stage
./tools/Installer/Build.ps1 -Game $game -Audit
./tools/Installer/Tests/UI.ps1 -Game $game -Stage (Get-Content artifacts/installer-audit.path)
```

Release outputs are in artifacts. Audit builds use an isolated preference file,
a simulated language list and a disposable game fixture. The render tests change
output resolution without changing the Windows display language or monitor DPI.
