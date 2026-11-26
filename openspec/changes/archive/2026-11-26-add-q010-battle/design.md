# Design

## Contract

То, что ревьюер сверяет с кодом. Меняется только через повторный `/feat-brief`, затем снова `/feat-run`.

**ADR:** 0002 (формат и выгрузка данных), 0003 (сверка движка партиями), 0004, 0005, 0006 (экран из кода, мрачный стиль, шрифты). Нового ADR не нужно: раздел данных расширяет решение 0002.

**Данные: `unity/Assets/MythicalWars/Data/card-data.json`, версия 2.** Корневые поля: `format, version, cards, tokens, heroes, decks, quests` — по порядку, все обязательны. Пишет только `tools/export_unity_card_data.cjs`.
- `decks[]`: `deckId, name, classId, [heroName], [questId], source, counts` — `heroName` и `questId` необязательны и есть, только если они есть у колоды в вебе (сейчас — две колоды Q010); строки как есть.
- `quests[]` — одна запись на квест, сейчас одна:
```json
{"questId":"Q010","hour":8,"timerMs":0,"opponentProfile":"PROFILE-TRAINING-DEMO","heroProfiles":["campaign","campaign"],
 "playerDeckId":"D_START_MILITIA","enemyDeckId":"D_TRAINING_WARRIOR","enemyHeroName":"Міраслаў, настаўнік дружыны",
 "enemyClass":"Воин","enemyHealth":30,"enemyArmor":0}
```
Источник: `questId, hour, playerDeckId, enemyDeckId, enemyHeroName, enemyClass, enemyHealth, enemyArmor` — `mw-q010-data.js:13-20`; `timerMs, opponentProfile, heroProfiles` — `mw-q010-training.js:14-18`. `rewardSource` и `decks` (дубль) не выгружаются. Значения не вычисляются и не правятся.
- Чтение: все поля `quests[]` обязательны, неизвестное поле — ошибка; `hour` — целое 0…23; `heroProfiles` — ровно две непустые строки; `playerDeckId`, `enemyDeckId` — существующие `deckId`; `enemyClass` — по словарю `CardVocabulary.Classes`; `questId` уникален и не пуст; числа — как у остальных разделов (`Number`). Ошибка указывает `quests[<questId>]` и поле. Файл версии 1 не читается («unsupported value») — файл и код меняются вместе.

**API и типы** (`MythicalWars.Engine.Cards`):
```csharp
public sealed class DeckDefinition
{
    // прежние свойства без изменений
    public string HeroName { get; }   // null, если в данных нет
    public string QuestId { get; }    // null, если в данных нет
}
public sealed class QuestDefinition
{
    public string QuestId { get; }
    public int Hour { get; }
    public int TimerMs { get; }
    public string OpponentProfile { get; }
    public IReadOnlyList<string> HeroProfiles { get; }   // [игрок, соперник]
    public DeckDefinition PlayerDeck { get; }
    public DeckDefinition EnemyDeck { get; }
    public string EnemyHeroName { get; }
    public string EnemyClassId { get; }
    public CardClass EnemyClass { get; }
    public int EnemyHealth { get; }
    public int EnemyArmor { get; }
}
public sealed class CardData
{
    public IReadOnlyList<QuestDefinition> Quests { get; }   // новое
}
```
Конструкторы `internal`. `MythicalWars.Engine.Battle`:
```csharp
public sealed class BattleOptions
{
    // Опции как у deckgame.js:1063-1068: Hour, TimeMode.Floor, HeroProfiles, HeroNames = { null, EnemyDeck.HeroName }.
    // Seed и FirstPlayer — null (случайные). Каждый вызов — новый объект и новые массивы.
    public static BattleOptions ForQuest(QuestDefinition quest);
}
```
`EnemyHeroName, EnemyClass, EnemyHealth, EnemyArmor, TimerMs, OpponentProfile` в опции не идут — как в вебе; первые четыре — ожидаемое состояние, их сверяют тесты.

