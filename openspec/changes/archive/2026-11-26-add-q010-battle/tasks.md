# Tasks

## 1. Выгрузка данных

- [x] 1.1 `tools/export_unity_card_data.cjs`: `version` 2; у колоды `heroName`, `questId` между `classId` и `source`, только если они есть в веб-колоде; раздел `quests` из `mw-q010-data.js` и `mw-q010-training.js` по контракту design (поля и порядок); `node tools/export_unity_card_data.cjs` переписывает `unity/Assets/MythicalWars/Data/card-data.json` — в диффе файла только версия, два поля у двух колод и раздел `quests`
- [x] 1.2 `tests/unity_card_data.test.cjs`: версия 2; поля колод Q010 равны `mw-q010-data.js`; запись `quests` равна источнику поле в поле; `makeGame` с опциями как `deckgame.js:1063-1068` даёт сопернику `enemyHeroName`, `enemyClass`, `enemyHealth`, `enemyArmor`, а игроку — `classId` вместо имени и броню 0; прочие тесты файла зелёные; `node --test tests/unity_card_data.test.cjs`

## 2. Движок: чтение условий и опции квеста

- [x] 2.1 `Engine/Cards/DeckDefinition.cs`, новый `Engine/Cards/QuestDefinition.cs` (+ `.meta` создаёт Unity), `Engine/Cards/CardData.cs`: версия 2, раздел `quests`, необязательные `heroName`/`questId` колод, правила чтения и метка `quests[<questId>]` по контракту; compile-check `-Project MythicalWars.Engine`
  - отклонение: внутренний конструктор `DeckDefinition` получил `heroName`/`questId` необязательными параметрами (`= null`), чтобы тестовые колоды `BattleGuardTests`/`BattleTraceTests` собирались без правок; публичный API — по контракту
- [x] 2.2 `Engine/Battle/BattleTypes.cs`: `BattleOptions.ForQuest` по контракту
- [x] 2.3 `Tests/Engine/CardDataTests.cs`, `CardDataErrorTests.cs`: версия 2 и `"quests":[]` в образце JSON; Q010 прочитан (час, профили, колоды-ссылки, имя, класс, здоровье, броня; `HeroName`/`QuestId` колод Q010, `null` у прочих); ошибки: нет раздела, неизвестное поле, `hour` 24, один профиль, неизвестная колода, неизвестный класс, повтор `questId`, версия 1
- [x] 2.4 Новый `Tests/Engine/QuestTests.cs`: `BattleEngine.Create` с `ForQuest` — время 8, `TimeMode.Floor`, профили `campaign`, у соперника имя, класс, здоровье и броня из `QuestDefinition`, у игрока имя `ClassId` и броня 0; `HeroPower` обоих — «Сила закрыта для текущего профиля кампании.»; два вызова `ForQuest` не делят массивы; EditMode-тесты `CardData*`, `Quest*` зелёные

## 3. Записанные партии Q010

- [x] 3.1 `tools/export_unity_battle_traces.cjs`: после 270 партий — 4 партии Q010 по контракту (поле `quest`); `node tools/export_unity_battle_traces.cjs` — первые 270 партий в фикстуре не изменились (сравнить с `git show HEAD:tests/fixtures/unity_battle_traces.json`)
- [x] 3.2 `Tests/Engine/BattleTraceTests.cs`: опции партии с `quest` — `ForQuest` + seed и первый игрок; ожидаемое число 274; `tests/unity_battle_traces.test.cjs` — число партий, если проверяется; `AGENTS.md` «270 партий» → 274; EditMode `BattleTraceTests` и `node --test tests/unity_battle_traces.test.cjs` зелёные
  - отклонение: `tests/unity_battle_traces.test.cjs` число партий не проверяет — не менялся

## 4. Меню и экран боя

- [x] 4.1 `Game/MainMenu.cs`: пункт «Тренировочный бой» по контракту (позиции, порядок появления); `Game/GameBootstrap.cs`: вход в Q010, общий `OpenBattle`, «Ещё раз»/«Начать заново» повторяют Q010; обычный бой без изменений
- [x] 4.2 `Game/BattleScreen.cs`, `Game/BattleDialogs.cs`: необязательная строка условий в окне замены по контракту; в обычном бою окно прежнее; compile-check всех сборок

## 5. Проверка

- [x] 5.1 `node --test tests/*.test.cjs tests/*.test.js` и `node tests/node_deck_battle_tests.cjs` зелёные (6 падений «manifest modified» при `core.autocrlf=true` — ловушка AGENTS.md, не регрессия); `node --test tests/unity_*.test.cjs` зелёный
  - 2026-11-26: node 330/336 — шесть падений «manifest modified» (CRLF рабочей копии, ловушка AGENTS.md), 14/14; `unity_*` 8/8
- [x] 5.2 compile-check всех сборок; EditMode-тесты целиком зелёные, включая 274 партии
  - 2026-11-26: compile-check 4 сборки OK; EditMode 110/110, 274 партии без записи шагов и с записью
