# Design

## Contract

То, что ревьюер сверяет с кодом. Меняется только через повторный `/feat-brief`, затем снова `/feat-run`.

**ADR:** 0001 (сборки), 0002 (LINQ to JSON, Newtonsoft не в публичном API), 0003 (одни текущие правила, сверка трассами). Новый ADR 0007 «Сохранения Unity на диске» пишет `/feat-close` по Decisions ниже.

**Проект.** `ProjectSettings.asset`: `companyName: Mythical Wars`; `applicationIdentifier` Standalone, Android, iPhone — `com.mythicalwars.game`. Корень данных — `Application.persistentDataPath` (Windows: `%USERPROFILE%\AppData\LocalLow\Mythical Wars\Mythical Wars`). Editor в Play Mode пишет туда же.

**Файлы** (`<root>` — корень данных):
| Файл | Формат | Кто пишет |
|---|---|---|
| `<root>/settings.json` | `mythical-wars-settings` 1 | смена «Темп»/«Движение» |
| `<root>/battle.json` | `mythical-wars-unity-battle` 1 | точки сохранения боя; удаляется после итога |
| `<root>/decks/<deckId>.json` | `mythical-wars-deck` 1 | API колод (редактор — следующий change) |

```json
{"format":"mythical-wars-settings","version":1,"fast":false,"reducedMotion":true}
{"format":"mythical-wars-deck","version":1,"deckId":"user-0f3c…(32 hex)","name":"Мая дружына","classId":"Воин","counts":{"KNZ-001":2,"NEU-003":1}}
{"format":"mythical-wars-unity-battle","version":1,"questId":null,
 "decks":[{"deckId":"sample-warrior","name":"…","classId":"Воин","source":"…","heroName":null,"questId":null,"counts":{"KNZ-001":2}}, {…}],
 "state":{
  "cards":["KNZ-001","…"],
  "serial":41,"graveSerial":3,"eventSerial":120,"turn":0,"firstPlayer":1,"time":9,"timeMode":"floor","phase":"battle","winner":null,"turns":7,"randomState":2903449123,
  "players":[{
    "classId":"Воин","deckName":"…","heroName":"…","heroProfile":"approved-three-decks","health":30,"armor":0,"heroPowerUsed":false,"heroAttacked":false,
    "maxMana":3,"mana":0,"corpses":0,"fatigue":0,"lastDamageTurn":-1,"nextSpiritDiscount":0,"spiritDiscountThisTurn":0,"nextSpellDiscount":0,
    "enemySpellTax":0,"turnAttackReduction":0,"nextTurnAttackReduction":0,
    "deck":["KNZ-004"],
    "hand":[{"uid":"u5","cardId":"KNZ-001","costAdjustment":0,"burnTurnsLeft":null,"burnStartedAt":0}],
    "board":[{"uid":"u9","cardId":"…","name":"…","attack":2,"health":3,"maxHealth":3,"affinity":"","creatureType":"Чалавек","subtype":"","taunt":false,
      "charge":false,"stealth":false,"silenced":false,"reborn":false,"ready":true,"attacked":false,"infected":false,"noDeathrattle":false,"unsupported":false,
      "token":false,"summonedWithCorpses":false,"auraHealth":0,"summonedTurn":3,"healTriggeredTurn":-1,"damageTriggeredTurn":null,"heroPowerToken":null,
      "expiresEndTurn":null,"timed":[{"kind":"day","amount":1,"untilOwner":0,"remaining":1,"source":null}]}],
    "weapon":null,
    "discarded":[{"cardId":"…","reason":"overflow","source":"deck"}],
    "graveyard":[{"uid":"…","cardId":"…","name":"…","token":false,"turn":4,"hour":10,"attack":2,"health":0,"deathId":"…"}],
    "graveyardHistory":[{"eventId":"…","removed":false,"deathId":"…","cardId":"…","uid":"…","name":"…","turn":4,"hour":10,"source":"…"}],
    "corpseLedger":[{"eventId":"…","turn":4,"hour":10,"amount":1,"balance":1,"source":"…"}]}, {…}],
  "rituals":[{"cardId":"…","owner":0,"progress":1}],
  "scheduled":[{"kind":"remove-hp","cardId":"…","isRitual":false,"owner":0,"targetUid":"u12","amount":2,"remainingStarts":1}],
  "discoveryOffers":[{"key":"0:7:NEU-001","cards":["…","…","…"]}],
  "logs":["…"],
  "events":[{"id":1,"turn":0,"hour":9,"actor":null,"kind":"system","message":"…","cardId":null,"amount":null}]}}
```
- Поля и порядок — как в примере; все обязательны, неизвестное поле — ошибка. `weapon` — `null` или `{cardId,name,attack,durability,lastTriggerTurn}`. Строки значений — `string` или `null` (кроме `uid`, `cardId` руки и поля, `classId`, `key` — непустые).
- Перечисления — строками: `timeMode` `off|floor|ceil`, `phase` `mulligan|battle|ended`, `winner` `null|player|opponent|draw`, `kind` в `timed` `day|night|attack|frozen`, `scheduled.kind` `remove-hp|second-turn`, `heroPowerToken` `null|idol|undead`; `affinity`, `creatureType`, `subtype`, `classId` — исходные строки словаря `CardVocabulary` (как `BattleDescription.Source`). Таблицы соответствия — явные, не `ToString()` имён enum.
- `cards` — ключи `CardTable` в порядке вставки; каждая — из `CardData.CardsById` или токенов, иначе ошибка; любая карта в колоде, руке, на поле, в оружии, кладбище — из `cards`. `players` — ровно 2; `turn`, `firstPlayer`, `owner` — 0 или 1; `time` 0…23; рука ≤ `MaxHand`, поле ≤ `MaxBoard`; `randomState` 0…4294967295. `questId` — `null` или квест из `CardData.Quests`.
- Колода: `deckId` `^user-[0-9a-f]{32}$` и совпадает с именем файла; `name` непустая после обрезки, ≤ 60 символов; `classId` — ключ `CardVocabulary.Classes`, кроме «Нейтральная»; `counts` — непустые различные id, целые 1…30, порядок сохраняется; пустая колода допустима. Правила колоды (30 карт, копии) не проверяются.
- Версия: читается только равная текущей (`1`); иначе — ошибка, как у повреждённого файла. Старее версий нет; смена полей состояния движка → поле в формате и версия +1 в том же change.
- `.bak`/`.tmp` в `decks/` при чтении пропускаются; читаются только `*.json`.

