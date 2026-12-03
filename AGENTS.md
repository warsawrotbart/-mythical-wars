## Текущая рабочая ветка

Работа ведётся в Unity, в `unity/` той же рабочей копии. Для актуальных источников данных и процедуры экспорта см. [Источники данных Unity](docs/UNITY_DATA_SOURCES.md). Для проверок используйте Unity Edit Mode и Play Mode. Указания ниже о запуске веб-версии, веб-фикстурах, сравнении движков и браузерной публикации относятся к архивной ветке `codex/archive-web-before-unity-only`.

# Мифические войны — инструкция для AI-агентов

Коллекционная карточная игра. Сейчас две части:
- **веб-версия** — vanilla JS/CSS/Canvas без сборщика, публикуется на GitHub Pages; это рабочая игра и эталон поведения;
- **Unity-порт** — `unity/`: Unity 6000.3.26f1, URP, Windows. Играбельный бой против бота: данные карт, движок, меню и экран боя. Решения — `docs/adr/`; чего там нет, то не решено.

## Где что лежит

- Правила боя — `battle-engine.js` (чистый детерминированный модуль `MW_GAME_ENGINE`, без DOM, работает в Node). Эффекты карт — `switch(cardId)` внутри движка, отдельного DSL нет.
- Данные карт — `card-catalog.js` (`MW_CANONICAL_CARDS`, стартовые колоды `MW_APPROVED_EXAMPLE_DECKS`), источник — таблица «Библиотека карт»; синхронизация — `tools/sync_approved_three_decks.cjs` из `tests/fixtures/approved_three_decks_2026-11-18.json`. `v05-library-seed.js`, `approved-test-content.js` — производные копии.
- Колоды — `deck-model.js`; бой в UI — `deckgame.js`; повторы — `battle-replay.js`; сохранения партии — `battle-storage.js`; очередь событий для анимаций — `battle-presentation.js`, тайминги — `battle-motion-config.js`.
- Шаблон карты — `v05/production/editor_manifest.json` (слои, слоты, палитры, правила текста), рендер — `battle-v05-card-bridge.js`. Раскладка поля 1920×1080 — `battlefield-v02/` (упакован, `tools/unpack_battlefield.py`).
- Арты карт — `test-art/<ID>.webp`; каталог — `mw-test-art-catalog.js` → `mw-ready-art-v05S23.js` → `mw-necromancer-art.js` → `mw-militia-art.js`; реестры `*_ART_*REGISTRY*.json`, `*_MANIFEST_*.json`.
- Учебный бой Q010 — `mw-q010-data.js`, `mw-q010-training.js`. 3D-гавань (WebGL 1) — `arena-3d-v2.1H.js`, `arena-3d-harbor.js`, геометрия `arena-art/harbor-draft.mwmesh` (экспорт из Blender — `tools/export_harbor_arena.py`).
- Замороженные снимки источников (библиотека r165, квестовые колоды r21, кампания r21) — `docs/integration-2026-11-19/sources/`, сверка — `T01`–`T04` там же.
- Входы: `index.html` (игра, коллекция, колоды, бой), `v05-dynamic.html` (редактор карт). Порядок подключения скриптов — `index.html`.
- Unity — код в `unity/Assets/MythicalWars/`: `Engine/` (сборка `MythicalWars.Engine`, без UnityEngine; данные карт — `Engine/Cards/`, вход `CardData.Parse`; движок боя — `Engine/Battle/`, вход `BattleEngine.Create`; проверка колоды — `Engine/Cards/DeckRules.cs`; сохранения — `Engine/Saves/`, вход `SaveStore`), `Game/` (`MythicalWars.Game`: VContainer, R3, UniTask, PrimeTween, Addressables, uGUI), экран боя — `Game/BattleScreen.cs` (ввод), `BattleTable` (виды по снимку), `BattlePlayback` (анимации по шагам движка `Engine/Battle/BattleEngine.Steps.cs`), коллекция и редактор колод — `Game/CollectionScreen.cs`, `CardGrid`, `DeckEditor`, выбор колод — `DeckScreen`, звук — `Game/Sound.cs`, `SoundCues`, файлы `Sound/`, запуск — `GameBootstrap` в сцене; шрифты `Fonts/`; `Tests/Engine/` и `Tests/Game/` (EditMode), арты `Art/`, данные `Data/card-data.json` (руками не править), сцена `Scenes/Boot.unity`; настройки URP — `unity/Assets/Settings/`, пакеты — `unity/Packages/manifest.json`.
- Передача между сессиями — `WORK_CONTEXT.md` (текущее), `TASK_JOURNAL.md` (история). Отчёты — `docs/`, `docs/README.md` — индекс.
- `docs/adr/` — принятые архитектурные решения, индекс `docs/adr/README.md`.
- `openspec/` — OpenSpec: `changes/<id>/` — фичи в работе (схема `schemas/mw-cycle`), `changes/archive/` — закрытые, `specs/` — живые требования, `plan.md` — очередь, `backlog.md` — хвосты с адресатом, `rules-divergences.md` — расхождения с ТЗ и правилами. Цикл — `docs/ai-pipeline.md`.
- Внешние документы (Google Docs, читать коннектором Google Docs, если подключён, иначе спросить человека): ТЗ `11IrO-VbDSetrU8EwKcoDpslu2O4b-3Kj`, Правила `1OASn6ccVzBsBOUT6LUa3K0PI9VBu2Af_XU1i7KoKwgg`, Библиотека `1R8VdNxiRgrvQLbToHcegzOGVNaUPEFxauaGS21ZZfFU`, журнал `18rHnUFzKSlCcZzfjRcVhyk-9gGRgz-DZjpzB1Yzy7-A`.

