## Текущая рабочая ветка

Работа ведётся в Unity, в `unity/` той же рабочей копии. Для актуальных источников данных и процедуры экспорта см. [Источники данных Unity](docs/UNITY_DATA_SOURCES.md). Для проверок используйте Unity Edit Mode и Play Mode. Указания ниже о запуске веб-версии, веб-фикстурах, сравнении движков и браузерной публикации относятся к архивной ветке `codex/archive-web-before-unity-only`.

# Мифические войны — инструкция для AI-агентов

Коллекционная карточная игра на Unity — `unity/`: Unity 6000.3.26f1, URP, Windows. Играбельный бой против бота: данные карт, движок, меню, коллекция и колоды, экран боя, сохранения, звук. Решения — `docs/adr/`; чего там нет, то не решено.

Веб-версия (JS, эталон, с которого портирован движок, данные и арты) удалена из репозитория; последний коммит с ней — `4a0c664`. Достать файл: `git show 4a0c664:<путь>`, целиком — `git worktree add <папка> 4a0c664`. Комментарии в C# вида `deck-model.js:51` ссылаются на этот коммит.

## Где что лежит

- Код — `unity/Assets/MythicalWars/`: `Engine/` (сборка `MythicalWars.Engine`, без UnityEngine; данные карт — `Engine/Cards/`, вход `CardData.Parse`; движок боя — `Engine/Battle/`, вход `BattleEngine.Create`; проверка колоды — `Engine/Cards/DeckRules.cs`; сохранения — `Engine/Saves/`, вход `SaveStore`), `Game/` (`MythicalWars.Game`: VContainer, R3, UniTask, PrimeTween, Addressables, uGUI), экран боя — `Game/BattleScreen.cs` (ввод), `BattleTable` (виды по снимку), `BattlePlayback` (анимации по шагам движка `Engine/Battle/BattleEngine.Steps.cs`), коллекция и редактор колод — `Game/CollectionScreen.cs`, `CardGrid`, `DeckEditor`, выбор колод — `DeckScreen`, карта мира — `Game/WorldMapScreen.cs` (экран), `WorldMapWorld` (живая карта: камера, слои, частицы), арт `Art/Map/`, звук — `Game/Sound.cs`, `SoundCues`, файлы `Sound/`, запуск — `GameBootstrap` в сцене; шрифты `Fonts/`; `Tests/Engine/` и `Tests/Game/` (EditMode), арты `Art/`, данные `Data/card-data.json`, сцена `Scenes/Boot.unity`; настройки URP — `unity/Assets/Settings/`, пакеты — `unity/Packages/manifest.json`.
- Эталон паритета — `unity/TestData/`: `unity_battle_traces.json` (274 партии JS-движка пошагово) и `unity_deck_rules.json` (случаи `deck-model.js`). Сняты с веб-версии и заморожены: перегенерировать их больше нечем.
- Движок детерминирован: ГСЧ xorshift32 в состоянии, эффекты карт — `switch` по `CardId` внутри движка, отдельного DSL нет.
- Замороженные снимки источников (библиотека r165, квестовые колоды r21, кампания r21) — `docs/integration-2026-11-19/sources/`.
- Дизайн-документ — `docs/gdd/`.
- Передача между сессиями — `WORK_CONTEXT.md` (текущее), `TASK_JOURNAL.md` (история). Отчёты — `docs/`, `docs/README.md` — индекс.
- `docs/adr/` — принятые архитектурные решения, индекс `docs/adr/README.md`.
- `openspec/` — OpenSpec: `changes/<id>/` — фичи в работе (схема `schemas/mw-cycle`), `changes/archive/` — закрытые, `specs/` — живые требования, `plan.md` — очередь, `backlog.md` — хвосты с адресатом, `rules-divergences.md` — расхождения с ТЗ и правилами. Цикл — `docs/ai-pipeline.md`.
- Внешние документы (Google Docs, читать коннектором Google Docs, если подключён, иначе спросить человека): ТЗ `11IrO-VbDSetrU8EwKcoDpslu2O4b-3Kj`, Правила `1OASn6ccVzBsBOUT6LUa3K0PI9VBu2Af_XU1i7KoKwgg`, Библиотека `1R8VdNxiRgrvQLbToHcegzOGVNaUPEFxauaGS21ZZfFU`, журнал `18rHnUFzKSlCcZzfjRcVhyk-9gGRgz-DZjpzB1Yzy7-A`.

