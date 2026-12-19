# MTSXLoader

[EnginePort 1.0.0](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/EnginePort-v1.0.0)
позволяет сменить платформу существующего движка без добавления функции.

[PerkFilter 1.0.0](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/PerkFilter-v1.0.0)
фильтрует кандидатов на рынке труда по перку и профессии.

[Установка, сборка и проверка обоих модов](docs/EnginePort.md).
Автообновления поддерживаются с MTSXUpdater 1.4.0.

[More Logo 1.0.0](docs/MoreLogo.md) добавляет 100 логотипов студий без надписей.
[Скачать ZIP](https://github.com/AlphaZero-developer/MTSXLoader/releases/download/MoreLogo-v1.0.0/MoreLogo-1.0.0.zip) · [Все 100 знаков](docs/MoreLogo/gallery.png)

[Currencies 1.2.0](docs/Currencies.md) выбирает валюту по стране студии и дате. Доступен ручной выбор.

[BetterSpeed 1.1.0](docs/BetterSpeed.md) добавляет ×5, ×10 и ×25 в одиночной и сетевой игре.

[MarketEvents 1.1.0](docs/MarketEvents.md) добавляет кризис 1991 года для российских студий.
Установка, проверка и откат описаны в руководстве мода.

Загрузчик для Mad Games Tycoon 2 на Windows. Проверенная конфигурация включает Steam
20855306, RealismMod и Unity 2022.3.2f1. Установщик проверяет хеш сборки игры.
Поддержка других сборок в этом выпуске не заявлена.

* [AutoAddons](src/Runtime/Player/Addons) продолжает серию платных аддонов по образцу
  первого, публикует их и сохраняет очередь. Работает в одиночной игре.
* [Countries](src/Runtime/Player/Countries) добавляет 250 стран и территорий с флагами,
  локализованным поиском и сортировкой в обычной игре, песочнице и лобби. Всем участникам нужна одинаковая версия.
* [CountryEras](docs/Countries.md#countryeras) меняет названия и флаги по игровому году.
  В версии 1.3.0 доступны республики Югославии и Чехословакии, а до 1990 года можно
  выбрать ФРГ или ГДР. Для партий с ГДР оставь Countries и CountryEras включёнными.
* Активные моды и версия загрузчика видны в левом верхнем углу главного меню.

## Установка

Скачай [MTSXLoader-0.27.0.zip](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/v0.27.0).
Требуются PowerShell 7 и .NET 11, для фоновой проверки нужен .NET Framework 4.7.2 или новее.
Закрой игру. Распакуй архив вне игры, открой PowerShell в папке с Install-Native.ps1.
Укажи свою папку игры. Первая команда установщика показывает план.

```powershell
$game = 'D:\SteamLibrary\steamapps\common\Mad Games Tycoon 2'
./Install-Native.ps1 -Game $game
./Install-Native.ps1 -Game $game -Apply
```

Если MTSXLoader 0.21.0 или новее уже установлен и обновления включены,
открой игру, дождись главного меню, закрой её и запусти снова. Старый помощник
скачает подписанную версию загрузчика. При следующем запуске загрузчик сам
обновит MTSX.Update.exe до начала проверки. Установка 0.21.0 также получит отдельные
DLL ранее встроенных AutoAddons и Countries, если их файлы отсутствуют и сохранены
штатные маркеры. Для первой установки по-прежнему нужен архив.

Чтобы добавить кризис 1991 года, после установки загрузчика выполни
`./Install-MarketEvents.ps1 -Game $game -Apply`. Уже установленный MarketEvents 1.0.0
получит обновление при следующем запуске с новым помощником. Перед удалением
загрузчика удали мод командой `./Install-MarketEvents.ps1 -Game $game -Uninstall -Apply` из нового архива.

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
| MTSXLoader | Mad Games Tycoon 2_Data/Managed/Mgs.Player.dll | v0.27.0 |
| MTSXUpdater | MgsNative/MTSX.Update.exe | MTSXUpdater-v1.3.0 |
| AutoAddons | mods/AutoAddons/AutoAddons.dll | AutoAddons-v1.0.0 |
| Countries | mods/Countries/Countries.dll | Countries-v1.0.0 |
| CountryEras | mods/CountryEras/CountryEras.mgs.dll | CountryEras-v1.1.1 |
| Currencies | mods/Currencies/Currencies.mgs.dll | Currencies-v1.2.0 |
| BetterSpeed | mods/BetterSpeed/BetterSpeed.mgs.dll | BetterSpeed-v1.1.0 |
| MarketEvents | mods/MarketEvents/MarketEvents.mgs.dll | MarketEvents-v1.1.0 |

При запуске выполняется один запрос к [каталогу версий](updates.txt).
Помощник сравнивает версии DLL и EXE, скачивает только обновлённые компоненты и
проверяет подпись RSA-3072 для имени, версии и SHA-256 каждого файла.
После выхода помощник заменяет проверенные DLL. Новые версии работают со следующего запуска.
Изменённые вручную, удалённые и отключённые файлы пропускаются. Сбой одного обновления
не мешает остальным. Патч игры и сторонние моды отдельно не обновляются.

Помощник сохраняет своё обновление в MgsNative/MTSXUpdater.pending. Перед запуском
EXE загрузчик повторно проверяет подпись, версию и хеш. Если помощник устарел и
ещё не поддерживает свой формат обновлений, используется копия из подписанного
Mgs.Player.dll. Версии помощника новее встроенной сохраняются. Резервные копии
находятся в MgsNative/MTSXUpdater.previous.exe и MgsNative/MTSXUpdater.previous.json.
При прерывании между заменами EXE и манифеста загрузчик восстанавливает проверенный
предыдущий файл при следующем запуске. [Подробности и проверки](docs/Updater.md).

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
