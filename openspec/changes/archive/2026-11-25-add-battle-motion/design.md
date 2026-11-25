# Design

## Contract

То, что ревьюер сверяет с кодом. Меняется только через повторный `/feat-brief`, затем снова `/feat-run`.

**ADR:** 0001, 0003, 0004. Новое решение — ADR 0005 «Показ боя шагами движка», пишет `/feat-close`.

**API и типы** (`MythicalWars.Engine.Battle`):
```csharp
public enum BattleStepKind { CardPlayed, HeroPower, Attack, Damage, Heal, Buff, Summon, Death, Rebirth, Draw, Discard, Fatigue, Turn, Clock }
public sealed class BattleStep
{
    public BattleStepKind Kind { get; }
    public int Owner { get; }                        // чья карта, сила, атака, ход; у Damage, Heal, Buff — сторона цели
    public string Uid { get; }                       // карта или существо; у карт бота в Draw и Discard — null
    public string CardId { get; }                    // то же правило
    public Target Target { get; }                    // цель карты, силы, атаки; получатель Damage, Heal, Buff
    public int Amount { get; }
    public string Source { get; }                    // Draw и Discard: "deck", "hand", причина создания; HeroPower: название силы
    public bool Together { get; }                    // показывать вместе с предыдущим шагом
    public IReadOnlyList<Target> Dead { get; }       // волна смертей
    public BattleSnapshot After { get; }
}
public sealed class BattleSnapshot { /* Time, Turn, Phase, Sides[2], Journal — последние строки журнала */ }
public sealed class SideSnapshot   { /* Class, Health, Armor, Mana, MaxMana, Deck, HandCount, Hand (только игрок 0), Graveyard, Corpses, Weapon…, Power…, Board */ }
public sealed class CardSnapshot   { /* Uid, CardId, Cost, BaseCost, Burns */ }
public sealed class MinionSnapshot { /* Uid, CardId, Attack (с аурами), BaseAttack, Health, MaxHealth, BaseHealth, признаки */ }
public sealed partial class BattleEngine
{
    public bool RecordsSteps { get; set; }           // по умолчанию false
    public IReadOnlyList<BattleStep> TakeSteps();    // отдаёт и очищает
    public BattleSnapshot Snapshot();                // как видит игрок 0
}
```
Запись шагов не читает и не меняет ГСЧ и состояние. `MythicalWars.Game`: публичны по-прежнему `GameBootstrap`, `BattleArt`, `BattleScreen`; поля сцены — `_titleFont`, `_textFont`, `_fallbackFont` вместо `_font`. `internal`: `GameSettings`, `Motion`, `BattleTable` (виды по снимку), `BattlePlayback` (шаги), `BattleEffects`, `SparkLayer`, `MainMenu`, `DeckScreen` (бывший `MenuScreen`), `PauseMenu`, `Glow`, `ButtonMotion`, `Backdrop`, `BattleHighlights`, `EffectSprites`, `SettingsPanel`.

**Префабы и сцены.** `Boot.unity`: у `GameBootstrap` три шрифта. Новых объектов нет. Арты: `Art/Menu/*.jpg` 1080×1080, `Board/frame.png`; поле, часы, рамки и кнопка хода — приглушённые копии веб-артов (`tools/export_unity_battle_art.py --board`). Шрифты — с прямыми цифрами по умолчанию (`tools/export_unity_fonts.py`), лицензии OFL рядом.

**Данные и сохранения.** Нет. `GameSettings` — статические поля.

**Удаляется.** `MenuScreen`, `BattleScreen.Refresh*`, `Lunge`, `ShowPlayed`, `Popup`, `Remove`, `Ui.UseFont(Font)`.

**Не трогать.** Порядок случайных чисел и срабатываний движка, `card-data.json`, трассы, веб-версия.

## Decisions

1. **Шаг со снимком, как `combatEvent`.** Экран рисует снимок, а не разницу живых состояний: порядок событий виден, ошибка показа лечится показом последнего снимка.
2. **Снимок для игрока 0 не содержит чужих карт** — раскрыть их показом нельзя.
3. **Запись выключена по умолчанию** — бот, трассы и тесты не платят за снимки.
4. **Темп и пауза — `Time.timeScale`**, кнопки — по реальному времени: одно место вместо множителя в каждом твине.
5. **Частицы — один `MaskableGraphic`**, а не `ParticleSystem`: холст Overlay его не показывает.
6. **Проигрыватель под защитой**: исключение показа пишется в консоль, экран показывает `Snapshot()` и отпускает ввод.

7. **Стиль — обработкой копий и кодом интерфейса**, а не новыми артами: веб и утверждённый шаблон карты не меняются, выгрузка повторяема.

8. **Отличия шагов от `combatEvent`** (показ, не правила): смерти волны идут до перерождений; `HeroPower` записан после оплаты, но до эффекта; броня силы — `Buff` героя; здоровье от аур и поломка оружия — без своего шага, их показывает снимок; `turnStage` сведён к `Turn` в начале хода.

## Rejected

- **Сравнивать состояния до и после** — порядок событий и погибшие в цепочке теряются.
- **Исполнять движок по частям ради показа** — показ не должен влиять на правила.
- **Ruslan Display и Russo One, зелёные кнопки, звёзды урона, отскоки** — «не серьёзно» (человек, первая версия).
- **Копия интерфейса чужой игры** — только настроение.
- **PlayerPrefs для настроек** — путь зависит от названия компании, решения нет.

## Risks

- [Снимок на каждый шаг — мусор] → шагов в действии десятки, замер кадра в проверке
- [Длинный ход бота] → темп «быстрый»
