# Design

## Contract

То, что ревьюер сверяет с кодом. Меняется только через повторный `/feat-brief`, затем снова `/feat-run`.

**ADR:** 0001, 0002. Новое решение — ADR 0003 «Движок боя на C# и сверка с JS», пишет `/feat-close`.

**API и типы** (`MythicalWars.Engine.Battle`, `unity/Assets/MythicalWars/Engine/Battle/`). Игрок — 0, соперник — 1. Состояние снаружи только читается, меняет его движок.
```csharp
public sealed partial class BattleEngine
{
    public static BattleEngine Create(CardData data, DeckDefinition deckA, DeckDefinition deckB, BattleOptions options = null);
    public BattleState State { get; }
    public ActionResult ConfirmMulligan(IEnumerable<string> selected = null);
    public CardStatus Status(int owner, string uid);
    public ActionResult PlayCard(int owner, string uid, Target target = null,
        IReadOnlyDictionary<string, IReadOnlyList<string>> choices = null, int? position = null);
    public IReadOnlyList<Target> EligibleAttackTargets(int owner);
    public ActionResult AttackStatus(int owner, string attackerUid, Target target); // null — герой
    public ActionResult Attack(int owner, string attackerUid, Target target);
    public HeroPowerStatus HeroPower(int owner);
    public bool IsHeroPowerTarget(int owner, Target target);
    public ActionResult UseHeroPower(int owner, Target target = null);
    public ActionResult EndTurn(int owner);
    public ActionResult RunBotTurn(int owner);
    public IEnumerable<BotAction> BotTurn(int owner); // шаг за шагом, последний заканчивает ход
    public int CurrentCost(int owner, HandCard hand);
    public bool IsCardTarget(int owner, string cardId, Target target);
    public int EffectiveAttack(Minion minion);
    public int IncomingMultiplier(Minion minion);
    public bool IsLocallyBright(Minion minion);
    public Minion FindMinion(int owner, string uid);
    public static AbilitySupport Support(CardDefinition card);
    public static bool IsBright(int hour);
    public static string PhaseOfHour(int hour);
    public const string CoinId, CampaignProfile, ApprovedProfile, DemoProfile; // строки, как в JS
    public const int MaxHeroHealth, MaxBoard, MaxHand, MaxMana;
}
```
Данные состояния — `BattleState`, `PlayerState`, `Minion`, `HandCard`, `Weapon`, `TimedEffect`, `GraveEntry`, `GraveHistoryEntry`, `CorpseEntry`, `DiscardedCard`, `Ritual`, `ScheduledTask`, `BattleEvent`; ответы и параметры — `BattleOptions`, `Target`, `TargetMode`, `ActionResult`, `CardStatus`, `ChoiceSpec`/`ChoiceStep`/`ChoiceOption`, `HeroPowerStatus`, `BotAction`; перечисления `BattlePhase`, `BattleWinner`, `TimeMode`, `TimedKind`, `HeroPowerToken`, `HeroPowerId`, `AbilitySupport`, `ScheduledKind`, `TargetKind`, `BotActionKind`.

Тексты `Reason`, журнала и выбора — те же строки, что в JS.

**Соответствие эталону.**

| JS-эталон | C# | Сверка |
|-----------|----|--------|
| `makeGame`, `confirmMulligan`, `startTurn`, `endTurn`, ГСЧ, журнал | `BattleEngine.cs` | трассы |
| ауры, урон, смерти, кладбище, атаки, силы героев | `BattleEngine.Combat.cs` | трассы |
| эффекты карт | `BattleEngine.Effects.cs` | трассы: сыграны все 162 карты колод, 5 ZAV и TKN-007 |
| цели, выборы, розыгрыш | `BattleEngine.Cards.cs` | трассы, включая 36 видов отказов с текстом; не попали в запись и сверены при ревью вручную — лимит трёх ритуалов, «Нет места для оживления», «разные карты, а не копии», лишняя цель огня |
| `runBotTurn`, `botTurnFrames` | `BattleEngine.Bot.cs` | трассы: тысячи ходов бота |

**Трассы.** `tools/export_unity_battle_traces.cjs` пишет `tests/fixtures/unity_battle_traces.json`: массив партий `{decks, options, start, steps}`; шаг — `[тип, игрок, аргументы, ok, причина, хэш]`; хэш — FNV-1a (UTF-16) от `describe(state)`: поля состояния, эффективная атака, журнал, последние 10 событий. Неизвестное поле JS — ошибка записи. Намеренно не сравниваются: `cards`, `necroTokens` (данные, сверены в port-card-data), `graveId` (равен `cardId`), `deathTriggerTurn`, `effectDepth`, `rng`, `debugged`, `debugMode`, `contentVersion` (в порте не используются). То же описание в C# — `Tests/Engine/BattleDescription.cs`. `--state <партия> <шаг>` печатает состояние эталона для поиска расхождения.

**Данные и сохранения.** Нет.

**Префабы и сцены.** Нет.

**Удаляется.** Нет.

**Не трогать.** Файлы веб-версии, `card-data.json`, `Engine/Cards/`.

## Decisions

1. **Только действующие правила.** Старых партий в Unity нет, ветки `legacyRules` не переносятся.
2. **Типизированное состояние, сравнение по описанию.** `JSON.stringify` зависит от порядка появления полей; описание сравнивает значения и ловит новые поля JS.
3. **`Status` меняет состояние только так же, как `actionStatus`** (предложение NEU-001): порядок случайных чисел — часть правил.
4. **Бот — перечислитель действий.** Экран показывает ход по шагам, порядок тот же.
5. **События для анимаций — позже.** Экрану хватает состояния и журнала; `combatEvent` переносится с анимациями.

## Rejected

- **JS внутри Unity (Jint)** — правила остались бы вне `MythicalWars.Engine`, против ADR 0001.
- **Повтор `JSON.stringify` один в один** — динамическая модель объектов вместо типов ради контрольной суммы.
- **Сверка с `selfplay_24_matches_v2.1A.csv`** — записан старой версией, текущий JS его не повторяет.

## Risks

- [Эталон меняется, трассы устаревают] → `tests/unity_battle_traces.test.cjs` красный, пока запись не обновлена
- [Редкая ветка не попала в трассы] → случайные колоды из всех карт; новая находка — новая партия в записи
