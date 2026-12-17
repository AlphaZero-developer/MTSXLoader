# MarketEvents 1.1.0

В 1991 игровом году кризис снижает недельный спрос на игры российских разработчиков
на 70%. Это параметр баланса. Игра считает общий спрос и не моделирует отдельные
рынки покупателей. Мод проверяет страну студии разработчика (ID 8), включая NPC.
Страна издателя значения не имеет. С начала 1992 года множитель снова равен единице.

Мод меняет оценку количества копий перед округлением в gameScript.SellGame.
Запасы, цены, доступность тиража и округление могут влиять на итоговую выручку.
Предзаказы до выхода игры, прошлые продажи и абонентская плата сохраняются.
При первом расчёте продаж в период кризиса и при переходе в 1992 год штатная лента
показывает новости. История используется для исключения повторов.
CountryEras устанавливается отдельно. Для сетевой партии нужна одинаковая установка
у всех участников. В двух процессах игры на одном ПК проверена передача продаж
через Mirror и Telepathy в обоих направлениях. Подключение через Steam не проверялось.

## Установка и проверка

Проверено на Windows, Steam 20855306, RealismMod и MTSXLoader 0.24.0.
Нужны PowerShell 7, .NET 11 и установленный загрузчик. В архиве MTSXLoader 0.24.0
мод и инструмент установки уже собраны. Закрой игру и открой PowerShell в папке архива.

```powershell
$game = 'D:\SteamLibrary\steamapps\common\Mad Games Tycoon 2'
./Install-MarketEvents.ps1 -Game $game -Apply
```

Если загрузчик установлен из более раннего архива, сначала выполни
`./Install-Native.ps1 -Game $game -Upgrade -Apply` из архива 0.24.0. Для существующей
установки MarketEvents 1.0.0 достаточно этой команды. Помощник проверит подпись
и заменит мод после выхода из игры. Следующий запуск покажет новую версию в меню.

### Для разработчиков

При сборке из исходников из корня SDK
выполни команды по порядку. Без -Apply установщик показывает план.

```powershell
$game = 'D:\SteamLibrary\steamapps\common\Mad Games Tycoon 2'
dotnet build examples/MarketEvents -c Release "-p:MgtGame=$game"
./tests/MarketEvents/Test-Install.ps1 -Game $game
./Install-MarketEvents.ps1 -Game $game
./Install-MarketEvents.ps1 -Game $game -Apply
./tests/MarketEvents/Test-MarketEvents.ps1 -Game $game -Installed
./tests/MarketEvents/Test-MarketEvents.ps1 -Game $game -Installed -Baseline -WithoutEras
./tests/MarketEvents/Test-Multiplayer.ps1 -Game $game -Installed
```

Тест запускает игру с временными студиями, фиксированной случайностью и отключённой
записью профиля. При -Installed берёт копию установленного кода продаж.
Параметр -Baseline оставляет точку подключения без обработчика.

Установщик добавляет необязательный обработчик MgsWeeklyDemand в локальную
Assembly-CSharp.dll через Mono.Cecil и обновляет installed.json и patched.sha256.
Исходные файлы этой операции находятся в MgsNative/MarketEvents. Оригинальная
копия загрузчика original.bin не меняется. Файл mods/MarketEvents/MarketEvents.mgs.dll.disabled
отключает эффект при следующем запуске. Для отключения только обновлений создай
mods/MarketEvents/offline.flag. Помощник проверяет SHA-256 и подпись RSA из updates.txt.
После обновления актуальная сумма находится в installed.json, а исходная остаётся
в MarketEvents/record.json. Для отката используй установщик 0.24.0 или новее.

## Откат

Перед удалением самого загрузчика при закрытой игре выполни

```powershell
./Install-MarketEvents.ps1 -Game $game -Uninstall -Apply
```

Откат проверяет контрольные суммы и сохраняет изменения других компонентов загрузчика.
