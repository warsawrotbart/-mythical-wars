# Tasks

## 1. Файлы звуков и каталог

- [x] 1.1 Новый `tools/export_unity_sounds.py` по контракту «Ассеты» (шапка как у `tools/export_unity_fonts.py`; таблица «Звуки» в коде); запуск `py -3 -I tools/export_unity_sounds.py C:\Users\user\AppData\Local\Temp\claude\59d91a150cbfc860\fd4a99b6-1cac-4a2c-aec8-bd7b396d7687\scratchpad\kenney` — 25 `.ogg`, 4 лицензии, `Sources.txt` в `unity/Assets/MythicalWars/Sound/`; вывод таблицы (Гц, каналы, длительность) — в отчёт группы; повторный запуск даёт те же байты (`git diff` пуст)
  - Ревью R6 (2026-11-27): без аргумента — справка и код 1; битый Ogg — «<файл> broken Ogg stream: …» вместо `struct.error`; битый архив — «Broken archive», код 1; архивы закрываются (`ExitStack`). Повтор — те же SHA-256.
  - Все 25 путей таблицы есть в архивах; скрипт читает zip в памяти (контракт), на диск не распаковывает. 25 `.ogg`, 254 766 байт; 44,1/48 кГц, стерео 20 и моно 5 (по заголовкам), 0,010–1,480 с. Повтор — те же SHA-256, `git status` тот же. Лицензии байт в байт `License.txt` наборов.
- [x] 1.2 Новые `Game/SoundBank.cs` и `Game/Editor/SoundImport.cs` по контракту; `recompile` в Editor, импорт папки `Sound/`, меню «Mythical Wars/Rebuild sound» → `SoundBank.asset` с 21 группой; MCP `get_import_settings` у двух клипов — моно, Vorbis, Decompress On Load; консоль без ошибок
  - Отклонение: групп 22, не 21 — так выходит из таблицы «Звуки» (25 `Sfx` минус 3 общих: Rebirth→Heal, TurnEnemy→Turn, Dusk→DayNight); «21» в контракте — описка счёта, банк по таблице.
  - Настройки импорта (2026-11-27, `eval`, чтение `AudioImporter` у `CardDraw-1` и `Victory-1`): моно, Vorbis, q .6, PreserveSampleRate, Decompress On Load, preload, без фоновой загрузки, нормализация включена. `SoundImport` явно ставит `m_Normalize` = 1 через `SerializedObject` (публичного свойства нет; без явной записи `.meta` после выключения остались бы с 0), `GetVersion` 3; у всех 25 `.meta` `normalize: 1`, GUID те же.
  - Было → вернули: нормализацию выключали (`GetVersion` 2, `normalize: 0`) — решение оркестратора отменено: у 24 клипов пик и так 0,74–1,0, а `drawKnife1` (Weapon-1) в наборе почти беззвучен (пик 0,044, RMS 0,005), тест на пик краснел.

## 2. Движок звука

- [x] 2.1 Новые `Game/SoundCues.cs` (`Sfx`, `SoundChannel`, `SoundCue`, таблица), `Game/SoundThrottle.cs`, `Game/Sound.cs` по контракту «API и типы»; compile-check `-Project MythicalWars.Game`
  - Ревью R3 (2026-11-27): клип выбирается до `Throttle.Allow`; `null` в банке → `false`, `Played` и `Throttled` не растут. `Sound.Use` вне Play Mode удаляет прежние голоса `DestroyImmediate` (для теста). Тест `Tests/Game/SoundTests.cs`: пустая ссылка, нет группы, 14 голосов 2D без `playOnAwake`, 4 — `ignoreListenerPause`.
  - `SoundCue` — с конструктором (поля `readonly`). Варианты группы: первый раз — любой, дальше — не прошлый.