**Запись и ошибки.**
- Запись: `<файл>.tmp` (UTF-8 без BOM, `Flush(true)`), затем `File.Replace(tmp, файл, null)` если файл есть, иначе `File.Move`. Оставшийся `.tmp` перезаписывается следующей записью и не читается.
- Нечитаемый файл (JSON, формат, версия, поля, ссылки) — `File.Move` в `<файл>.<yyyyMMdd-HHmmss UTC>.bak` (занято — `-2`, `-3`…), `SaveProblem` с `MovedTo`; вызывающий получает умолчание (`null`, пустой список). Ошибка ввода-вывода при чтении или переносе — `SaveProblem` с `MovedTo == null`, файл на месте, запись этого файла до конца сессии не делается (`Save…` возвращает `false`).
- Ошибка записи — `Save…` возвращает `false`, `.tmp` удаляется по возможности, прежний файл цел; исключения наружу не идут (кроме неверных аргументов `SaveDeck`).

**API и типы** (`MythicalWars.Engine.Saves`, без UnityEngine):
```csharp
public sealed class SaveDataException : Exception { internal SaveDataException(string message, Exception inner = null); } // "<путь поля>: <что>"
public sealed class SaveProblem { public string File { get; } public string MovedTo { get; } public string Message { get; } }
public sealed class SettingsData { public bool Fast { get; set; } public bool ReducedMotion { get; set; } }  // умолчания false
public sealed class BattleSave
{
    public BattleSave(BattleEngine engine, DeckDefinition playerDeck, DeckDefinition enemyDeck, string questId = null);
    public BattleEngine Engine { get; }
    public DeckDefinition PlayerDeck { get; }
    public DeckDefinition EnemyDeck { get; }
    public string QuestId { get; }
    public string ToJson();                                       // весь файл; одинаковое состояние → одинаковая строка
    public static BattleSave Parse(CardData data, string json);   // SaveDataException
}
public sealed class SaveStore
{
    public SaveStore(string root);
    public string Root { get; }
    public IReadOnlyList<SaveProblem> Problems { get; }            // накопленные за сессию
    public SettingsData LoadSettings();                            // нет файла или ошибка → умолчания; файл не создаётся
    public bool SaveSettings(SettingsData settings);
    public BattleSave LoadBattle(CardData data);                    // нет → null; phase "ended" → файл удалён, null
    public bool SaveBattle(BattleSave save);
    // Добавлено 2026-11-26 по замеру 4.7 (запись на главном потоке 17–62 мс в Editor):
    public void SaveBattleLater(BattleSave save);                   // состояние снимается сразу (на вызывающем потоке), текст и файл — в фоне; новая заявка заменяет ещё не начатую
    public bool FlushBattle();                                      // ждёт фоновую запись; false, если с прошлого вызова хоть одна запись не удалась
    public bool BattleWriteFailed { get; }                          // фоновая запись не удалась и об этом ещё не сообщено через FlushBattle
    public void DeleteBattle();
    public IReadOnlyList<DeckDefinition> LoadDecks();               // Source "user", порядок — DeckId ordinal
    public DeckDefinition SaveDeck(string deckId, string name, string classId, IReadOnlyList<DeckEntry> cards); // ArgumentException по правилам формата
    public bool DeleteDeck(string deckId);                          // нет файла → false
    public static string NewDeckId();                               // "user-" + Guid "N"
}
```
`MythicalWars.Engine.Battle` — `BattleEngine.Save.cs`: `internal JObject WriteState()`, `internal static BattleEngine ReadState(CardData data, JObject state)` (новый движок без `Start`: `CardTable` из `cards`, остальное из файла; `_resolutionDepth` 0, `_deaths` null, `RecordsSteps` false). `Engine/Cards/DeckDefinition.cs`: конструктор `DeckEntry(string, int)` — `public`.

