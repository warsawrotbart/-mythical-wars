# Recon

## Код

JS-эталон (веб):
- `mw-q010-data.js:8-11` — две колоды Q010 (`D_START_MILITIA`, `D_TRAINING_WARRIOR`) с полями `deckId`, `name`, `classId`, `heroName`, `questId`, `counts`; `mw-q010-data.js:12-21` — `questId:"Q010"`, `hour:8`, `playerDeckId`, `enemyDeckId`, `enemyHeroName:"Міраслаў, настаўнік дружыны"`, `enemyClass:"Воин"`, `enemyHealth:30`, `enemyArmor:0`, `decks`.
- `mw-q010-training.js:9-20` — `MW_Q010_TRAINING`: `id`, `hour` (из данных), `timerMs:0`, `opponentProfile:"PROFILE-TRAINING-DEMO"`, `player`/`opponent` — колоды с `source:"Игровые колоды для квестов / Составы / Q010"`, `heroProfiles:["campaign","campaign"]`, `rewardSource` (служебная строка про награды).
- `index.html:451` — кнопка `battleQ010PreviewBtn` «⚔ Q010 · Тренировочный бой», `title`: «Тестовый сценарий Q010: 08:00, без таймера и сил героя; не выдаёт награды кампании». Это единственное место, где условие показано игроку до боя.
- `deckgame.js:1496-1498` — кнопка вызывает `startBattle(window.MW_Q010_TRAINING)`.
- `deckgame.js:1054` — колоды берутся из `q010.player`/`q010.opponent`; `deckgame.js:1062` — таймер хода `q010.timerMs` (0 — без таймера); `deckgame.js:1063-1068` — `makeGame(a, b, source, {timeMode: <выбор battleTimeMode>, hour: q010.hour, heroNames: [undefined, q010.opponent.heroName], heroProfiles: [...q010.heroProfiles]})`. `seed` и `firstPlayer` не передаются — случайные, как в обычном бою.
- `index.html:404` — `battleTimeMode` по умолчанию `floor` («Правила: округлять вниз»).
- Не используются при старте боя: `opponentProfile`, `enemyHealth`, `enemyArmor`, `enemyClass`, `enemyHeroName` (то же значение берётся из колоды), `heroName` колоды игрока «Свой персонаж» (передаётся `undefined`), `questId` колод, `rewardSource`. grep `PROFILE-TRAINING-DEMO` — только `mw-q010-training.js:15`.
- `deckgame.js:1727-1737` — колоды Q010 один раз засеиваются в пользовательские колоды (метка `q010-samples-seeded`); в Unity хранилища колод нет.
- `battle-engine.js:313-347` `makeGame`: ГСЧ → первый игрок → игроки (перемешивание колод) → `time = opts.hour ?? rng`; `heroName = opts.heroNames[owner] ?? (известный профиль ? имя героя : classId)` (`:327`); броня 10 только у Воина с профилем `ragvalod`/`approved-three-decks` (`:328`), иначе 0; здоровье 30 (`:326`).
- `battle-engine.js:253-254` — сила героя закрыта, если профиль не `demo-unlocked`/`approved-three-decks`/id героя: «Сила закрыта для текущего профиля кампании.» — для `campaign` у обеих сторон, бот силу тоже не применяет.
- `hero-hud-v05S11.js:13,177` — HUD веба пишет `heroName` заголовком над героем; так игрок видит «Міраслаў, настаўнік дружыны».
- Подсказок, сценарных шагов, особого ИИ у Q010 в вебе нет: grep `Q010|q010|MW_Q010` по `*.js`, `*.html` — только места выше. Тестов, фиксирующих условия Q010, нет (`tests/*.test.cjs` — grep).

