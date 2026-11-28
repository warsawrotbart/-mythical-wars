# Recon

## Код

**Идентификатор проекта.**
- `unity/ProjectSettings/ProjectSettings.asset:15-16` — `companyName: DefaultCompany`, `productName: Mythical Wars`; `:171-174` — `applicationIdentifier` из шаблона URP (`Standalone: com.Unity-Technologies.com.unity.template.urp-blank`, Android, iPhone); `:150` `bundleVersion: 0.1.0`. На Windows `Application.persistentDataPath` = `%USERPROFILE%\AppData\LocalLow\<companyName>\<productName>`: сейчас `…\DefaultCompany\Mythical Wars`. Editor в Play Mode пишет в ту же папку, что и сборка.
- `PlayerPrefs`, `persistentDataPath`, `System.IO` в `unity/Assets/MythicalWars` не используются (grep) — на диск игра сейчас ничего не пишет.

**Настройки.**
- `Game/GameSettings.cs:5-41` — `internal static`: `ReducedMotion` (авто-свойство), `Fast` (сеттер → `Apply`, `Time.timeScale` 1 или 1.8), `Paused` (не настройка, пауза боя). Комментарий `:5` «where settings are saved is not decided yet».
- Писатели: `Game/SettingsPanel.cs:12-14` (переключатели «Темп», «Движение»; панель в главном меню `Game/MainMenu.cs:20` и в паузе `Game/PauseMenu.cs:22`). Читатели `ReducedMotion` — `MainMenu.cs:47`, виды и показ боя (`Motion.cs`, `BattlePlayback.cs`, grep).
- Живая спека `openspec/specs/unity-battle/spec.md`, «Настройки показа»: «выбор действует до выхода из игры».

**Запуск, меню, бой.**
- `Game/GameBootstrap.cs:30-41` `Awake`: `CardData.Parse(_cardData.text)` (`TextAsset`), сцена, `OpenMenu`. `:59-62` `OpenMenu` → `MainMenu.Show(stage, art, ShowDecks, Quit)`. `:64-73` `OpenBattle(deck, enemyDeck)`: опции `TimeMode.Floor`, `ApprovedProfile`×2, `BattleScreen.Show(engine, art, again, ShowMenu)`; «Ещё раз» — `StartBattle(deck, enemyDeck)` (`:54-57`).
- `Game/MainMenu.cs:14-33` — пункты «Играть» y 520, «Настройки» 620, «Выход» 720 (в HEAD); change `add-q010-battle` (design, «Game») сдвигает их: «Играть» 520, «Тренировочный бой» 620, «Настройки» 720, «Выход» 820, и вводит `OpenBattle(deck, enemyDeck, options, notice, again)`, `BattleScreen.Show(…, string notice = null)`. В рабочей копии код Game этого change ещё не написан (`MainMenu.cs` без пункта Q010).
- `Game/BattleScreen.cs:53-85` `Show`: строит экран, `engine.RecordsSteps = true`, `Refresh()`, всегда открывает окно замены `BattleDialogs.Mulligan` (`:84`) — показ партии не с начала не предусмотрен.
- `BattleScreen.cs:477-492` `Act`: действие движка, отказ — подсказка, исключение — `Debug.LogException`; затем `ShowAction` → `AfterAction` (`:501-509`): `Refresh`, итог (`ShowResult`, `:589-603`) или ход бота.
- `BattleScreen.cs:511-528` `BotTurn`: итератор `engine.BotTurn(Bot)` по одному действию с показом; ошибка эффекта — `EndTurn(Bot)` (`:575-587`).
- `BattleScreen.cs:611-618` пауза: `PauseMenu.Open(stage, art, _onAgain, _onMenu)` — «Начать заново» = «Ещё раз», «Выйти в меню» — без сдачи и без следа.
- `BattleScreen.cs:629-638` `Highlights`: на ходу игрока (не `_busy`) `Status(Me, uid)` для каждой карты руки; `:244` — `Status` при выборе карты.

