# More Logo · 100 логотипов для Mad Games Tycoon 2

**[Скачать More Logo 1.0.0 для Windows](https://github.com/AlphaZero-developer/MTSXLoader/releases/download/MoreLogo-v1.0.0/MoreLogo-1.0.0.zip)** · [Релиз](https://github.com/AlphaZero-developer/MTSXLoader/releases/tag/MoreLogo-v1.0.0) · [Исходники](../examples/MoreLogo)

Дракон на фоне солнца открывает подборку, а ель её завершает. Между ними ещё
98 знаков без букв, от виниловой пластинки до золотого грифона.
В проверенной сборке RealismMod к 273 штатным логотипам добавляются 100 новых.
Все знаки размером 64 × 64 с прозрачным фоном встроены в одну DLL.

![Все 100 знаков More Logo в порядке меню](MoreLogo/gallery.png)

Номера на картинке показывают порядок новых знаков. В игре ищи их в конце списка.

## Как установить

Проверено на Windows, Steam Build 20855306, RealismMod и MTSXLoader 0.27.0.
Совместимость с чистой игрой, другими наборами логотипов и мультиплеером не проверялась.

1. Закрой игру. В Steam открой локальные файлы Mad Games Tycoon 2.
2. Если в главном меню уже есть **MTSXLoader 0.27.0**, перейди к шагу 3.
   Для первой установки скачай [MTSXLoader 0.27.0](https://github.com/AlphaZero-developer/MTSXLoader/releases/download/v0.27.0/MTSXLoader-0.27.0.zip).
   Распакуй его отдельно и следуй [инструкции загрузчика](https://github.com/AlphaZero-developer/MTSXLoader/blob/v0.27.0/README.md).
   Загрузчик меняет игровую сборку с резервной копией, устанавливает AutoAddons,
   Countries и CountryEras. Если проверка выдаёт `Unsupported game assembly` или
   `Conflict`, остановись. Не заменяй игровую DLL вручную.
3. Из архива **MoreLogo-1.0.0.zip** перенеси папку **MoreLogo** в **mods** рядом
   с EXE игры. Если папка MoreLogo уже есть, сначала проверь установленную версию.
   Должен получиться путь `Mad Games Tycoon 2/mods/MoreLogo/MoreLogo.mgs.dll`.
4. Запусти игру через Steam. При создании компании нажми на логотип, прокрути
   список вниз и выбери знак. Файлы в CompanyLogos менять не нужно.

![Выбор логотипа в игре](MoreLogo/picker.png)

## Где проверить результат

More Logo 1.0.0 не отображается в перечне версий в углу главного меню.
Проверь окно выбора знака или найди в `MgsDiagnostics/session.log` строку
`mgs.more-logo: Added 100 logos, IDs 273..372.` для RealismMod. Если её нет,
проверь путь к DLL, отсутствие второй копии и флаги отключения модов.

На кадре после повторной загрузки дракон виден слева внизу рядом с именем
Ember Drake. В одиночной игре проверены создание компании, сохранение партии
и две загрузки в отдельных запусках с чистыми настройками.

![Ember Drake после повторной загрузки](MoreLogo/ember-drake.jpg)

## Сохранения и удаление

**Оставь мод включённым для партий с новыми знаками.** В сейв попадает номер
логотипа. Перед отключением верни студии и дочерним компаниям штатные знаки
во всех нужных партиях. Сохрани каждую в отдельный слот. Затем закрой игру
и перенеси папку `mods/MoreLogo` за пределы `mods`. Если уже убрал мод, верни
его перед открытием таких партий. Смена набора данных может изменить номера.

## Сборка и тестирование

Из корня репозитория в PowerShell 7 с .NET 11 SDK и установленным MTSXLoader
выполни команды ниже. Укажи свою папку игры. Для тестов нужны Mono.Cecil.dll
из папки `player` архива загрузчика и общий том NTFS для репозитория и игры.

```powershell
$game = 'D:\SteamLibrary\steamapps\common\Mad Games Tycoon 2'
./examples/MoreLogo/Build-MoreLogo.ps1 -Game $game
./tests/MoreLogo/Test-MoreLogo.ps1 -Game $game
./tests/MoreLogo/Test-MoreLogo.ps1 -Game $game -Campaign
```

Сборка проверяет все 100 ресурсов и создаёт `artifacts/MoreLogo-1.0.0.zip`.
В режиме `-Installed` тест берёт DLL из папки игры. Ключ `-WithSdkMods`
требует установленных AutoAddons, Countries, CountryEras, BetterSpeed,
MarketEvents и Currencies. Тест запускает временную копию с изолированным
профилем. Снимки и журналы остаются в `artifacts/logos-*`.

Мод расширяет `GUI_Main.logoSprites` после `loadResources.Start`.
Поддержаны исходные размеры 273 и 203, второй вариант для Extern не проверялся
в игре. При другой длине мод пропускает регистрацию и пишет причину в журнал.
При обновлении сохраняй порядок PNG в `examples/MoreLogo/Logos`.