Не читать целиком: `assets-data.js`, `warlock-card-art-v2.1I.js`, `editor-default-assets-v2.1F.js`, `battle-card-embedded-v2.1C.js`, `figma-card-assets-v2.1E.js` (base64-копии картинок, мегабайты), `card-catalog.js` (одна минифицированная строка — искать grep'ом), `_site/`, `docs/archive/`, `template-archives/`, картинки без нужды. Unity: `Library/`, `Temp/`, `obj/`, `Build*/`, `*.csproj`, `*.sln`; ассеты (`*.prefab`, `*.asset`, `*.unity`) — только точечно.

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

Веб-версия (из корня; Node.js для тестов, Python 3.9+ для сборки) — те же шаги, что в CI `.github/workflows/ci.yml`:
- `node --test tests/*.test.cjs tests/*.test.js` — все логические и DOM-тесты; `node tests/node_deck_battle_tests.cjs` — отдельно, glob его не берёт.
- `py -3 tools/unpack_battlefield.py --dest battlefield-v02`, затем `py -3 tools/check_static_site.py`, `py -3 tools/build_pages.py`, `py -3 tools/check_static_site.py --root _site`.
- Браузер: `.claude/launch.json` → `mw-local` (http://127.0.0.1:8000/index.html; сначала распаковка поля). Только HTTP, не `file://`.

Unity-порт:
- Компиляция без запуска Unity: `powershell -NoProfile -ExecutionPolicy Bypass -File tools/claude/compile-check.ps1` — все сборки из `unity/Assets` в порядке ссылок; `-Project MythicalWars.Game` — одна сборка и те, на которые она ссылается (корень `unity/` находится сам, иначе `-UnityRoot <путь>` или `MW_UNITY_ROOT`). Нужны сгенерированные Unity `*.csproj` (в Editor выбран внешний редактор кода). Новая сборка или ссылка в asmdef — сначала `recompile` в Editor, иначе `*.csproj` старые.
- Unity MCP — официальный, `unity mcp` по stdio (`.mcp.json`, сервер `unity-editor-mcp`); работает, только пока открыт Editor с этим проектом. Открыто несколько Editor — всегда `--project-path` на `unity/`, чужой проект не трогать. После правок `recompile`, дождаться `completed` в `recompile_status`, затем `console`. Без MCP — `unity command <имя> --<параметр> <значение> --project-path <путь>`.
- Данные карт: после правки `card-catalog.js`, `approved-test-content.js`, `mw-q010-data.js`, `mw-q010-training.js` или токенов движка — `node tools/export_unity_card_data.cjs`, `node --test tests/unity_card_data.test.cjs` и EditMode-тесты (CI Unity не запускает); новая строка библиотеки — строка в `CardVocabulary.cs`, `Unknown` не заводить.
- Движок боя: после правки `battle-engine.js` — `node tools/export_unity_battle_traces.cjs` и EditMode `BattleTraceTests` (каждый шаг 274 партий совпадает с JS); расхождение — `node tools/export_unity_battle_traces.cjs --state <партия> <шаг>` рядом с выводом теста.
- Проверка колоды: после правки `deck-model.js` или сортировки `deckgame.js` — `node tools/export_unity_deck_rules.cjs`, `node --test tests/unity_deck_rules.test.cjs` и EditMode `DeckRulesTests` (ADR 0008).
- Сохранения Unity (`Engine/Saves/`, `Engine/Battle/BattleEngine.Save.cs`, ADR 0007): после правки состояния движка или формата файлов — EditMode `BattleSaveTests` и `SaveStoreTests`, затем полный круг `[Explicit]` `EveryBattleContinuesFromItsSaveAfterEveryStep` (около 10 минут, окно Editor на переднем плане; итог — в `TestResults.xml` папки игрока, ответ CLI может не дойти).
- Шрифты Unity: `tools/export_unity_fonts.py` (прямые цифры), исходники — github.com/google/fonts, скачивание — с разрешения человека.
- Звук Unity (ADR 0009): файлы — `tools/export_unity_sounds.py <папка с архивами Kenney>` (таблица «звук ← архив:путь» в шапке; архивы в репозитории не лежат, скачивание — с разрешения человека), затем меню «Mythical Wars/Rebuild sound»; события и громкости — `Game/SoundCues.cs`; после правки — EditMode `Sound*`.
- Арты Unity: лица карт и портреты рисует веб — после правки карт `tools/export_unity_battle_art.py` (порядок в шапке файла), затем меню «Mythical Wars/Rebuild art».
- Тесты: MCP `run_tests` (синхронно, узкий фильтр). Движок C# — EditMode-тесты, сверка с JS-эталоном (`docs/ai-pipeline.md`, риск «Паритет порта»).

Общее:
- OpenSpec: `openspec validate --all --strict` зелёный после правок в `openspec/`. Установка: `npm i -g @fission-ai/openspec@1.16.0`, `openspec config set telemetry.enabled false`.
- Задача не считается сделанной, пока тесты и проверки по «Гейтам» `docs/ai-pipeline.md` не зелёные или явно не помечены «не проверено: <причина>».

## Правила

- Не менять стоимость, характеристики, эффекты, тексты, редкость, `maxCopies` и состав колод без решения человека. Предложения агента — не утверждённые правила: вопрос в `## Вопросы` proposal.
- Не очищать и не переписывать IndexedDB/localStorage пользователя (колоды, арты, сохранения), чтобы обойти проверку. Миграция — только с сохранением исходных данных до успешной записи.
- Движок детерминирован: ГСЧ xorshift32 в состоянии (`randomState`), порядок обхода фиксирован. Правка, меняющая последовательность случайных чисел или порядок срабатываний, — это смена поведения (риск «Правила боя»).
- Не удалять файлы и ресурсы по старому номеру версии в имени (`v2.1x`, `v05Sxx`): они могут быть активными зависимостями `index.html`. Сначала grep по `index.html`, `v05-dynamic.html`, `tools/build_pages.py`.
- Не править вручную встроенные base64-пакеты и упакованный `battlefield-v02/source-pack`: они собраны из исходных файлов.
- Новый код — в стиле соседнего кода того же файла; не добавлять фреймворки и сборщики в веб-версию без ADR.
- Тексты интерфейса — русские, тексты карт — белорусские; не переводить и не «исправлять» их без решения человека.
- Диагностические `console.log` / `Debug.Log` и одноразовые скрипты убирать до коммита.
- После задачи — обновить `WORK_CONTEXT.md`: что сделано, чем проверено, что осталось (человек требует передачу и список оставшихся этапов).

## Известные ловушки

- Открытие `index.html` через `file://` — не то же, что HTTP: составные Canvas-карты могут не собраться; `file://`, `127.0.0.1`, `localhost` и Pages — разные хранилища браузера.
- Изображения поля (`battlefield-v02/board_assets`, `clock_assets`, `hero`, `battlefield_layout_v02.json`) генерируются распаковкой и не коммитятся; без распаковки поле и статическая проверка ломаются.
- Применённый CSS поля — стопка из ~10 файлов-переопределений с `!important`; координаты брать из `battlefield_layout_v02.json`, а не из CSS.
- Проверка колоды в редакторе использует исходный `catalog`, бой — `battleCatalog` с локальными переопределениями: колода может быть валидной в редакторе и молча скрытой в бою (`renderBattleDeckOptions`). Отсутствующая стартовая колода не восстанавливается при `samples-seeded=true`.
- Сохранение партии принимается только с `contentVersion` из списка движка (`LEGACY_RULES`, `MILITIA_PREVIEW_RULES`, `CURRENT_RULES`), и старая партия доигрывается по старым правилам: ветки `legacyRules(s)` и сравнения с `CURRENT_RULES` — не мёртвый код.
- Литерал `TOKENS` в `battle-engine.js` перекрыт по значениям, но задаёт порядок токенов (TKN-006 раньше TKN-005) в состоянии партии и контрольных суммах повторов: не удалять без сохранения порядка.
- Шрифтов DejaVu Serif в `v05/production/fonts/` нет (только лицензия) — рендер падает на Georgia.
- Синтетический `visibilitychange` — не проверка скрытой вкладки; частота rAF — не GPU FPS.
- Номер v05.11/v05.16 в документах и интерфейсе не определяет текущий коммит: точный — `git rev-parse HEAD`.
- При `core.autocrlf=true` (Windows) текстовые файлы в рабочей копии получают CRLF, и проверки SHA-256 (`editor_manifest.json`, защищённые ассеты) падают: 6 тестов `node --test` и `check_static_site.py` — «manifest modified», хотя в git файл верный (`git show HEAD:<путь> | sha256sum`). Это не регрессия; для зелёного локального прогона нужна копия с `core.autocrlf=false`.
- Первое открытие `unity/` (без `Library`) показывает окна «URP Material upgrade» и «Importing scoped registries»; пока они открыты, `unity status` отвечает `starting`, а команды MCP — таймаутом. Закрыть окна в Editor.
- Проект Unity по длинному пути (больше ~100 символов до `unity/`) упирается в предел Windows 260: шейдеры пакета URP не импортируются, `DirectoryNotFoundException` в консоли. Чистый клон для проверки — по короткому пути (`subst`).
- Unity CLI 1.0 новее пакета `com.unity.pipeline` 0.8.0: каждый `unity status` пишет в консоль Editor ошибку «No command named 'editor status'». Это не ошибка проекта; перед проверкой консоли — `clear_console`, состояние — командой `editor_status`.
- Unity MCP `capture_game_view` с `save_path` пишет кадр внутрь `Assets/` (появляется ассет и `.meta`): кадры в файл снимать `unity command screenshot --output <абсолютный путь> --width <ш> --height <в>` в `.design-cache/` (захватывает и интерфейс поверх камеры). Сборка и Play Mode в Editor без фокуса идут, только пока к нему обращаются (опрос `build_status`, `wait_for`).
- Новое поле состояния движка Unity (`BattleState`, `PlayerState`, `Minion`, …) — поле в `BattleEngine.Save.cs` (`WriteState`, `ReadState`) и версия формата `battle.json` +1; без этого партия после «Продолжить» молча теряет поле. Play Mode пишет в папку игрока (`%USERPROFILE%\AppData\LocalLow\Mythical Wars\Mythical Wars`): после проверок убрать свои `battle.json` и `settings.json`.
- Долгий прогон тестов в Editor без фокуса идёт в разы медленнее; после таймаута `run_tests` Editor может перестать отвечать на команды (`editor_status` — таймаут при состоянии `ready`) — тогда перезапуск Editor. Два открытых Editor пишут в один `Editor.log`: чужие строки не относятся к проекту.
- В PowerShell `bash` может оказаться WSL (`C:\Windows\system32\bash.exe`): скрипты `tools/claude/*.sh` запускать через инструмент Bash (Git Bash) или хуки.

## Git

- Коммитить только по явной просьбе человека. Один коммит — один осмысленный шаг. Историю `main` не переписывать, без force.
- Сообщение — одна строка `<type>(<scope>): <summary>`, без тела: английский, повелительная форма, со строчной буквы, без точки, вся строка до 72 символов. Сообщения git по умолчанию (`Merge branch '…'`, `Revert "…"`, `fixup! …`) допустимы. После пустой строки можно git-трейлеры (`Co-Authored-By:`, `Signed-off-by:`).
- type: `feat` — новое поведение; `fix` — исправление бага; `refactor` — структура без смены поведения; `perf` — производительность; `art` — арт, анимации, вёрстка без логики; `test` — тесты; `docs` — документы, ADR, спеки; `build` — сборка, Pages, CI; `chore` — харнес, инструменты, чистка.
- scope — зона или id OpenSpec change (`battle`, `deck`, `card-editor`, `battlefield`, `hud`, `art`, `unity-port`, `harness`, …).
- Коммиты Claude проверяет PreToolUse-хук `tools/claude/commit-msg-check.sh` (`.claude/settings.json`); вручную: `bash tools/claude/commit-msg-check.sh --message "<сообщение>"`.