**Game** (`internal`, кроме `GameBootstrap`, `BattleScreen`):
- `GameSettings.Load(SaveStore store)` — один раз в `GameBootstrap.Awake` до меню: значения и `Time.timeScale`; сеттеры `Fast`, `ReducedMotion` пишут `settings.json`; `Paused` не пишется.
- `GameBootstrap`: `SaveStore` с `Application.persistentDataPath`; бой открывается из `BattleSave` (колоды + `QuestId`): новый бой, «Ещё раз» и «Продолжить» — один путь; опции нового боя: `QuestId` → `BattleOptions.ForQuest`, иначе прежние (`Floor`, `ApprovedProfile`×2). Новый бой сохраняется сразу после `Create`.
- Точки сохранения — колбэк `onCommit` из `BattleScreen`: после действия игрока в `Act`, если оно не вернуло отказ (успех или исключение); после конца итератора хода бота. В колбэке: `Phase == Ended` → `DeleteBattle`, иначе `SaveBattle`; `false` → подсказка поля «Партию не удалось сохранить» один раз за бой.
- `BattleScreen.Show(engine, art, onAgain, onMenu, notice = null, Func<bool> onCommit = null)`: фаза `Mulligan` — окно замены как раньше; `Battle` — без окна, сразу `AfterAction` (ход бота, если ход бота). Сохранение не трогает рисование.
- `MainMenu.Show(stage, art, onContinue, onPlay, onTraining, onQuit, string notice)`: `onContinue == null` — пункты как у `add-q010-battle` (520…820); иначе «Продолжить» 520, «Играть» 620, «Тренировочный бой» 720, «Настройки» 820, «Выход» 920, порядок появления сверху вниз. «Играть»/«Тренировочный бой» при `onContinue != null` — окно подтверждения «Незаконченная партия будет брошена.» с «Начать новую» и «Отмена». `notice != null` — строка `Ui.Text` 26 пт, `Ui.Gold`, x 150, y 1000, ширина 1620: «Не удалось прочитать сохранение (<настройки|партия|колода>); файл отложен рядом с расширением .bak.»; проблемы показываются один раз.
- Q010 при продолжении: `QuestId` → в фазе замены та же строка условий, «Ещё раз» — снова Q010.