Unity:
- `tools/export_unity_card_data.cjs:21-27` — колоды Q010 выгружаются из `mw-q010-training.js`, функция `deck` (`:22`) оставляет только `deckId, name, classId, source, counts`: `heroName`, `questId` и условия боя теряются. Формат `version:1` (`:28`).
- `tests/unity_card_data.test.cjs:12-14` — файл равен выгрузке; `:15-26` — 5 колод, версия 1; `:27-37` — карты партии совпадают побайтно; `:38-45` — колоды валидны 30/30.
- `Engine/Cards/CardData.cs:13-16` — `FormatVersion = 1`, корневые поля `format, version, cards, tokens, heroes, decks`; `:33` — поля колоды; `:108-129` `ReadDeck`; `:146-154` — неизвестное поле — ошибка.
- `Engine/Cards/DeckDefinition.cs:5-24` — `DeckId, Name, ClassId, Class, Source, Cards`, без имени героя и квеста.
- `Engine/Battle/BattleTypes.cs:57-65` — `BattleOptions`: `Seed, FirstPlayer, Hour, TimeMode, HeroProfiles` (по умолчанию `campaign`×2), `HeroNames`. Всё, что нужно Q010, движок уже принимает.
- `Engine/Battle/BattleEngine.cs:44-103` — `Create`/`Start`/`CreatePlayer` повторяют `makeGame` в том же порядке ГСЧ; `:94` — имя, `:96` — броня, как `battle-engine.js:327-328`.
- `Engine/Battle/BattleEngine.Combat.cs:608-650` — `HeroPower`; `:643-644` — закрытая сила для `campaign`.
- `Game/GameBootstrap.cs:43-73` — меню → выбор колод → `OpenBattle`: опции собраны в Game (`:66-70`: `TimeMode.Floor`, `ApprovedProfile`×2); `:72` — «Ещё раз»/«Начать заново» повторяют бой теми же колодами.
- `Game/MainMenu.cs:14-34` — пункты «Играть» (y 520), «Настройки» (620), «Выход» (720); `:49-61` — пункт-слово.
- `Game/DeckScreen.cs:15-25` — показывает все `data.Decks`, включая колоды Q010.
- `Game/BattleScreen.cs:53-85` — `Show(engine, art, onAgain, onMenu)`, в конце окно замены `BattleDialogs.Mulligan`; `:602`, `:617` — итог и пауза вызывают `onAgain`.
- `Game/BattleDialogs.cs:16-41` — окно замены: заголовок (y 80), подсказка (y 180, высота 50), карты с y 340; `:127-136` `Window`.
- `Game/HeroView.cs:102-132` — герой без имени: портрет по классу, здоровье, броня, сила. grep `HeroName` в `Game/` — пусто: имя героя в Unity нигде не показано.
- `Game/BattleField.cs:157-163` — `Toast`; таймера хода в Unity нет (grep `Timer` в `Game/` — пусто).
- `tools/export_unity_battle_traces.cjs:113-126` — 270 партий (`Tests/Engine/BattleTraceTests.cs:40`), колоды Q010 уже участвуют в парах, но без `heroNames` и не по условиям Q010; `BattleTraceTests.cs:110-120` — `Options` не читает `heroNames`.

## Данные

- Колоды `D_START_MILITIA`, `D_TRAINING_WARRIOR` — уже в `unity/Assets/MythicalWars/Data/card-data.json:195-196`, составы не меняются.
- Новые для Unity поля из веба (как есть): `heroName`, `questId` колод (`mw-q010-data.js:9-10`); `hour 8`, `timerMs 0`, `opponentProfile`, `heroProfiles`, `playerDeckId`, `enemyDeckId`, `enemyHeroName`, `enemyClass`, `enemyHealth 30`, `enemyArmor 0` (`mw-q010-data.js:12-21`, `mw-q010-training.js:12-18`).
- Формат `card-data.json` — версия 1; сохранений партии в Unity нет.

## Правила

