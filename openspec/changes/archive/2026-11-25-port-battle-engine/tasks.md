# Tasks

## 1. Движок

- [x] 1.1 `BattleState.cs`, `BattleTypes.cs`: состояние и типы по Contract
- [x] 1.2 `BattleEngine.cs`: создание партии, ГСЧ, журнал, рука и колода, ходы
- [x] 1.3 `BattleEngine.Combat.cs`: время, ауры, урон, смерти, кладбище, атаки, силы героев
- [x] 1.4 `BattleEngine.Effects.cs`, `BattleEngine.Cards.cs`: эффекты, цели, выборы, розыгрыш
- [x] 1.5 `BattleEngine.Bot.cs`: бот

## 2. Сверка

- [x] 2.1 `tools/export_unity_battle_traces.cjs`, `tests/fixtures/unity_battle_traces.json`, `tests/unity_battle_traces.test.cjs`
  - 2026-11-25: 270 партий, 26 667 шагов (после ревью), 36 видов отказов; сыграны все 162 карты колод, 5 ZAV, TKN-007 и все шесть сил героев
- [x] 2.2 `Tests/Engine/BattleDescription.cs`, `BattleTraceTests.cs`
  - 2026-11-25: все шаги совпали; намеренная поломка CHR-010 (5 → 4) — расходятся 7 партий, после отката зелёный
- [x] 2.3 `AGENTS.md`: где движок, команда записи трасс

## 3. Проверка

- [x] 3.1 [Правила боя] `node --test tests/*.test.cjs tests/*.test.js` и `node tests/node_deck_battle_tests.cjs` зелёные на копии с LF; `battle-engine.js` не изменён; EditMode-тесты движка зелёные
  - 2026-11-25: 333/333 и 14/14; EditMode 77/77
- [x] 3.2 [Паритет порта] C# повторяет ответ и состояние эталона на каждом шаге трасс; замена: трассы вместо `selfplay_24_matches_v2.1A.csv` и `battle-replay.js` — CSV записан старой версией (3 из 24), контрольная сумма повтора зависит от порядка полей JS (Decisions 2)
  - 2026-11-25: 26 667 из 26 667
- [x] 3.3 [Расхождение с правилами] отличие на CHR-007 и CHR-015 записано в `openspec/rules-divergences.md`, ошибка эталона — в `openspec/backlog.md`
- [x] 3.4 compile-check трёх сборок зелёный; `EngineAssemblyTests` зелёный
  - 2026-11-25: OK

## Анализ

Противоречия: нет
Пробелы: ТЗ не сверено; IL2CPP не проверяется
Легаси: ветки `legacyRules` не перенесены намеренно; `selfplay_24_matches_v2.1A.csv` устарел — `openspec/backlog.md` `[→ plan]`