- [x] 2.2 Новая сборка `Tests/Game/MythicalWars.Game.Tests.asmdef`, `Game/AssemblyInfo.cs` — `InternalsVisibleTo`; `recompile` в Editor до compile-check
- [x] 2.3 Новые `Tests/Game/SoundCuesTests.cs` (каждый `Sfx` — группа из банка, громкость 0…1, высота .5…1.5; `Hit` 0,1,2 → Light, 3,5 → Heavy, 6,20 → Crushing; `NextVolume` 100→70→40→0→100, 55→40; `VolumeLabel`), `SoundThrottleTests.cs` (интервал по `Sfx`, разные `Sfx` не мешают; `Pick`: свободный, старейший своей группы при 3 занятых, старейший общий при всех занятых), `SoundBankTests.cs` (банк из `AssetDatabase`: группы банка = группы таблицы; каждый клип — 1 канал, 0,005…2 с, Decompress On Load; пик по `GetData` ≥ .05 и ≤ 1, пик и RMS — в `TestContext`; сумма `Profiler.GetRuntimeMemorySizeLong` ≤ 4 МБ); EditMode `Sound*` зелёные
  - 2026-11-27: `Sound*` 30/30 (с `SoundTests` из ревью R3); EditMode целиком 255/255. Память 25 клипов в Editor — 1 222 349 байт; с нормализацией пики 0,83–1,00, RMS 0,025–0,174.
  - Было → вернули: при выключенной нормализации `ClipsAreShortMonoAndAudible` падал на Weapon-1 (пик 0,044 < 0,05); нормализация включена снова, тест зелёный.
  - Ожидаемый `Sfx` в `TestCase` — строкой: `internal`-тип нельзя параметром публичного метода теста.

## 3. Громкость в настройках

- [x] 3.1 `Engine/Saves/SettingsData.cs`, `Engine/Saves/SaveStore.cs`: `Volume`, версия настроек 2 с чтением версии 1 по контракту «Данные и сохранения»; `Tests/Engine/SaveStoreTests.cs`: версия 1 → громкость 100, без `.bak`, файл не переписан; версия 2 → запись и чтение 40; `volume` 101, −1, 1.5, строкой, нет `volume` в версии 2, `volume` в версии 1, версия 3 → `.bak` и умолчания; `SaveSettings` с 101 → `ArgumentOutOfRangeException`; EditMode `SaveStore*` зелёные
  - Порядок проверки настроек: сначала заголовок (формат, версия 1 или 2), затем поля версии — для версии 3 сообщение «version: …», а не «volume: field is missing». В тестах 13 новых случаев; прежний случай «версия 2 без volume» стал «volume: field is missing», «version: » проверяется на версии 3.
- [x] 3.2 `Game/GameSettings.cs` (`Volume`, `Apply` с `AudioListener`), `Game/SettingsPanel.cs` (третий переключатель, `Height` 356), `Game/PauseMenu.cs` (раскладка по контракту); compile-check всех сборок
  - Меню: «Назад» на 876, высота пункта 80 → низ 956, строка notice — с 1000; пункты главного экрана в другом слое (`Settings` скрывает `Main`). Пауза: окно 80…1000, «Выйти в меню» 866…962. Кадры 1920×1080 и 1024×768 — `.design-cache/add-battle-sound/captures/3-menu-settings-*.png`, `3-pause-*.png`: ничего не обрезано и не перекрыто.

## 4. Звук в бою и интерфейсе

- [x] 4.1 `Game/BattlePlayback.cs` — вызовы `Sound.Play` по таблице «Звуки» (один `Hit` на группу `Impact`; `Attack` до проверки «меньше движения»; `Clock` — только при смене дня); `Game/BattleScreen.cs` — отказы через `Refuse`, `Blast` → `HitCrushing`; `Game/BattleField.cs` — `Refuse`
  - `Spell` — при растворении карты типа Spell (и своей, и чужой); `Weapon` — после полёта в слот; `Heal`/`Buff` — по разу на момент, если в нём есть показанный шаг; `Death` — если убран хоть один вид.
- [x] 4.2 `Game/ButtonMotion.cs` (`Hover`, `Click`), `Game/BattleDialogs.cs` (`Open`, `Victory`/`Defeat`), `Game/PauseMenu.cs` (`Open`), `Game/GameBootstrap.cs` (поле `_sound`, `Sound.Use`, `Sound.Stop` в `ClearStage`); compile-check всех сборок
  - Ревью R1 (2026-11-27): «Завершить ход» — `Click` по `onClick`, `Hover` через `PointerRelay.Hovered` только при `interactable`; `ButtonMotion` не ставлю — он перекрашивает подпись, а её цвет (зелёный «ходов нет») задаёт поле. Play Mode: Hover 1, Click 1; на ходу соперника (кнопка недоступна) Hover не растёт.
  - Ревью R2 (2026-11-27): окно выбора — непустая причина отказа играет `Denied`. Play Mode не проверено: автоигра не открывает окно выбора с отказом.
  - Ревью R4 (2026-11-27): `ClearStage` — `Sound.Stop(Battle)` до `Paused = false`.
  - Звуки кнопок коллекции, редактора колод и окна подтверждения — через `ButtonMotion` (`Ui.Button`, `MainMenu.Item`); новых событий нет.
