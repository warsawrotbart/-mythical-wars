# Design

## Contract

То, что ревьюер сверяет с кодом. Меняется только через повторный `/feat-brief`, затем снова `/feat-run`.

**ADR:** 0001. Новое решение — ADR 0002 «Данные карт в Unity», пишет `/feat-close`.

**Экспорт.** `tools/export_unity_card_data.cjs` (CommonJS): `buildCardData()` возвращает текст файла, `OUTPUT` — путь; запись — только при прямом запуске `node tools/export_unity_card_data.cjs`. Файлы JS только читает. Значение поля карты — строка, `null` или целое ≥ 0, иначе отказ до записи.

**Данные.** `unity/Assets/MythicalWars/Data/card-data.json` — UTF-8 без BOM, LF, перевод строки в конце; формат `mythical-wars-card-data`, версия 1:
- корень, по порядку: `format`, `version`, `cards`, `tokens`, `heroes`, `decks`; без даты и коммита — вывод зависит только от данных;
- каждый элемент массива — отдельная строка, `cards` и `tokens` — дословно `JSON.stringify` исходного объекта: поля, их порядок и наличие не меняются;
- `tokens` — `Object.values(MW_GAME_ENGINE.TOKEN_DATA)`, порядок движка: TKN-006 раньше TKN-005;
- `heroes` — `classId`, `id`, `name`, `health`, `armor`;
- `decks` — `deckId`, `name`, `classId`, `source`, `counts` (порядок ключей исходный): три из `MW_APPROVED_EXAMPLE_DECKS`, затем `MW_Q010_TRAINING.player` и `.opponent`.

Другой `format` или `version` — ошибка чтения. Старых файлов нет; при смене формата файл выгружается заново, миграций нет.

**API и типы** (`MythicalWars.Engine.Cards`, `unity/Assets/MythicalWars/Engine/Cards/`). Типы Newtonsoft в публичный API не входят; после чтения данные неизменяемы.
```csharp
public sealed class CardData
{
    public IReadOnlyList<CardDefinition> Cards { get; }
    public IReadOnlyList<CardDefinition> Tokens { get; }
    public IReadOnlyList<HeroDefinition> Heroes { get; }
    public IReadOnlyList<DeckDefinition> Decks { get; }
    public IReadOnlyDictionary<string, CardDefinition> CardsById { get; } // без токенов
    public static CardData Parse(string json);
    public static CardData Read(TextReader reader); // не закрывает reader
}

public readonly struct CardField // Text и Number оба null — JSON null
{
    public string Name { get; }
    public string Text { get; }
    public int? Number { get; }
}

public sealed class CardDefinition // свойства вычислены из Fields и только из них
{
    public IReadOnlyList<CardField> Fields { get; } // исходные строки и порядок
    public string CardId { get; }
    public string Name { get; }
    public CardType Type { get; }
    public CardClass? Class { get; }
    public CardRarity? Rarity { get; }
    public CostType CostType { get; }
    public int? CostValue { get; }
    public int? Attack { get; }
    public int? Health { get; }
    public int? Durability { get; }
    public TimeAffinity TimeAffinity { get; }
    public CreatureType CreatureType { get; }
    public CardSubtype Subtype { get; }
    public string Ability { get; }
    public string Keywords { get; }
    public SpellSchool? School { get; }
    public SpellForm? Form { get; }
    public int MaxCopies { get; }
    public string Status { get; }
    public string Origin { get; }
}

public sealed class HeroDefinition { /* ClassId, Class, Id, Name, Health, Armor */ }
public sealed class DeckDefinition { /* DeckId, Name, ClassId, Class, Source, IReadOnlyList<DeckEntry> Cards */ }
public readonly struct DeckEntry { /* CardId, Count */ }
public sealed class CardDataException : Exception { }
```
`ClassId` у героя и колоды — исходная строка. `null` у `Class`, `Rarity`, `Durability`, `Keywords`, `School`, `Form`, `Status` токена — поля нет; «нет поля» и «пусто» различает `Fields`.