**Движок C#.**
- `Engine/Battle/BattleState.cs:266-299` `BattleState`: счётчики `Serial, GraveSerial, EventSerial, Turn, FirstPlayer, Time, TimeMode, Phase, Winner, Turns, RandomState`; `CardTable` (`:268`, заполняется только в `Start`), `PlayerList[2]`, `LogList` (≤125, `BattleEngine.cs:21`), `EventList` (≤1500, `:22`), `RitualList`, `ScheduledList`, `DiscoveryOffers` (`:274`, ключ `owner:turns:cardId`). Сеттеры `internal`.
- `BattleState.cs:43-264` — `TimedEffect`, `Minion` (28 полей и `TimedList`), `HandCard`, `Weapon`, `GraveEntry`, `GraveHistoryEntry`, `CorpseEntry`, `DiscardedCard`, `Ritual` (`Done` internal), `ScheduledTask` (`Done` internal), `BattleEvent`, `PlayerState` (19 скаляров и 7 списков). `Done` ставится и снимается фильтром в том же вызове (`BattleEngine.Effects.cs:85-88`, `:679-681`) — между действиями всегда `false`.
- `Engine/Battle/BattleEngine.cs:29-33` — прочее состояние объекта: `_data`, `_tokens`, `_resolutionDepth` (0 вне `Resolve`, `:487-499`), `_deaths` (null вне волны смертей); `BattleEngine.Steps.cs:13-17` — `_steps`, `_together`, `_batchStarted`, `RecordsSteps` (показ, не правила).
- `BattleEngine.cs:44-82` `Create`/`Start`: seed → `RandomState`, первый игрок, `CardTable` (карты колод, `ZavIds`, токены `:56-65`), игроки (`CreatePlayer` `:84-103`, тасовка), час, муллиган. Восстановления из состояния нет. `:111-119` — xorshift32 по `_s.RandomState`.
- `BattleEngine.Cards.cs:147-150, 187-198` — `Choice` для NEU-001 → `ExcavationChoice`: если предложения по ключу нет — `Shuffle` (тратит ГСЧ) и запись в `DiscoveryOffers`. Вызывается из `Status` (`:379`, `:426`), `CheckChoices` (`:262`), `ResolveChoices` (`:300`).
- `BattleEngine.Bot.cs:27-64` — `RunBotTurn` и итератор `BotTurn`: смертельная атака, до 25 розыгрышей, сила героя, атаки, `EndTurn`; позиция итератора (фаза, счётчик) — не в состоянии.
- `Engine/MythicalWars.Engine.asmdef` — `noEngineReferences: true`, `precompiledReferences: Newtonsoft.Json.dll`; `Engine/AssemblyInfo.cs` — `InternalsVisibleTo("MythicalWars.Engine.Tests")`. JSON — LINQ to JSON (`Engine/Cards/CardData.cs:6-7`).
- `Engine/Cards/DeckDefinition.cs` (рабочая копия, `add-q010-battle`): конструктор `internal (deckId, name, classId, class, source, cards, heroName, questId)`; `DeckEntry(cardId, count)` — конструктор `internal`.

**Тесты.**
- `Tests/Engine/BattleTraceTests.cs` — 270 партий `tests/fixtures/unity_battle_traces.json` (после `add-q010-battle` — 274): `Create` с seed, затем шаги `mulligan/bot/status/play/attack/power/end` (`Run`), хэш после каждого шага = `step[5]`. Фикстура: 270 партий, 26 667 шагов, до 141 шага в партии (node, 2026-11-26).
- `Tests/Engine/BattleDescription.cs` — текст состояния для хэша (как `describe()` в `tools/export_unity_battle_traces.cjs`): все поля игроков, существ, предложений, ритуалов, задач, журнал, последние 10 событий; FNV-1a.

**Веб (источник идей, совместимость не нужна).**
- `battle-storage.js:7` — слоты `mw-active-battle-v2.0`, `mw-previous-battle-v2.0`; запись через очередь, старое не удаляется до подтверждённой записи (`:33-41`).
- `battle-engine.js:1609-1650` — `exportBattle`/`importBattle`: `format: "mythical-wars-battle"`, `version: 2`, `savedAt`, `game` — сырое состояние; отказ при чужой версии или `contentVersion`, проверка структуры и пределов.
- `deckgame.js:703-708` `persistBattleSession` — после действий (`:1008`, `:1090`, `:1136`), при скрытии вкладки (`:1429`); `:720-721` — ошибка чтения — сообщение, партия не трогается.

## Данные

- Карты, колоды, токены, герои — не меняются. `card-data.json` только читается.
- Хранилищ и форматов сохранений Unity нет. Ключи веба (`mw-active-battle-v2.0` и др.) не трогаются.
- Готовые колоды — `card-data.json` `decks[]` (`deckId, name, classId, [heroName], [questId], source, counts`).

## Правила

