# Recon

## Код

- `battle-engine.js:313` `makeGame`, `:428` `confirmMulligan`, `:1302` `startTurn`, `:1317` `endTurn`, `:1359` `playCardResolved`, `:1402` `eligibleAttackTargets`, `:1407` `attackStatus`, `:1427` `attackResolved`, `:237` `heroPowerStatus`, `:273` `useHeroPowerResolved`, `:1595` `runBotTurn` — переносимое поведение; эффекты карт — `switch(cardId)` в `deathrattle` `:600`, `resolveSpell` `:947`, `onMinionPlayed` `:1048`, `onWeaponPlayed`, `onWeaponAttack`, `onCardPlayed`, `onEndTurn`, `onStartTurn` `:1267`.
- `battle-engine.js:125` — ГСЧ xorshift32 в `randomState`; `pick` не тратит число на пустом списке; `choiceSpec` (`:740`) для NEU-001 сам тратит ГСЧ и запоминает предложение в `discoveryOffers`, поэтому `actionStatus` тоже меняет состояние.
- `collectDeaths` (`:655`) заменяет массив `board`, остальные места меняют его на месте.
- Сортировки JS устойчивые; у бота — дробные оценки и `localeCompare` по uid (`:1474`, `:1573`).
- `legacyRules` (`:311`) — правила старых сохранений; `combatEvent`/`captureCombat`/`captureCardMovements` (`:15-59`) — события анимаций, состояние не меняют; `importBattle`, `debugAction`, `eventJournal` (`:1611-1710`) — сохранения и отладка.
- `battle-replay.js:21-30` — контрольная сумма по `JSON.stringify` состояния, зависит от порядка появления полей объектов.
- Ошибка эталона: CHR-007 ночью без цели (`:1119`) и CHR-015 без цели (`onWeaponPlayed`) бросают `TypeError` после оплаты карты; бот ночью с пустым полем соперника так разыгрывает CHR-007.
- `examples/selfplay_24_matches_v2.1A.csv` записан старой версией: текущий JS повторяет 3 партии из 24.
- `unity/Assets/MythicalWars/Engine/Cards/` — данные карт (ADR 0002); `DeckDefinition` и словарь доступны тестам через `InternalsVisibleTo`.

## Данные

- Карты, токены, герои и колоды — `card-data.json`, числа не меняются. Ключи хранилища и сохранения не затронуты.

## Правила

- Правила 0.6, Библиотека r165: расхождения 1–3 уже приняты (`openspec/rules-divergences.md`), эталон JS им следует; перенос правил не меняет.
- ТЗ: не сверено — нет доступа.
- Отличие порта от эталона: на CHR-007 и CHR-015 без цели порт не падает (`rules-divergences.md`, 6).

## ADR и ловушки

- ADR 0001 (правила только в `MythicalWars.Engine`), ADR 0002 (данные и словарь). Ловушки: порядок токенов, ветки `legacyRules`.

## Заменяется

нет: движка в Unity ещё нет

## Бэклог

забираю [→ plan]: 1 строка — «Сверочный стенд JS ↔ C#»

## Риски

| Риск | Да/нет | Почему |
|---|---|---|
| Правила боя | да | движок C# |
| Данные карт | нет | данные только читаются |
| Паритет порта | да | повторяет `battle-engine.js` |
| Сохранения | нет | сохранений Unity нет, старые партии веба в Unity не открываются |
| Презентация | нет | событий для анимаций в этом change нет |
| Ассеты и сцены | нет | только код и тестовая фикстура |
| Вёрстка и устройства | нет | экранов нет |
| Производительность | нет | пошаговая логика без кадра |
| Расхождение с правилами | да | отличие от эталона на CHR-007 и CHR-015 |