**Game** (`internal`, кроме `GameBootstrap`, `BattleScreen`):
- `MainMenu.Show(stage, art, onPlay, onTraining, onQuit)`: «Играть» y 520, «Тренировочный бой» 620, «Настройки» 720, «Выход» 820; индексы появления 0…3.
- `GameBootstrap`: квест — `_data.Quests`, запись с `QuestId == "Q010"`; общий `OpenBattle(deck, enemyDeck, options, notice, again)`; обычный бой — опции прежние (`TimeMode.Floor`, `ApprovedProfile`×2), `notice == null`; Q010 — `BattleOptions.ForQuest(quest)`, `again` снова открывает Q010.
- `BattleScreen.Show(engine, art, onAgain, onMenu, string notice = null)` → `BattleDialogs.Mulligan(stage, art, hand, onConfirm, notice)`: при `notice != null` — `Ui.Text("Notice", …, 26, 160, 232, 1600, 96, Ui.Gold, Center)` между подсказкой и картами; при `null` окно как раньше.
- Текст для Q010 — две строки: `$"Тестовый сценарий {QuestId}: {Hour:00}:00, без таймера и сил героя; не выдаёт награды кампании"` (для Q010 совпадает с `index.html:451`) и `"Соперник: " + EnemyHeroName`.

**Соответствие эталону.**
| JS-эталон | C# | Сверка |
|-----------|----|--------|
| `mw-q010-data.js:9-20`, `mw-q010-training.js:12-18` | `card-data.json` `quests[]`, `decks[].heroName/questId` | `tests/unity_card_data.test.cjs`: раздел равен источнику поле в поле |
| `deckgame.js:1063-1068` (опции Q010), `index.html:404` (`floor`) | `BattleOptions.ForQuest` | партии Q010 в `tests/fixtures/unity_battle_traces.json` → `BattleTraceTests` |
| `battle-engine.js:326-328` (имя, здоровье, броня соперника) | `BattleEngine.Create` (без изменений) | Node и EditMode: состояние после старта Q010 = `enemyHeroName/enemyClass/enemyHealth/enemyArmor` |

**Записанные партии.** `tools/export_unity_battle_traces.cjs` после существующих 270 добавляет 4 партии Q010 (первый игрок 0 и 1, `botOnly` true и false; seed из того же генератора) с опциями, собранными как `deckgame.js:1063-1068` из `mw-q010-training.js`; у партии поле `"quest":"Q010"`. Первые 270 партий не меняются. `BattleTraceTests`: при `quest` опции — `BattleOptions.ForQuest(_data.Quests[...])` с `Seed` и `FirstPlayer` партии; число партий — 274.

**Префабы и сцены.** Нет. Поля `GameBootstrap` в `Boot.unity` прежние.

**Удаляется.** Нет: обычный бой и выбор колод остаются; колоды Q010 по-прежнему видны в выборе колод, как в вебе.

**Не трогать.** Логику и порядок ГСЧ движка, `battle-engine.js`, данные веба (`mw-q010-*.js`, `card-catalog.js`), составы колод, тексты карт, шрифты.

## Decisions

1. **Условия — отдельным разделом `quests`, колоды — с полями как в вебе.** Данные переносятся как есть (ADR 0002), а связь «квест → колоды» проверяется при чтении, а не строками в коде Game.
2. **Опции квеста собирает движок (`BattleOptions.ForQuest`).** Правило «имя соперника из колоды, своё — по профилю» повторяет `deckgame.js:1066` в одном месте; его проверяют EditMode-тесты и записанные партии без запуска Game.
3. **Сверка партиями, а не только начальным состоянием.** 4 партии Q010 в конце списка не меняют 270 прежних и ловят любую разницу опций по контрольной сумме каждого шага.
4. **Условие показано в окне замены.** Подсказок у кнопок в Unity нет; окно замены — первое, что игрок видит в бою, до первого хода (Правила 18.2). Текст — из веба, имя соперника — из данных.
5. **Версия формата 2.** Раздел обязателен, старый файл с новым кодом — понятная ошибка версии.

## Rejected

- **Вычислять условия в выгрузке (например, `heroNames`)** — переносить логику `deckgame.js` в выгрузчик; данные должны остаться как в источнике.
- **Опции Q010 прямо в `GameBootstrap`** — второе место сборки опций, без проверки EditMode.
- **Отдельный экран брифинга перед боем** — новый экран сверх веба; хватает строки в окне замены.
- **Имя героя в HUD для всех боёв** — новая вёрстка обычного боя; отложено в бэклог.
- **`enemyHealth`/`enemyArmor` задавать движку** — в вебе они не применяются, движок даёт те же значения по правилам; при расхождении падает тест, а не меняется бой.

## Risks

- [Новый раздел ломает разбор у тестов ошибок с жёсткой строкой JSON] → `CardDataErrorTests.Json()` получает `"quests":[]`, проверки версии сдвигаются на 2/3.
- [Строка условий налезает на карты окна замены] → кадр окна замены Q010 1920×1080 и узкий размер.
- [Колоды Q010 без `heroName` в будущем вебе] → `ForQuest` передаёт `null`, движок берёт `classId`, как веб с `undefined`.