**Словарь** — один файл `CardVocabulary.cs`: enum-ы и `internal` таблицы «исходная строка → значение» (сравнение ordinal, одна строка — одно значение):

| Enum | Строки |
|------|--------|
| `CardType` | creature `Creature`, spell `Spell`, weapon `Weapon` |
| `CardClass` | Воин `Warrior`, Чернокнижник `Warlock`, Некромант `Necromancer`, Нейтральная `Neutral` |
| `CardRarity` | common `Common`, standard `Standard`, rare `Rare`, epic `Epic`, legendary `Legendary` |
| `CostType` | mana `Mana`, corpses `Corpses` |
| `TimeAffinity` | «» `None`, Дзень `Day`, Ноч `Night`, «Дзень і Ноч» `DayAndNight` |
| `CreatureType` | «» `None`, Чалавек `Human`, Дух `Spirit`, Нежыць `Undead`, Мярцвяк `Myartsvyak`, Звер `Beast`, Дракон `Dragon`, Нечысць `Nechysts`, Нячысьцік `Nyachystsik`, Русалка `Mermaid`, Конструкт `Construct` |
| `CardSubtype` | «» `None`, Дружына `Druzhina`, Дружыннік `Druzhynnik`, Ахоўнік `Guard`, Злыдзень `Zlydzen`, Начніца `Nachnitsa`, Мара `Mara`, Пачвара `Monster`, Вупыр `Vupyr`, Збіральнік `Collector`, Хапун `Khapun`, Прывід `Ghost`, Птушка `Bird`, Абаротні `Shapeshifter`, Стыхія `Element`, Селянін `Peasant`, Кот `Cat`, Звер `Beast`, Касны `Kasna`, Цень `Shadow` |
| `SpellSchool` | «» `None`, «—» `Dash`, Парадак `Order`, Жыццё `Life`, Вада `Water`, Агонь `Fire`, Цемра `Darkness`, Прырода `Nature`, Свет `Light` |
| `SpellForm` | «» `None`, Ритуал `Ritual` |

**Ошибки чтения** — `CardDataException`, в сообщении ID объекта, поле и значение (у битого JSON и повтора ключа — ID или место вида `cards[0]` и путь из Newtonsoft, без значения): не JSON в понимании `JsonTextReader` или текст после корня; пустой ID карты, токена, героя, колоды; чужие `format`/`version`; повтор ключа; неизвестное или отсутствующее поле (у `cards` обязательны все 20; у `tokens` — 13, остальные 7 допустимы); строка вне словаря; не тот тип; дробное, отрицательное или больше `int`; `null` вне `costValue`, `attack`, `health`, `durability`; повтор ID карты или токена, класса героя, ID колоды; карта колоды вне `cards`, количество < 1.

**Зависимости.** `com.unity.nuget.newtonsoft-json` 3.2.2 — прямая. `precompiledReferences`: Engine — `Newtonsoft.Json.dll`; Tests — он же рядом с `nunit.framework.dll`. В Engine только LINQ to JSON: `JsonTextReader` с `DateParseHandling.None`, `JObject.Load` с отказом на повтор ключей. Нет `JsonConvert`, `JsonSerializer`, `ToObject`, `FromObject`, `Value<T>()`.

**Соответствие эталону.**

