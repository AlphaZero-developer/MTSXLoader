# MTSXLoader

Загрузчик для Mad Games Tycoon 2 на Windows. Проверенная конфигурация включает Steam
20855306, RealismMod и Unity 2022.3.2f1. Установщик проверяет хеш сборки игры.
Поддержка других сборок в этом выпуске не заявлена.

* [AutoAddons](src/Runtime/Player/Addons) продолжает серию платных аддонов по образцу
  первого, публикует их и сохраняет очередь. Работает в одиночной игре.
* [Countries](src/Runtime/Player/Countries) добавляет 250 стран и территорий с флагами,
  локализованным поиском и сортировкой. Всем участникам нужна одинаковая версия.
* [CountryEras](docs/Countries.md#countryeras) меняет названия и флаги по игровому году.
  Для дополнительных стран оставь Countries включённым.
* Активные моды и версия загрузчика видны в левом верхнем углу главного меню.

## Установка

Скачай [MTSXLoader-0.23.0.zip](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/v0.23.0).
Требуются PowerShell 7 и .NET 11, для фоновой проверки нужен .NET Framework 4.7.2 или новее.
Закрой игру. Распакуй архив вне игры, открой PowerShell в папке с Install-Native.ps1.
Укажи свою папку игры. Первая команда установщика показывает план.

```powershell
$game = 'D:\SteamLibrary\steamapps\common\Mad Games Tycoon 2'
./Install-Native.ps1 -Game $game
./Install-Native.ps1 -Game $game -Apply
```

Если уже установлена версия 0.21.0 или 0.22.x, вместо обычной установки выполни
`./Install-Native.ps1 -Game $game -Upgrade -Apply` из нового архива.
Переход выполняется один раз и сохраняет сторонние моды и настройки.
Команда обновляет помощник и подключает CountryEras. Для проверки всех трёх модов
нужен новый MTSX.Update.exe из архива, одной замены Mgs.Player.dll недостаточно.

Запускай через Steam. Для отключения отдельного мода создай disabled.flag в
mods/AutoAddons, mods/Countries или mods/CountryEras. Для безопасного режима создай mods/safe-mode.flag.
Внешние пакеты *.mgs.xml и *.mgs.dll размещай в отдельных папках в mods.
DLL получают права текущего пользователя. Устанавливай только доверенные пакеты.

Для удаления закрой игру и выполни `./Install-Native.ps1 -Game $game -Uninstall -Apply`.
Эту же команду используй перед переходом с установки SDK 0.20.0.
Установщик восстанавливает Assembly-CSharp.dll из MgsNative/original.bin и проверяет
изменения файлов. Сохраняй резервную копию до удаления.

## Обновление

У каждого компонента собственная версия и отдельный релиз на GitHub.

| Компонент | Путь относительно игры | Тег первого выпуска |
| --- | --- | --- |
| MTSXLoader | Mad Games Tycoon 2_Data/Managed/Mgs.Player.dll | v0.22.0 |
| AutoAddons | mods/AutoAddons/AutoAddons.dll | AutoAddons-v1.0.0 |
| Countries | mods/Countries/Countries.dll | Countries-v1.0.0 |
| CountryEras | mods/CountryEras/CountryEras.mgs.dll | CountryEras-v1.1.1 |

При запуске выполняется один запрос к [каталогу версий](updates.txt).
Загрузчик сравнивает версии DLL, скачивает только обновлённые компоненты и
проверяет подпись RSA-3072 для имени, версии и SHA-256 каждого файла.
После выхода помощник заменяет проверенные DLL. Новые версии работают со следующего запуска.
Изменённые вручную, удалённые и отключённые файлы пропускаются. Сбой одного обновления
не мешает остальным. Патч игры, сам помощник и сторонние моды отдельно не обновляются.

Положи offline.flag в папку нужного мода для отключения его обновлений.
MgsNative/offline.flag отключает все проверки. Журнал находится в MgsNative/update.log.
Резервные копии называются MgsNative/<имя>.previous.dll и <имя>.previous.json.
Файл JSON описывает состояние установки до конкретной замены.

## Сборка

```powershell
./Build.ps1 -Game $game
```

Игровые библиотеки берутся из локальной установки. В репозитории их нет.
Лицензии на флаги, данные Unicode и Mono.Cecil находятся в docs.
