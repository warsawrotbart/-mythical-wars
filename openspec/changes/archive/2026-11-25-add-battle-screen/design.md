# Design

## Contract

То, что ревьюер сверяет с кодом. Меняется только через повторный `/feat-brief`, затем снова `/feat-run`.

**ADR:** 0001, 0002. Новое решение — ADR 0004 «Экран боя: uGUI из кода, лица карт из веба», пишет `/feat-close`.

**API и типы** (`MythicalWars.Game`). Публичны только типы, нужные сцене и редактору:
```csharp
public sealed class GameBootstrap : MonoBehaviour { } // TextAsset _cardData, BattleArt _art, Font _font
public sealed class BattleArt : ScriptableObject      // "Папка/Имя" → Sprite
{
    public Sprite this[string name] { get; }          // нет — KeyNotFoundException
    public Sprite Find(string name);
    public Sprite Face(string cardId);
    public Sprite Portrait(string cardId);
    public void SetEntries(IEnumerable<KeyValuePair<string, Sprite>> sprites);
}
public sealed class BattleScreen : MonoBehaviour
{
    public void Show(BattleEngine engine, BattleArt art, Action onAgain, Action onMenu);
}
```
Остальное — `internal`: `Ui`, `MenuScreen`, `BattleField`, `HeroView`, `MinionView`, `CardView`, `BattleDialogs`, `PointerRelay`, `HeroArt`. Экран не считает правила: состояние и ответы — только от `BattleEngine`.

**Префабы и сцены.** `Boot.unity`: камера и объект `Game` с `GameBootstrap` (данные, каталог артов, шрифт LiberationSans). Экраны строятся кодом на холсте 1920×1080, `CanvasScaler` Expand, вне холста — чёрные поля.

**Арты.** `Assets/MythicalWars/Art/`: `Cards/<ID>.png` 400×600 (карты, токены, SYS-001), `Portraits/<ID>.png`, `Board/`, `Heroes/`, каталог `BattleArt.asset` (меню «Mythical Wars/Rebuild art»). Импорт — `Game/Editor/BattleArtImport.cs`: спрайты без mip-уровней, BC7, стороны кратны 4. Источник — `tools/export_unity_battle_art.py` и `tools/export_unity_card_faces.js`.

**Данные и сохранения.** Нет.

**Удаляется.** Нет.

**Не трогать.** `Engine/`, `card-data.json`, файлы веб-версии.

## Decisions

1. **Лица карт — картинки из веба.** Готовый утверждённый вид сразу; цена и показатели поверх рисуются, когда отличаются. Префаб карты — отдельный change.
2. **Интерфейс кодом, а не префабами.** Раскладка — числа из `battlefield_layout_v02.json`, кроме шага ряда, ряда игрока и разделителя (значки соседей перекрывались); правка и ревью текстом.
3. **Шрифт — динамический TMP из LiberationSans, созданный при старте.** Кириллица и белорусские буквы есть, атлас не меняет файлы проекта.
4. **Input System** — пакет уже стоит, старый Input Manager выключен.
5. **Часы `floor` и профиль `approved-three-decks` обоим** — как в тестовом бою веба с открытыми силами героев.

## Rejected

- **Текстуры с mip-уровнями** — Unity не сжимает такие размеры: сборка 546 МБ вместо 160.
- **Resources, Addressables** — первое тянет всё в сборку по имени, второе лишнее для одного экрана.
- **События `combatEvent` для анимаций** — отдельный change; сейчас всплывающие числа и выпады по разнице состояний.

## Risks

- [Картинки карт устаревают при правке каталога] → `AGENTS.md`: после правки карт перевыгрузить лица
- [Мелкий текст карт на 1080p] → крупная карта при наведении
