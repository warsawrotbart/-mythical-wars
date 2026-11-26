# Recon

## Код

**Звука в проекте нет.**
- `git ls-files` по `*.wav|*.ogg|*.mp3|*.aif*|*.flac` — пусто; grep `AudioSource|AudioClip|AudioMixer|AudioListener` по `unity/Assets/MythicalWars/**/*.cs` — пусто.
- Веб-версия тоже без звука: grep `new Audio|AudioContext|.play()` по `*.js` корня — пусто. Эталона для паритета нет.
- `unity/Assets/MythicalWars/Scenes/Boot.unity:135-142` — `Main Camera` с компонентом `AudioListener` (из шаблона). `unity/ProjectSettings/AudioManager.asset:7-13` — `m_Volume: 1`, `m_RealVoiceCount: 32`, `m_VirtualVoiceCount: 512`, `m_DisableAudio: 0`.
- `Game/Ambience.cs:6-41` — не звук: пылинки днём и светлячки ночью над столом (`SparkLayer`, `UnityEngine.Random`), создаётся в `Game/BattleField.cs:42`.

**Шаги боя и показ** (`Game/BattlePlayback.cs`).
- `Engine/Battle/BattleStep.cs:7-23` — `BattleStepKind`: `CardPlayed, HeroPower, Attack, Damage, Heal, Buff, Summon, Death, Rebirth, Draw, Discard, Fatigue, Turn, Clock`; `:26-41` — `Owner`, `Uid`, `CardId` (у карт бота при доборе и сбросе — `null`), `Target`, `Amount`, `Source`, `Together`, `Dead`, `After`.
- `BattlePlayback.cs:45-56` `Play` — группы шагов `Together` по одной; `:77-111` `Show` — разбор по `Kind`.
- `:133-178` `CardPlayed`: карта летит к центру (у бота — открытие `OpponentReveal`), существо — `yield break` (дальше `Summon`); оружие — полёт в слот и вспышка (`:152-159`); заклинание — растворение `_effects.Dissolve` (`:168`), затем `Bolt` к цели или вспышка (`:169-177`).
- `:206-229` `Draw` (карта бота — рубашкой, `:208-215`); `:231-240` `Discard` (растворение `:238`); `:242-246` `Fatigue` — баннер; урон усталости — отдельный шаг `Damage` (`Engine/Battle/BattleEngine.cs:270-272`).
- `:249-265` `HeroPower` (у бота — подсказка `_field.Toast("Соперник: …")`, `:260`); `:267-290` `Attack` — при «меньше движения» или без координат цели выход до броска (`:270-271`).
- `:293-317` `Impact` — урон, лечение, усиления одного момента одной группой; `strongest` — наибольший урон группы (`:297-305`), тряска от 3 (`:311`); волна усилений с шагом `Motion.Wave` (`:316`).
- `:368-395` `Summon` (`view.Appear()` `:385`); `:397-411` `Death` — все `step.Dead` сразу; `:413-423` `Rebirth`; `:426-432` `Turn` — баннер «Ваш ход»/«Ход соперника»; `:434-447` `Clock` — смена дня и ночи только при смене `IsBright` (`:438`), иначе тихий час.
- Ожидания — `WaitForSeconds` (масштабируемое время): при паузе (`Time.timeScale` 0) показ стоит.

**Интерфейс.**
- `Game/Ui.cs:188-200` `Ui.Button` — `Button` + `ButtonMotion.Bind` (`:198`); `Game/MainMenu.cs:50-62` `Item` — свой `Button` + `ButtonMotion`. Других кнопок нет (grep `AddComponent<Button>`).
- `Game/ButtonMotion.cs:10-60` — подсветка: `OnPointerEnter` (`:37-41`, только `interactable`), `OnPointerExit`; твины на `useUnscaledTime`.
- `Game/BattleField.cs:157-163` `Toast(string)` — подсказка без вида отказа. Вызовы-отказы: `Game/BattleScreen.cs:249` (`status.Reason`), `:284`, `:304` (`AttackProblem`), `:317` (`power.Reason`), `:384` («Недопустимая цель»), `:486` (`result.Reason`). Не отказы: `:229` («Место выбрано…»), `:714` (сила героя при наведении), `BattlePlayback.cs:260`.
- `Game/BattleDialogs.cs:16` `Mulligan`, `:47` `Choose`, `:112-128` `Result` (заголовок «Победа»/«Поражение»/«Ничья») — все через `Window` (`:130-139`, появление на `useUnscaledTime`).
- `Game/PauseMenu.cs:12-27` `Open` — `GameSettings.Paused = true`; `:29-37` `Close`/`OnDestroy` — `Paused = false`; Escape — `BattleScreen.cs:165-171`.
- `Game/BattleScreen.cs:590-604` `ShowResult` — падение героя, три `Blast` (`:600`, `:606-610`), через 1,3 с `BattleDialogs.Result`.
- `Game/SettingsPanel.cs:10-28` — два переключателя («Темп», «Движение») шагом 116, `Height = 240`; в меню `MainMenu.cs:20-21` («Назад» на `520 + Height`), в паузе `PauseMenu.cs:17-24` (окно y 130 высотой 820, «Начать заново» y 690, «Выйти в меню» 806).

