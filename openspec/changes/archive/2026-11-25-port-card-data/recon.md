# Recon

## Код

- `card-catalog.js:4` — `window.MW_CANONICAL_CARDS`: 167 карт, у всех одни и те же 20 полей в одном порядке (`cardId … origin`); `card-catalog.js:5` — `MW_APPROVED_EXAMPLE_DECKS`: 3 колоды (`id`, `name`, `classId`, `source`, `counts`).
- `approved-test-content.js:3` — 11 токенов `TKN-001…011` (13 полей, порядок одинаковый, без `classId`, `rarityId`, `durability`, `keywords`, `schoolId`, `spellForm`, `status`) и 3 героя (`id`, `name`, `health`, `armor`) по классу.
- `battle-engine.js:111-118` — значения литерала `TOKENS` из 5 токенов перекрывает `Object.assign(TOKENS,APPROVED.tokens)`, но литерал задаёт порядок ключей: `TOKEN_DATA` (`:119`, экспорт `:1721`) — TKN-001, 002, 003, 004, 006, 005, 007…011. Этот порядок попадает в `s.cards` (`:324`) и в контрольную сумму.
- `battle-engine.js:322-324` — в партию копируются карты обеих колод, `ZAV-001…005` (`battle-engine.js:120`) и все токены. `__coin__` (`battle-engine.js:344`) данных карты не имеет.
- `mw-q010-data.js:8-11`, `mw-q010-training.js:8` — 2 колоды Q010 (`deckId`, `name`, `classId`, `heroName`, `questId`, `counts`; `source` добавляет `mw-q010-training.js`). `deckgame.js:1720`, `deckgame.js:1727` — веб-версия создаёт у игрока все пять колод.
- `deck-model.js` — `fromSaved`, `indexCatalog`, `validateDeck`, `cardCopyLimit`; в этом change не переносятся.
- Движок сравнивает локализованные строки: класс (`battle-engine.js:239-241`, `:328`), время «Дзень»/«Ноч» (`:439-504`), вид «Чалавек»/«Дух» (`:160-161`), подтип «Селянін», «Дружына»/«Дружыннік», «Кот», «Касны» (`:163-166`), `spellForm` «Ритуал» (`:1125`). Соответствие классов и редкости уже есть: `battle-v05-card-bridge.js:15-18`.
- `battle-replay.js:21-30` — контрольная сумма FNV-1a по `JSON.stringify` состояния; состояние содержит определения карт целиком (`battle-engine.js:320`), поэтому для будущей сверки повторов важны исходные строки, порядок и наличие полей.
- `unity/Assets/MythicalWars/Engine/MythicalWars.Engine.asmdef` — `noEngineReferences: true`, `overrideReferences: true`, `precompiledReferences: []`. `unity/Assets/MythicalWars/Tests/Engine/` — EditMode-тесты.
- `unity/Packages/packages-lock.json:112` — `com.unity.nuget.newtonsoft-json` 3.2.2 стоит как зависимость `com.unity.pipeline`, в `manifest.json` его нет.
- `unity/ProjectSettings/ProjectSettings.asset:838` — для Windows Mono; IL2CPP только у Android.
- Тесты эталона: `tests/t02_militia_catalog.test.cjs`, `tests/t03_legacy_card_fields.test.cjs` (каталог против `library-r165.json`), `tests/approved_three_decks_20261118.test.cjs`, `tests/node_deck_battle_tests.cjs`.
- `tools/sync_approved_three_decks.cjs` на текущем каталоге падает: «Unexpected balance change NCR-027 costValue» (снимок 18.11: 6, каталог r165: 5); снимок старше каталога и по 60 текстам. До отказа файлы не пишутся.

## Данные