- [x] 5.3 [Данные карт] дифф `card-data.json` — только версия, `heroName`/`questId` двух колод и раздел `quests`; числа, тексты карт и составы не изменены; `node tools/sync_approved_three_decks.cjs` проходит; все 5 колод валидны 30/30 (`tests/unity_card_data.test.cjs`)
  - 2026-11-26: дифф `card-data.json` — версия, `heroName`/`questId` двух колод, раздел `quests`; сверено ревью и Node-тестом
  - не проверено: `tools/sync_approved_three_decks.cjs` — скрипт устарел и падает до правок (`openspec/backlog.md`)
- [x] 5.4 [Паритет порта] 4 партии Q010 совпадают с JS на каждом шаге (`BattleTraceTests`); замена: CSV `examples/selfplay_24_matches_v2.1A.csv` — устарел и Q010 не содержит (`openspec/backlog.md`), сверка партиями сильнее
  - 2026-11-26: 4 партии Q010 совпали с JS на каждом шаге; первые 270 партий фикстуры не изменились
- [x] 5.5 [Вёрстка и устройства] Play Mode: главное меню с четырьмя пунктами и окно замены Q010 со строкой условий — 1920×1080 и 1024×768, ничего не обрезано и не перекрыто, белорусские буквы имени видны; окно замены обычного боя без строки; кадры в `.design-cache/add-q010-battle/captures/` (снимать `screenshot` с абсолютным путём, не `capture_game_view` с `save_path`)
  - 2026-11-26: Game View 1920×1080, `unity command screenshot` — `4-menu-1920.png` (четыре пункта 520/620/720/820, «Тренировочный бой» в ширину 620 помещается), `4-mulligan-q010-1920.png` и `4-mulligan-q010-5cards-1920.png` (две строки условий между подсказкой и картами, не налезают на значки стоимости и при 3, и при 5 картах; «ў», «і» в «Міраслаў, настаўнік дружыны» видны), `4-mulligan-regular-1920.png` (строки нет, `Notice` не создан); 1024×768 — тем же `screenshot --width 1024 --height 768` (`4-menu-1024.png`, `4-mulligan-q010-1024.png`, `4-mulligan-regular-1024.png`): сцена вписана с полями, ничего не обрезано. Не проверено: размер окна Game View 1024×768 (кадр 1024 — рендер камеры командой, не смена разрешения окна)
- [x] 5.6 [Расхождение с правилами] раздел «Правила» recon сверен; решения в «Вопросах» proposal; строки про награды Q010 и `PROFILE-TRAINING-DEMO` есть в `openspec/rules-divergences.md`
  - 2026-11-26: строки 7–8 `rules-divergences.md` «ждёт решения»; решения в «Вопросах»
- [x] 5.7 Критерии: партия Q010 в Play Mode доиграна до итога — час на часах 08:00 в начале, сила героя отказывает с причиной, бот силу не применяет; «Ещё раз» и «Начать заново» из паузы снова дают Q010; «Играть» ведёт к выбору колод, как раньше; консоль без ошибок
  - 2026-11-26: Play Mode, «Тренировочный бой» → партия Q010 (игрок первым, только «Завершить ход») доиграна до «Поражение» (`4-result-q010-1920.png`): в начале `Time` 8, часы 08:00 (`4-battle-q010-start-1920.png`), профили `campaign`/`campaign`, соперник «Міраслаў, настаўнік дружыны», колода «Воин — тренировочный лагерь», здоровье 30, броня 0; `HeroPower` обоих — «Сила закрыта для текущего профиля кампании.», нажатие силы героя (метод экрана) не действует; `HeroPowerUsed` бота за всю партию ни разу не true; «Ещё раз» и «Начать заново» из паузы — снова Q010 (`Mulligan`, час 8, строка условий); «Выйти в меню» из паузы — главное меню; «Играть» → выбор колод → обычный бой (час 14, `approved-three-decks`, без строки условий). Консоль: ошибок проекта нет (только таймаут `/api/exec` сервера MCP на первом eval). Не проверено: кнопка «В меню» окна итога (тот же обратный вызов `ShowMenu`, что у «Выйти в меню»), всплывающее сообщение отказа силы на кадре
- [x] 5.8 Сборка Windows без ошибок, запуск: меню и старт Q010 без исключений
  - 2026-11-26: сборка Windows 0 ошибок, 171 МБ; запуск 1600×900 — меню с пунктом «Тренировочный бой», исключений в журнале нет
  - не проверено: старт Q010 в собранной игре (нужна мышь) — проверен в Play Mode
- [x] 5.9 `openspec validate add-q010-battle --strict` зелёный
  - 2026-11-26: valid

## Анализ

Противоречия: нет. Опции и движок не меняют правил (recon, «Риски»); формат расширяет ADR 0002; очередь `openspec/plan.md` пуста, зависимостей нет.
Пробелы: показ имени соперника постоянно (ТЗ «отображается в Q010») — только в окне замены, HUD имени — бэклог; награды Q010 и смысл `PROFILE-TRAINING-DEMO` не определены и в вебе — `openspec/rules-divergences.md`; `TimerMs` и `OpponentProfile` читаются, но в Unity не используются (как в вебе: таймер 0, профиль без поведения).
Легаси: `heroName` колоды игрока («Свой персонаж») выгружается, но бой его не использует, как веб (`deckgame.js:1066`) — остаётся данными до кампании; колоды Q010 остаются и в общем выборе колод, как в вебе.