Правила (Google Doc) прочитаны в сессии 2026-11-26 агентом-помощником; ТЗ открыть не удалось («Permission denied» у коннектора) — **не сверено: нет доступа**.
- Правила 18.5: «Выход из игры приостанавливает бой и не считается сдачей»; при возвращении игрок продолжает ту же партию, отказаться — только явной сдачей; «Обычная PvE-партия сохраняется после завершённого действия»; продолжение — с теми же правилами, картами, состоянием случайности и очередью; одновременно — одна партия кампании. Совпадает с запросом (сохранение после действия, «Продолжить», ГСЧ в состоянии, один слот). «Явная сдача»: в Unity сдачи нет, а новый бой из меню заменил бы незаконченный молча — запрос об этом молчит; решение — подтверждение отказа (proposal, «Вопросы»).
- Что делать с сохранением после итога — Правила молчат; повтор боя «создаёт новую партию» — совпадает с удалением сохранения после итога.
- Настройки игрока — Правила молчат (зона не правил боя).
- Пользовательские колоды: раздел 5 (30 карт, до двух копий, легендарная одна) — проверка колоды, не хранение; хранилище в этом change составы не проверяет (это редактор колод). Сколько колод хранить — молчит.
- Платформа, компания, идентификатор, путь сохранений — молчат; решение человека 2026-11-26 (задание).

## ADR и ловушки

- ADR 0001 — Windows, сборки `MythicalWars.Engine` (без UnityEngine) и `MythicalWars.Game`.
- ADR 0002 — Newtonsoft через LINQ to JSON, типы Newtonsoft не в публичном API.
- ADR 0003 — «старых партий в Unity нет» (отвергнуты `legacyRules`): с сохранениями партия переживает обновление игры — нужен ответ, что с ней при смене формата.
- Ловушка AGENTS.md: `capture_game_view` с `save_path` пишет в `Assets/` — кадры `screenshot` в `.design-cache/`.
- Ловушка AGENTS.md: движок детерминирован, порядок ГСЧ — правило; восстановление не должно его менять.

## Заменяется

Советы `evolve brief add-unity-saves` (автономный режим, приняты агентом):
- `Game/GameSettings.cs:5` — временное хранение «до выхода из игры» заменяется записью на диск; комментарий снять, `GameSettings` остаётся единственным владельцем значений, загрузка — один раз при запуске.
- `Game/GameBootstrap.cs:54-73` — «Ещё раз» сейчас замыкание над колодами; продолженная партия должна знать то же самое. Один набор «колоды + квест» служит новому бою, повтору и продолжению, а не три пути сборки опций.

## Бэклог

Забираю 3 строки:
- `[→ триггер: решение человека] Название компании и идентификатор приложения…` — решено человеком 2026-11-26, строка удаляется, триггер в `plan.md` снимается.
- `[→ триггер: повторы или сохранение партии в Unity] BattleScreen.Highlights … NEU-001 тратит ГСЧ` — разобрано в proposal («Вопросы»): сохранению не мешает; строка остаётся с триггером «повторы в Unity».
- `[→ plan] Экран боя Unity: звук, настройки (… запись на диск), сохранение партии, коллекция и редактор колод` — забираю «запись на диск» и «сохранение партии»; остаток строки остаётся.

## Риски

| Риск | Да/нет | Почему |
|---|---|---|
| Правила боя | да | В C#-движок добавляется восстановление из состояния: ГСЧ (`RandomState`), предложения NEU-001, ритуалы, отложенные задачи должны продолжиться без смены порядка; логика правил не меняется, `battle-engine.js` не трогается |
| Данные карт | нет | `card-data.json`, каталог и колоды только читаются; готовые колоды не копируются |
| Паритет порта | да | Продолжение восстановленной партии обязано совпасть с JS-трассой шаг в шаг (`BattleTraceTests`) |
| Сохранения | да | Первые файлы Unity на диске: настройки, партия, колоды; формат, версии, повреждённые файлы |
| Презентация | да | Продолжение партии не с начала: экран без окна замены (кроме фазы замены), ход бота продолжается с блокировкой ввода |
| Ассеты и сцены | нет | Сцена `Boot.unity` и префабы не меняются; `ProjectSettings.asset` — две строки идентификатора; новые `.cs` получают `.meta` от Unity |
| Вёрстка и устройства | да | Главное меню: пункт «Продолжить», окно подтверждения, строка о неудачном чтении |
| Производительность | да | Запись файла партии (до 1500 событий) на главном потоке после каждого действия |
| Расхождение с правилами | нет | Правила 18.5 совпадают с запросом при подтверждении отказа от партии; ТЗ не сверено (нет доступа) — строкой в «Вопросах» proposal |