- Карты: KNZ 39, CHR 45, NEU 49, ZAV 5, NCR 29. Токены TKN-001…011. Колоды `sample-warrior`, `sample-warlock`, `sample-necro`, `D_START_MILITIA`, `D_TRAINING_WARRIOR` — все пять проходят `validateDeck` (30/30).
- Значения: `cardType` creature/spell/weapon; `classId` Воин, Чернокнижник, Некромант, Нейтральная; `rarityId` common/standard/rare/epic/legendary; `costType` mana/corpses; `timeAffinityId` «», Дзень, Ноч, «Дзень і Ноч» (NEU-001); `creatureTypeId` «», Чалавек, Дух, Мярцвяк, Звер, Дракон, Нечысць, Русалка, Нячысьцік, Нежыць, у токенов ещё Конструкт; `schoolId` «», «—», Парадак, Жыццё, Вада, Агонь, Цемра, Прырода, Свет; `spellForm` «», Ритуал; 17 подтипов у карт, у токенов ещё «Цень» (TKN-003); «Дружыннік» в данных нет, только сравнение `battle-engine.js:164`.
- Числа целые неотрицательные или `null`; `costValue` `null` только у ZAV. В текстах есть U+2009 и U+202F; все строки в NFC.
- Токены не имеют полей, которые у карт пусты: «нет поля» и «пусто» — разные вещи для контрольной суммы.
- Ключи хранилища и сохранения не затронуты.

## Правила

- Библиотека карт r165 (`docs/integration-2026-11-19/sources/library-r165.json`): `card-catalog.js` совпадает по 16 полям всех 167 карт (расхождений 0) и по порядку; `schoolId` и `spellForm` в снимке листа «Карты» отсутствуют — не сверены. У ZAV в снимке нет ресурса, в каталоге `mana`.
- Токены r165: совпадают имя, статы, время, вид, подтип, текст; класса, ключевых механик и школы у токенов движка нет (в r165 есть класс и механики, у TKN-007 — школа «Жыццё»). `costValue`: в снимке пусто, в движке 0 (у TKN-006 — 1, как «Мана» снимка); TKN-007 — 4 в обоих. Перенос берёт значения движка.
- Колоды Q010 совпадают с `quest-decks-r21.json`.
- Живая таблица Библиотеки: не сверено — коннектор документов таблицу не открывает («Document not found»). ТЗ `11IrO-…`: не сверено — нет доступа.
- Подтверждённых расхождений NCR-025/027/028 (`openspec/rules-divergences.md`, 1–3) данные не меняют: каталог уже по r165.

## ADR и ловушки

- ADR 0001: правила — в `MythicalWars.Engine` без UnityEngine; источник данных карт там открыт.
- Ловушка «не читать целиком `card-catalog.js`» — экспорт скриптом.
- Ловушка `core.autocrlf` — `unity/.gitattributes` держит JSON в LF.

## Заменяется

нет: в Unity данных ещё нет; веб-версия остаётся эталоном. `evolve brief` отдельно не запускался — единственное накопление в зоне (литерал `TOKENS`, `battle-engine.js:111-117`: значения перекрыты, порядок ключей действует) уходит строкой в бэклог.

## Бэклог

забираю `[→ plan]`: 2 строки — «Стабильные ID вместо локализованных строк» и «Источник данных карт для Unity» (решено: `card-catalog.js`).

## Риски

| Риск | Да/нет | Почему |
|---|---|---|
| Правила боя | нет | движок и эффекты не переносятся |
| Данные карт | да | числа, тексты и составы колод копируются в Unity |
| Паритет порта | да | C#-типы повторяют данные JS-эталона |
| Сохранения | нет | форматы и ключи не меняются |
| Презентация | нет | событий и анимаций нет |
| Ассеты и сцены | да | новый файл данных и `.meta` в `unity/Assets` |
| Вёрстка и устройства | нет | экранов нет |
| Производительность | нет | один файл около 100 КБ, читается один раз |
| Расхождение с правилами | нет | перенос значений движка без изменений; отличия токенов и ZAV от r165 записаны в `openspec/rules-divergences.md` (4, 5), на правила боя не влияют |