**Время и настройки.**
- `Game/GameSettings.cs:9-40` — `Fast` (1,8), `Paused` (0) → `Time.timeScale` (`:38`); `ReducedMotion`. В рабочей копии `add-unity-saves` (в работе) добавляет загрузку и запись.
- `Engine/Saves/SettingsData.cs` (рабочая копия) — `Fast`, `ReducedMotion`; `Engine/Saves/SaveStore.cs:17-20,28` — `SettingsFormat "mythical-wars-settings"`, общий `FormatVersion = 1` для всех файлов, `SettingsFields = {format, version, fast, reducedMotion}`; `:160-165` `ParseSettings` — `CheckFields` (лишнее поле — ошибка) и `CheckHeader` (только версия 1); контракт `openspec/changes/add-unity-saves/design.md:14,19,51` — «читается только равная текущей», ошибка → `.bak` и умолчания.

**Загрузка ассетов.**
- `Game/BattleArt.cs:7-51` — `ScriptableObject`: `Entry{Name, Sprite}[]`, словарь по имени, `SetEntries`.
- `Game/Editor/BattleArtImport.cs:10-55` — `AssetPostprocessor` для `Assets/MythicalWars/Art/` (`GetVersion` 3, настройки импорта), меню `Mythical Wars/Rebuild art` пересобирает `Art/BattleArt.asset`.
- `Game/GameBootstrap.cs:15-22` — сериализуемые поля (`_art`, шрифты, шейдеры); `:30-41` `Awake`: `Fx.Use`, `Ui.UseFonts`, затем меню; `:112-119` `ClearStage` — `Paused = false`, `Tween.StopAll`. `Boot.unity:285-293` — значения полей `GameBootstrap` (`_art` → GUID `c418d8fd…`).
- `tools/export_unity_fonts.py:1-41` — образец скрипта копирования внешних файлов с лицензиями в `Assets/MythicalWars/Fonts/` (`*-OFL.txt` рядом).

**Тесты.** `Tests/Engine/` — единственная тестовая сборка (`MythicalWars.Engine.Tests`, только `MythicalWars.Engine`); у `MythicalWars.Game` тестов и `InternalsVisibleTo` нет (`Game/AssemblyInfo.cs:3`).

**Наборы Kenney** (`scratchpad/kenney/*.zip`, список — `unzip -l`, заголовки Ogg прочитаны скриптом без распаковки): `.ogg` Vorbis, 44,1 или 48 кГц, в основном стерео (моно — часть interface), 0,01–1,5 с у выбранных; в каждом архиве `License.txt` — CC0 1.0. Музыки нет (только `Preview.ogg` у casino и rpg).

## Данные

Карт, колод, токенов не касается. Файл `settings.json` формата `mythical-wars-settings` версии 1 (`add-unity-saves`): `{"format","version","fast","reducedMotion"}`, лишнее поле или другая версия — `.bak`.

## Правила

- Правила и Библиотека карт звук не описывают — зона правил не касается.
- ТЗ — не сверено: коннектор Google Docs отвечает «Permission denied» (2026-11-26). Источник звуков и объём решены человеком 2026-11-26 (Kenney CC0, без музыки). Сверка — строкой бэклога к уже ждущему триггеру «доступ к ТЗ».

## ADR и ловушки

- ADR 0004 (uGUI из кода), 0005 (показ шагами, темп и пауза через `Time.timeScale`) — звук привязывается к тем же шагам и тому же времени.
- ADR 0001 — новая тестовая сборка Game; ловушка `AGENTS.md`: новая сборка или ссылка asmdef — сначала `recompile` в Editor, иначе compile-check по старым `*.csproj`.
- Ловушка «`capture_game_view` пишет в `Assets/`» — для кадров настроек.
- Архивы — недоверенные данные: скрипт читает их без распаковки на диск, только перечисленные пути.

## Заменяется

нет — `evolve` не запускался: старого механизма звука нет, заменять нечего. Новый каталог повторяет образец `BattleArt` (не сливается с ним: другой тип ассета и импортёр).

## Бэклог

Забираю `[→ plan]` «Экран боя Unity: звук, настройки (режим часов, профиль)» — только «звук»; строка остаётся с «настройки (режим часов, профиль)».

## Риски

| Риск | Да/нет | Почему |
|---|---|---|
| Правила боя | нет | Движок и `battle-engine.js` не трогаются; варианты звуков — `UnityEngine.Random`, не `randomState` движка |
| Данные карт | нет | Карты, колоды, `card-data.json` не меняются |
| Паритет порта | нет | В вебе звука нет — эталона нет, переноса нет |
| Сохранения | да | Новое поле громкости в `settings.json` (`SaveStore.cs:28,160-165`: лишнее поле и версия ≠ 1 сейчас → `.bak`); записанные `add-unity-saves` файлы версии 1 должны читаться |
| Презентация | да | Звук в момент показа шагов (`BattlePlayback.cs`), пауза и темп (`GameSettings.cs:38`), скрытые карты бота (`BattlePlayback.cs:208-215`); исход и блокировка ввода не должны зависеть от звука |
| Ассеты и сцены | да | Новые `.ogg` с `.meta`, каталог `ScriptableObject`, импортёр, новое поле `GameBootstrap` в `Boot.unity:285-293`, новая тестовая сборка |
| Вёрстка и устройства | да | Третий переключатель в `SettingsPanel` (`Height` 240) — меню (`MainMenu.cs:20-21`) и окно паузы (`PauseMenu.cs:17-24`) перестраиваются |
| Производительность | да | Новые ресурсы (25 клипов в памяти) и источники звука; массовый урон и волна усилений — много запусков подряд |
| Расхождение с правилами | нет | Правила и Библиотека звук не описывают; ТЗ недоступно — сверка в бэклог к триггеру «доступ к ТЗ», объём решён человеком 2026-11-26 |