Google Docs в сессии не читались; сверка — по выгрузкам ТЗ и Правил (текст в рабочей папке сессии) и замороженным снимкам `docs/integration-2026-11-19/sources/` (`quest-decks-r21.json`, `campaign-r21.json`).
- ТЗ интеграции, «Квесты и составы»: «Q010 — тренировочный бой в 08:00 без таймера… закрытыми силами… Міраслаў… Воин, 30 здоровья и 0 брони. Силы противника отключены. Использовать PROFILE-TRAINING-DEMO и привязку D_TRAINING_WARRIOR» — час, таймер, силы, здоровье и броня совпадают с вебом; `PROFILE-TRAINING-DEMO` в вебе хранится, но поведения не задаёт — документы не говорят, что профиль меняет; **молчит**.
- ТЗ, «Квестовые данные»: «Міраслаў записан в колоде и отображается в Q010» — веб показывает в HUD; Unity имени героя не показывает нигде.
- Правила 0.6, 18.2: «каждый новый Q010 — в 08:00. Фиксированный час явно показывается заранее» — веб показывает подсказкой кнопки (`index.html:451`); совпадает с запросом.
- Правила 0.6, 18.1: «Ограничение встречи имеет приоритет: Q010 использует стартовое ополчение» — совпадает (колоды фиксированы).
- Правила 0.6, 18.5 и кампания r21 (награды REW-Q010-01…03): первая победа выдаёт награду — веб не выдаёт («не выдаёт награды кампании», `mw-q010-training.js:1,19`); **расхождение** веба с Правилами, перенесённое как есть.
- Колоды r21, вкладки «Q010 Ополчение» и «Q010 Лагерь»: составы, «Свой персонаж», «30 здоровья / 0 брони», «силы отключены», «08:00» — совпадают с `mw-q010-data.js`.
- Кампания r21, строка Q010: «сценарные подсказки» относятся к Q000, у Q010 подсказок нет — совпадает с вебом.

## ADR и ловушки

- ADR 0002 — формат данных карт, выгрузка и строгий словарь: новый раздел идёт тем же путём (выгрузка, Node-тест, неизвестное поле — ошибка).
- ADR 0003 — сверка движка по записанным партиям: условия Q010 сверяются партиями.
- ADR 0004, 0005, 0006 — экран из кода в uGUI, мрачный стиль, шрифты: новый пункт меню и строка условий — существующими `Ui`-помощниками, без новых шрифтов.
- Ловушка AGENTS.md: `card-data.json` руками не править; после правки выгрузки — `node tools/export_unity_card_data.cjs`, Node-тест и EditMode.

## Заменяется

Совет `evolve brief add-q010-battle` (принят агентом в автономном режиме): опции боя собираются в Game (`GameBootstrap.cs:66-70`), Q010 добавил бы второе место сборки — сборку опций квеста поместить в движок (`BattleOptions.ForQuest`), где её проверяют EditMode-тесты и записанные партии; обычный бой остаётся как есть. Старое не удаляется.

## Бэклог

Забираю `[→ plan]`: 2 строки — «Условия боя Q010 для Unity…» (`openspec/backlog.md:21`) целиком и «бой Q010» из строки «Экран боя Unity: …» (`openspec/backlog.md:24`); остальное в строке 24 остаётся.

## Риски

| Риск | Да/нет | Почему |
|---|---|---|
| Правила боя | нет | Логика `battle-engine.js` и C#-движка не меняется; Q010 задаёт только опции старта, которые движок уже принимает (`BattleTypes.cs:57-65`) |
| Данные карт | да | Меняется выгрузка `card-data.json` (поля колод Q010, раздел условий); числа, тексты и составы — без изменений |
| Паритет порта | да | Условия старта Q010 в Unity должны дать то же состояние, что `deckgame.js:1063-1068` |
| Сохранения | нет | Сохранений партии и настроек в Unity нет; веб-хранилище не трогается |
| Презентация | нет | Очередь шагов и анимации не меняются; строка условий — в окне замены до начала партии |
| Ассеты и сцены | нет | Сцена, префабы и поля `GameBootstrap` не меняются; `card-data.json` — данные, его `.meta` сохраняется |
| Вёрстка и устройства | да | Новый пункт главного меню и строка условий в окне замены |
| Производительность | нет | Одна партия с другими опциями, нового цикла и ресурсов нет |
| Расхождение с правилами | да | Награды Q010 не выдаются (веб тоже); `PROFILE-TRAINING-DEMO` без поведения (документы молчат); имя Міраслава в Unity только в строке условий |