**Соответствие эталону.**
| JS-эталон | C# | Сверка |
|---|---|---|
| Состояние партии `battle-engine.js` в трассах (`tools/export_unity_battle_traces.cjs`) | `BattleSave.ToJson` → `Parse` → продолжение | `BattleSaveTests`: партия подменяется восстановленной, хэши всех следующих шагов = JS. Обычный тест — выборка (каждый шаг каждой 64-й партии, у остальных старт, каждый 100-й и последний шаг); после каждого шага всех партий — тест `[Explicit]`, гонять при правке движка или `BattleEngine.Save.cs` |
| `exportBattle`/`importBattle` (`battle-engine.js:1609-1650`) | `BattleSave` | только идеи; формат свой, совместимости нет |

**Префабы и сцены.** Нет; `Boot.unity` без изменений.

**Удаляется.** Комментарий `GameSettings.cs:5` о несохраняемых настройках; замыкания «Ещё раз» над колодами в `GameBootstrap` — заменяются одним `BattleSave`.

**Не трогать.** Логику и порядок ГСЧ движка, `battle-engine.js`, веб-хранилища, `card-data.json`, готовые колоды, `BattleDescription` и фикстуру трасс.

## Decisions

1. **Свой формат, полное состояние, явные поля.** Как `CardData` (ADR 0002): LINQ to JSON, строгие поля, перечисления по таблицам — переименование enum не ломает файлы.
2. **Сохранение в начале хода бота, а не после каждого его действия.** Итератор `BotTurn` держит фазу и счётчик вне состояния; движок детерминирован, повтор хода с начала даёт тот же итог.
3. **`.bak` вместо отказа.** Файл никогда не перезаписывается поверх нечитаемого, игра стартует с умолчаниями, игрок видит строку в меню.
4. **Одна колода — один файл.** Порча одного файла не трогает другие; удаление — удаление файла.
5. **Без метки версии данных и правил.** Состояние самодостаточно; неизвестная карта — ошибка чтения. Партия после обновления правил продолжается по новым — как обычная партия.
6. **Подтверждение нового боя** — явный отказ по Правилам 18.5; сдачи в бою нет.

- **Фоновая запись партии (2026-11-26, правка контракта оркестратором в автономном режиме по замеру 4.7).** Было: `onCommit` пишет файл синхронно. Стало: `onCommit` вызывает `SaveBattleLater` — на главном потоке только снимок состояния, преобразование в текст и атомарная запись идут в одном фоновом потоке по очереди. `LoadBattle`, `SaveBattle`, `DeleteBattle` сначала дожидаются фоновой записи; `Problems` и флаги потокобезопасны. Game вызывает `FlushBattle` при уходе в меню, «Начать заново», «Ещё раз» и при выходе из игры (`OnApplicationQuit`, `OnDestroy`), а подсказку «Партию не удалось сохранить» показывает по `BattleWriteFailed`. Формат файла и точки сохранения не меняются.

## Rejected

- **`PlayerPrefs`** — реестр Windows, без версии и `.bak`.
- **Формат веба (`mythical-wars-battle` 2)** — сырое состояние JS; совместимость не нужна.
- **Сериализация рефлексией (`JsonConvert`)** — против ADR 0002, `internal` сеттеры.
- **Журнал команд вместо состояния** — нужен запрос `Status` без изменения состояния (NEU-001), это повторы.
- **Запись целиком на главном потоке** — замер 4.7: 17–62 мс на действие; принята фоновая запись (Decisions).

## Risks

- [Снимок состояния на главном потоке после каждого действия, до ~11 мс в медиане на 119 КБ] → замер в tasks 4.7; удешевление `WriteState` — строка бэклога, если мешает.
- [Фоновая запись не успела до выхода] → `FlushBattle` при уходе в меню, повторе и выходе из игры.
- [Новое поле состояния движка без поля в файле] → `BattleSaveTests` сравнивает хэши и `ToJson` после круга; ловушка в `AGENTS.md` на закрытии.
- [Play Mode пишет в папку игрока] → проверки Play Mode помнят: удалить `battle.json` и `settings.json` после.
- [Тест 27 тыс. записей медленный] → замер; > 3 мин — круг на каждом втором шаге (отклонение).