- [x] 4.3 `Boot.unity`: MCP `set_serialized_field` `_sound` у `GameBootstrap` → `SoundBank.asset`, `save_scene`; `git diff` сцены — одна строка поля; Play Mode — консоль без ошибок и `Missing`
  - `set_serialized_field` + `save_scene`; `git diff` сцены — одна строка `_sound` (GUID `262fa4f4…`). Play Mode: бой до победы автоигрой (`RunBotTurn(0)` через `Act`), консоль без ошибок проекта и `Missing`.

## 5. Проверка

- [x] 5.1 compile-check всех сборок; EditMode-тесты целиком зелёные (`Sound*`, `SaveStore*`, `BattleTraceTests`, `BattleSave*`, `CardData*`, `Quest*`, прочие)
  - 2026-11-27: compile-check 5 сборок OK (Engine 25 файлов, Engine.Tests 11, Game 41, Game.Editor 2, Game.Tests 4); EditMode целиком 255/255 (после правок ревью R1–R6; до них — 252/252).
- [x] 5.2 [Сохранения] `SaveStoreTests` 3.1; Play Mode (после — вернуть или удалить `settings.json` в `persistentDataPath`): файл версии 1 от add-unity-saves («быстрый», «меньше») → запуск: темп и движение прежние, «Звук: 100%», `.bak` нет; «Звук: 40%» → выход из Play Mode → запуск: 40%, файл версии 2 с прежними `fast`, `reducedMotion`
  - 2026-11-27: `SaveStoreTests` зелёные. Play Mode: версия 1 («быстрый», «меньше») → запуск: темп 1,8, движение «меньше», «Звук: 100%», `.bak` нет, файл не изменён; «Звук: 40%» → `{"format":"mythical-wars-settings","version":2,"fast":true,"reducedMotion":true,"volume":40}`; выход из Play Mode → запуск: 40%, `AudioListener.volume` 0,4, темп и движение прежние. Испорченный (`volume` 150) → `settings.json.<время>.bak` с прежним текстом, умолчания, громкость 100. Файлы из папки игрока убраны.
- [x] 5.3 [Презентация] Play Mode, бой до итога в быстром темпе и второй — с «меньше движения»: через MCP `eval` `Sound.ResetCounts()` в начале и `Sound.Played`/`Throttled` по всем `Sfx` в конце — > 0 у CardPlay, CardDraw, Summon, Attack, хотя бы одного Hit*, Death, TurnMine, TurnEnemy, Open (замена), Click, Victory или Defeat; нули остальных — с причиной (не было события); у боя с массовым уроном Hit* за момент ровно 1 (счётчик до и после шага); добор бота — CardDraw; пауза во время показа — счётчик B не растёт, `Click` растёт; ввод после хода бота принимается; консоль без ошибок. На слух не проверено — приёмка человека на `/feat-review`
  - 2026-11-27, бой 1 (быстрый темп, полное движение, автоигра, победа): CardPlay 26, CardDraw 26, Spell 5, Weapon 2, HeroPower 1, Attack 26, Summon 25, HitLight 25, HitHeavy 8, HitCrushing 4 (3 взрыва + удар ≥ 6), Death 13, Heal 2, Buff 4 (+2 отсечено интервалом), TurnMine 10, TurnEnemy 9, Dawn 1, Dusk 1, Victory 1, Open 1 (пауза), Click 2, Hover 1. Пауза посреди показа: счётчик боя 30 → 30 за ~20 с, Click растёт; выход в меню — все 10 голосов боя остановлены.
  - 2026-11-27, бой 2 («меньше движения», быстрый темп; первые ходы — пропуск до сброса, затем автоигра; поражение): CardPlay 14, CardDraw 20 (+2 отсечено), CardBurn 1 (переполнение руки), Denied 1 (карта без маны, `ClickCard`), Spell 5, Attack 25, Summon 10, HitLight 21, HitHeavy 8, HitCrushing 4, Death 2, Buff 1, TurnMine 9, TurnEnemy 9, Dawn 1, Dusk 1, Defeat 1, Click 1. Массовый урон: по кадрам (новые «−N» на столе : прирост Hit*) — 30 моментов урона, все с приростом 1, из них 2 момента с двумя целями (`2:1`); 3 кадра `0:1` — взрывы гибели героя.
  - Не проверено: Rebirth — в партиях стартовых колод возрождения не было (малой кровью не вызвать). На слух не проверено — приёмка человека.
