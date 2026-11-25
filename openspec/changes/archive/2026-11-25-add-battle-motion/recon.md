# Recon

## Код

- `unity/Assets/MythicalWars/Game/BattleScreen.cs` — 738 строк: ввод, ход партии и вид вместе; `Refresh` рисует сразу итоговое состояние, поэтому урон, смерть и призыв показываются одновременно. Движение есть только у выпада (`Lunge`), появления существа, чисел урона и показа карты бота.
- `unity/Assets/MythicalWars/Game/MenuScreen.cs` — единственный экран меню: сразу выбор колод; кнопка «Меню» в бою (`BattleField.cs`) обрывает партию без вопроса.
- `unity/Assets/MythicalWars/Game/Ui.cs` `UseFont` — один шрифт LiberationSans с поддельным жирным.
- `unity/Assets/MythicalWars/Engine/Battle/` — движок без событий для показа; `BotTurn` отдаёт действие после того, как оно исполнено.
- Эталон событий — `battle-engine.js:40-75` (`captureCombat`, `combatEvent`, `combatBatch`: шаг и снимок состояния после него), `:17` (`captureCardMovements`), `battle-presentation.js` (`publicView`: рука и колода соперника не выдаются). События не попадают в состояние, повторы и ГСЧ.
- Эталон темпа — `battle-motion-config.js` (`attackPrepare` 100, `attackLunge` 140, `attackReturn` 180, `numbers` 620, `summon` 180, `drawReveal` 420, `drawTravel` 240, `playTravel` 320, `opponentReveal` 700, `turnBanner` 600, `hourStep` 520); порядок сцен — `battle-combat-motion.js`, `battle-hand-motion.js`, `battle-turn-motion.js`; reduced motion веба убирает движение и оставляет числа.
- PrimeTween 1.x в `Library/PackageCache/com.kyrylokuzyk.primetween`; холст — Screen Space Overlay, `ParticleSystem` на нём не виден.

## Данные

- Карты, колоды, хранилища не затрагиваются; настройки показа живут до выхода из игры (запись на диск ждёт названия компании, `openspec/plan.md`).

## Правила

нет: правила боя не меняются, документы темпа и вида показа не задают (D04 — решение человека, финальная приёмка)

## ADR и ловушки

- ADR 0001 — PrimeTween, uGUI; 0003 — расхождение с JS ловят трассы; 0004 — экраны из кода, динамический TMP.
- Editor без фокуса не крутит Play Mode: `Application.runInBackground` и `QueuePlayerLoopUpdate`.

## Заменяется

- `BattleScreen.Refresh` по живому состоянию → показ снимков; `Lunge`, `ShowPlayed`, `Popup`, `Remove` → проигрыватель шагов.
- `MenuScreen` как выбор колод → `DeckScreen`; шрифт LiberationSans → запасной.

## Бэклог

забираю [→ plan] частично: «анимации по событиям движка» и «reduced motion» из строки «Экран боя Unity»

## Риски

| Риск | Да/нет | Почему |
|---|---|---|
| Правила боя | да | правятся файлы движка C#: запись шагов рядом с логикой |
| Данные карт | нет | не читаются по-новому и не меняются |
| Паритет порта | да | события и темпы повторяют `combatEvent` и `battle-motion-config.js` |
| Сохранения | нет | настройки на диск не пишутся |
| Презентация | да | очередь шагов, скрытая информация, reduced motion, блокировка ввода |
| Ассеты и сцены | да | шрифты, поля `GameBootstrap` в `Boot.unity` |
| Вёрстка и устройства | да | новые экраны меню, паузы, рука веером, баннеры |
| Производительность | да | частицы, пульсация подсветки, снимки состояния |
| Расхождение с правилами | нет | правил не касается |