| JS-эталон | C# | Сверка |
|-----------|----|--------|
| `card-catalog.js:4` | `CardData.Cards` | Node: текст файла = `buildCardData()`; EditMode: строка из `Fields` = строка файла |
| `battle-engine.js:111-119` `TOKEN_DATA` | `CardData.Tokens` | то же, с порядком |
| `battle-engine.js:317-324` `s.cards` | карты колод, ZAV, токены | Node: `s.cards`, собранный из JSON, совпадает по `JSON.stringify` |
| `approved-test-content.js:3-7` `heroes` | `CardData.Heroes` | Node: текст; EditMode: значения |
| `card-catalog.js:5`, `mw-q010-training.js:16-17`; создание — `deckgame.js:1722`, `:1732` | `CardData.Decks`; порядок `Cards` = порядок `counts` (`battle-engine.js:329`) | Node: текст, `validateDeck`; EditMode: состав, 30 карт |
| `battle-engine.js:160-166`, `:239-241`, `:439-504`, `:1125`; `battle-v05-card-bridge.js:15-18` | словарь | EditMode: каждая строка данных → значение → та же строка |
| `battle-replay.js:23` `checksum` | `CardDefinition.Fields` (подсчёт — вне change) | EditMode: строка из `Fields` |

**Префабы и сцены.** Нет. Новая папка `Assets/MythicalWars/Data/`; JSON импортируется как `TextAsset`, путь и GUID дальше не меняются.

**Удаляется.** Нет. Литерал `TOKENS` и `tools/sync_approved_three_decks.cjs` — строки `openspec/backlog.md` `[→ plan]`.

**Не трогать.** Файлы JS веб-версии и их данные, `tools/sync_approved_three_decks.cjs`, `MythicalWars.Game.asmdef`, `noEngineReferences` у Engine, тест `EngineAssemblyTests`, сцена `Boot`.

## Decisions

1. **Исходные поля списком `Fields`, свойства — из них.** Порядок и наличие восстановимы один в один, рассинхрона свойств и строк быть не может, будущий писатель контрольной суммы не зависит от Newtonsoft.
2. **Токены из `TOKEN_DATA`.** Литерал `TOKENS` задаёт порядок ключей, этот порядок попадает в состояние; `approved-test-content.js` его не воспроизводит.
3. **Одна карта — одна строка JSON.** Читаемый diff и сравнение текста, а не разобранного дерева: порядок и наличие полей ловятся сразу.
4. **Словарь = строки данных + строки сравнений движка** («Дружыннік», `battle-engine.js:164`). Транслитерация там, где смысл пары ждёт решения автора (`Nechysts`/`Nyachystsik`, `Undead`/`Myartsvyak`).
5. **`Assets/MythicalWars/Data/`, обычный ассет.** Подходит и ссылке на `TextAsset`, и Addressables (по GUID) — без переноса.
6. **Колоды в виде, в котором их создаёт веб-версия** (пять полей). `heroName` и `questId` — условия боя Q010, вне объёма.

## Rejected

- **Хранить `JObject` в определении** — изменяем, тянет Newtonsoft в публичный API.
- **Хранить исходную строку JSON целиком** — для поля снова нужен разбор, два источника правды.
- **Перевести строки в стабильные ID в самом JSON** — исходные строки для контрольной суммы пришлось бы хранить второй раз.
- **`JsonConvert` с атрибутами** — рефлексия, риск срезания кода на IL2CPP, порядок полей теряется.
- **`Resources/`, `StreamingAssets/`** — первое навязывает загрузку и всегда в сборке, второе игрок правит на диске и это не `TextAsset`.
- **Значение `Unknown` в enum** — скрывает новую строку библиотеки, эффект молча не сработает.

## Risks

- [Новая строка в каталоге: Node зелёный после выгрузки, EditMode красный, а CI Unity не запускает] → правило в `AGENTS.md`: после выгрузки — EditMode-тесты
- [CRLF в рабочей копии] → `unity/.gitattributes` держит LF, Node-тест приводит CRLF к LF перед сравнением
- [Тест и чтение — одна библиотека] → EditMode сравнивает с сырыми строками файла, не с деревом Newtonsoft
- [IL2CPP не проверяется: Windows на Mono] → только LINQ to JSON; проверка — когда появится сборка IL2CPP
- [Локальные карты игрока с другими строками (классы `deck-model.js:9`)] → их в этих данных нет; решает change с сохранениями и повторами