- [x] 5.4 [Ассеты и сцены] `git status` — новые `.ogg`, `.txt`, `.asset` с `.meta`, GUID `GameBootstrap` и прочих ассетов не сменились (`git diff` `.meta` пуст); `SoundBankTests` зелёный; консоль без `Missing`; повтор `export_unity_sounds.py` без изменений
  - 2026-11-27: `git diff` `.meta` существующих ассетов пуст; `Boot.unity` — одна строка `_sound`; новые — 25 `.ogg`, 5 `.txt`, `SoundBank.asset`, код и `Tests/Game` с `.meta`; повтор `export_unity_sounds.py` — те же SHA-256, `git status` тот же; консоль без `Missing` и ошибок.
- [x] 5.5 [Вёрстка и устройства] Game View 1920×1080 и 1024×768: настройки меню («Назад» под тремя переключателями, с «Продолжить» и без) и окно паузы с тремя переключателями — ничего не обрезано и не перекрыто; кадры `screenshot` в `.design-cache/add-battle-sound/captures/`
  - 2026-11-27: кадры `3-menu-settings-{1920,1024}.png`, `3-pause-{1920,1024}.png`, с незаконченной партией — `5-menu-continue-1920.png` (шесть пунктов), `5-menu-settings-continue-{1920,1024}.png`: ничего не обрезано и не перекрыто.
- [x] 5.6 [Производительность] `SoundBankTests`: память клипов ≤ 4 МБ (число в отчёт); Profiler или `GC.GetAllocatedBytesForCurrentThread` вокруг 100 вызовов `Sound.Play` в Play Mode — аллокации в отчёте, > 0 на вызов — отклонение и строка бэклога; голосов в сцене ≤ 14 (`FindObjectsByType<AudioSource>`)
  - 2026-11-27: память 25 клипов (`Profiler.GetRuntimeMemorySizeLong`, Editor) — 1 222 349 байт ≤ 4 МБ. 100 вызовов `Sound.Play` в Play Mode (24 запуска, 76 отсечено интервалом; вызов через скомпилированное выражение, без упаковки) — `Profiler.GetMonoUsedSizeLong` и `GC.GetTotalMemory` до и после: прирост 0 байт. Голосов в сцене 14.
- [x] 5.7 Сборка Windows без ошибок; в сборке звук есть, «Звук: выкл» глушит и переживает перезапуск
  - 2026-11-27: сборка `StandaloneWindows64` — Succeeded, 0 ошибок, 171 МБ (+108 КБ к сборке без звука); собранная игра запускается, в журнале игрока нет исключений и ошибок звука (`captures/5-build-menu-1280.png`)
  - не проверено: звук в сборке на слух, «Звук: выкл» и перезапуск в сборке (нужны мышь и слух человека) — громкость и перезапуск проверены в Play Mode (5.2); строка бэклога
- [x] 5.8 `openspec validate add-battle-sound --strict` зелёный
  - 2026-11-27: valid

## Анализ

Противоречия:
- Контракт add-unity-saves (`design.md`, «читается только равная текущей», `SaveStore.cs:19` общий `FormatVersion`): здесь у настроек своя версия 2 и чтение версии 1 — сознательное расширение, только для `settings.json`.
- Исполнять после add-unity-saves (в работе) и add-collection-decks (черновик): `SettingsData`, `GameSettings.Load`, раскладка меню с «Продолжить» и «Коллекция» — из их контрактов. Если они сменят `SettingsPanel`, `PauseMenu` или меню — повторный бриф здесь.
- Живая спека `unity-battle` «Настройки показа» — без громкости; громкость — в новой `unity-sound`, дельты к `unity-battle` нет.

Пробелы:
- Звук на слух агент не проверяет: замены — счётчики `Played`/`Throttled`, пик и RMS клипов в тесте, длительности скриптом; приёмка подбора и громкостей — человек.
- Сценарий «Пауза во время удара: звук доигрывает» проверяется только состоянием `AudioListener.pause` и счётчиками, не ушами.
- Окно подтверждения нового боя (add-unity-saves) и экраны коллекции (add-collection-decks) звучат только кнопками; звук открытия этих окон — вне объёма.
- ТЗ не сверено (нет доступа) — строка бэклога к триггеру «доступ к ТЗ».

Легаси: нет