Не читать: `Library/`, `Temp/`, `obj/`, `Logs/`, `Build*/`, `*.csproj`, `*.sln`, `unity/TestData/` целиком (мегабайты — искать grep'ом); ассеты (`*.prefab`, `*.asset`, `*.unity`) — только точечно.

## Цикл работы над фичей

Фича — OpenSpec change `openspec/changes/<id>/` по схеме `mw-cycle`, вход — только `/feat-*` (не `/opsx`/`/openspec:*`). Триггеры состава, особые пути и гейты — `docs/ai-pipeline.md`; очередь — `openspec/plan.md`.

1. `/feat-brief <описание | id>` — recon → proposal → [specs] → [design] → tasks. Стоп: показ итога, ответы на вопросы. Запуск `/feat-run` — это утверждение. По поручению «сделай сам» цикл идёт без остановок (`docs/ai-pipeline.md`, «Автономный режим»).
2. `/feat-run <id>` — гейт `tools/claude/change-check.sh`, группы задач, проверки.
3. `/feat-review <id>` — `/simplify`, `reviewer` по контракту, `/code-review`; человек подтверждает находки; `review.md`.
4. `/feat-close <id>` — прогоны и QA, хвосты, ADR, ловушки, `WORK_CONTEXT.md`, архив, сообщение коммита. Коммит — только по «да».

Размер change и обязательные проверки решает «Карта рисков» `docs/ai-pipeline.md`; мелкая правка без change всё равно проходит её мысленно.

Находки не по задаче — строкой с адресатом в `openspec/backlog.md`.

## Контекст

- ADR читать по индексу `docs/adr/README.md`, целиком открывать только относящиеся к задаче.
- Тяжёлые поиски по коду отдавать агенту `Explore`, чтобы не забивать основной контекст.
- Граф кода graphify — по желанию (`pip install graphifyy`): `bash tools/claude/graph-refresh.sh`, затем `graphify explain <имя>` / `graphify query "<вопрос>"`. Это обзор, факты проверять grep'ом; `graphify-out/` целиком не читать. Без graphify скрипт молча пропускается.

## Проверка

- Компиляция без запуска Unity: `powershell -NoProfile -ExecutionPolicy Bypass -File tools/claude/compile-check.ps1` — все сборки из `unity/Assets` в порядке ссылок; `-Project MythicalWars.Game` — одна сборка и те, на которые она ссылается (корень `unity/` находится сам, иначе `-UnityRoot <путь>` или `MW_UNITY_ROOT`). Нужны сгенерированные Unity `*.csproj` (в Editor выбран внешний редактор кода). Новая сборка или ссылка в asmdef — сначала `recompile` в Editor, иначе `*.csproj` старые.
- Unity MCP — официальный, `unity mcp` по stdio (`.mcp.json`, сервер `unity-editor-mcp`); работает, только пока открыт Editor с этим проектом. Открыто несколько Editor — всегда `--project-path` на `unity/`, чужой проект не трогать. После правок `recompile`, дождаться `completed` в `recompile_status`, затем `console`. Без MCP — `unity command <имя> --<параметр> <значение> --project-path <путь>`.
- Тесты: MCP `run_tests` (синхронно, узкий фильтр). CI нет — тесты гоняются только в Editor.
- Движок боя: после правки `Engine/Battle/` — EditMode `BattleTraceTests` (каждый шаг 274 партий совпадает с замороженным JS-эталоном `unity/TestData/unity_battle_traces.json`). Осознанная смена поведения ломает эталон: обновлять его можно только по решению человека и с записью в `openspec/rules-divergences.md` (`docs/ai-pipeline.md`, риск «Паритет порта»).
- Проверка колоды: после правки `Engine/Cards/DeckRules.cs` — EditMode `DeckRulesTests` (ADR 0008).
- Данные карт: `Data/card-data.json` теперь источник данных — правка только по решению человека (см. «Правила»), затем EditMode-тесты `Engine/Cards` и `BattleTraceTests`; новая строка библиотеки — строка в `CardVocabulary.cs`, `Unknown` не заводить.
- Сохранения (`Engine/Saves/`, `Engine/Battle/BattleEngine.Save.cs`, ADR 0007): после правки состояния движка или формата файлов — EditMode `BattleSaveTests` и `SaveStoreTests`, затем полный круг `[Explicit]` `EveryBattleContinuesFromItsSaveAfterEveryStep` (около 10 минут, окно Editor на переднем плане; итог — в `TestResults.xml` папки игрока, ответ CLI может не дойти).
- Шрифты: `tools/export_unity_fonts.py` (прямые цифры), исходники — github.com/google/fonts, скачивание — с разрешения человека.
- Звук (ADR 0009): файлы — `tools/export_unity_sounds.py <папка с архивами Kenney>` (таблица «звук ← архив:путь» в шапке; архивы в репозитории не лежат, скачивание — с разрешения человека), затем меню «Mythical Wars/Rebuild sound»; события и громкости — `Game/SoundCues.cs`; после правки — EditMode `Sound*`.
- Арты: лица карт, портреты и поле в `Art/` нарисованы веб-версией и заморожены. Новый или изменённый арт — от человека; генератор — `tools/export_unity_battle_art.py` и `tools/export_unity_card_faces.js` в коммите `4a0c664`. Затем меню «Mythical Wars/Rebuild art». Слои карты мира `Art/Map/` — `tools/export_unity_world_map.py` из исходника `tools/world_map_source.png`, затем тоже «Rebuild art».
- OpenSpec: `openspec validate --all --strict` зелёный после правок в `openspec/`. Установка: `npm i -g @fission-ai/openspec@1.16.0`, `openspec config set telemetry.enabled false`.
- Задача не считается сделанной, пока тесты и проверки по «Гейтам» `docs/ai-pipeline.md` не зелёные или явно не помечены «не проверено: <причина>».

## Правила

- Не менять стоимость, характеристики, эффекты, тексты, редкость, `maxCopies` и состав колод без решения человека. Предложения агента — не утверждённые правила: вопрос в `## Вопросы` proposal.
- Не очищать и не переписывать сохранения игрока (`%USERPROFILE%\AppData\LocalLow\Mythical Wars\Mythical Wars`), чтобы обойти проверку. Миграция — только с сохранением исходных данных до успешной записи.
- Движок детерминирован: ГСЧ xorshift32 в состоянии, порядок обхода фиксирован. Правка, меняющая последовательность случайных чисел или порядок срабатываний, — это смена поведения (риск «Правила боя»).
- Новый код — в стиле соседнего кода того же файла.
- Тексты интерфейса — русские, тексты карт — белорусские; не переводить и не «исправлять» их без решения человека.
- Диагностические `Debug.Log` и одноразовые скрипты убирать до коммита.
- После задачи — обновить `WORK_CONTEXT.md`: что сделано, чем проверено, что осталось (человек требует передачу и список оставшихся этапов).

## Известные ловушки

- Первое открытие `unity/` (без `Library`) показывает окна «URP Material upgrade» и «Importing scoped registries»; пока они открыты, `unity status` отвечает `starting`, а команды MCP — таймаутом. Закрыть окна в Editor.
- Проект Unity по длинному пути (больше ~100 символов до `unity/`) упирается в предел Windows 260: шейдеры пакета URP не импортируются, `DirectoryNotFoundException` в консоли. Чистый клон для проверки — по короткому пути (`subst`).
- Unity CLI 1.0 новее пакета `com.unity.pipeline` 0.8.0: каждый `unity status` пишет в консоль Editor ошибку «No command named 'editor status'». Это не ошибка проекта; перед проверкой консоли — `clear_console`, состояние — командой `editor_status`.
- Unity MCP `capture_game_view` с `save_path` пишет кадр внутрь `Assets/` (появляется ассет и `.meta`): кадры в файл снимать `unity command screenshot --output <абсолютный путь> --width <ш> --height <в>` в `.design-cache/` (захватывает и интерфейс поверх камеры). Сборка и Play Mode в Editor без фокуса идут, только пока к нему обращаются (опрос `build_status`, `wait_for`).
- Новое поле состояния движка (`BattleState`, `PlayerState`, `Minion`, …) — поле в `BattleEngine.Save.cs` (`WriteState`, `ReadState`) и версия формата `battle.json` +1; без этого партия после «Продолжить» молча теряет поле. Play Mode пишет в папку игрока: после проверок убрать свои `battle.json` и `settings.json`.
- Долгий прогон тестов в Editor без фокуса идёт в разы медленнее; после таймаута `run_tests` Editor может перестать отвечать на команды (`editor_status` — таймаут при состоянии `ready`) — тогда перезапуск Editor. Два открытых Editor пишут в один `Editor.log`: чужие строки не относятся к проекту.
- Цель рендера камеры URP (`RenderTexture`) — только с буфером глубины (`D16_UNorm` в `WorldMapWorld`): без глубины рендер-граф пишет ошибки в консоль каждый кадр.
- Тесты читают эталон из `unity/TestData/` по пути `Application.dataPath/../TestData`: папку не переносить внутрь `Assets/` (импорт мегабайтного JSON как TextAsset).
- Shell агента (PowerShell, Git Bash) может видеть папку игрока `%USERPROFILE%\AppData\LocalLow\...` через песочницу: его записи туда оседают в своём слое и игре не видны, а видит он свой устаревший снимок. Папку игрока проверять и восстанавливать изнутри Unity (`eval`: `Application.persistentDataPath`, `File.Copy`, sha256).
- В PowerShell `bash` может оказаться WSL (`C:\Windows\system32\bash.exe`): скрипты `tools/claude/*.sh` запускать через инструмент Bash (Git Bash) или хуки.

## Git

- Коммитить только по явной просьбе человека. Один коммит — один осмысленный шаг. Историю `main` не переписывать, без force.
- Сообщение — одна строка `<type>(<scope>): <summary>`, без тела: английский, повелительная форма, со строчной буквы, без точки, вся строка до 72 символов. Сообщения git по умолчанию (`Merge branch '…'`, `Revert "…"`, `fixup! …`) допустимы. После пустой строки можно git-трейлеры (`Co-Authored-By:`, `Signed-off-by:`).
- type: `feat` — новое поведение; `fix` — исправление бага; `refactor` — структура без смены поведения; `perf` — производительность; `art` — арт, анимации, вёрстка без логики; `test` — тесты; `docs` — документы, ADR, спеки; `build` — сборка, CI; `chore` — харнес, инструменты, чистка.
- scope — зона или id OpenSpec change (`battle`, `deck`, `hud`, `art`, `unity-port`, `harness`, …).
- Коммиты Claude проверяет PreToolUse-хук `tools/claude/commit-msg-check.sh` (`.claude/settings.json`); вручную: `bash tools/claude/commit-msg-check.sh --message "<сообщение>"`.
