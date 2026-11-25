# Tasks

## 1. Экспорт из JS

- [x] 1.1 `tools/export_unity_card_data.cjs` и `unity/Assets/MythicalWars/Data/card-data.json` по Contract «Экспорт» и «Данные»: каталог читать через `vm`, как `tools/sync_approved_three_decks.cjs:7`, токены — `MW_GAME_ENGINE.TOKEN_DATA`; проверить: два запуска подряд дают одинаковый файл, в нём 167 карт, 11 токенов (TKN-006 раньше TKN-005), 3 героя, 5 колод, `git status` не показывает правок JS веб-версии
  - 2026-11-25: 167 карт, 11 токенов, 3 героя, 5 колод, 103 КБ; повторный запуск даёт тот же файл, правок JS нет
- [x] 1.2 `tests/unity_card_data.test.cjs`: текст JSON (CRLF → LF) равен `buildCardData()`; для каждой из пяти колод `s.cards` из `makeGame`, собранный из JSON, совпадает по `JSON.stringify`; все колоды проходят `validateDeck` по картам из JSON; проверить: `node --test tests/unity_card_data.test.cjs` зелёный на рабочей копии с `core.autocrlf=true`, красный при временной правке числа в JSON и при перестановке двух токенов, после отката зелёный
  - 2026-11-25: 4/4 на рабочей копии с `core.autocrlf=true`; красный на подменённом числе, на перестановке токенов, зелёный с CRLF и после отката
  - отклонение: партии собираются для всех 25 пар колод, а не для пяти колод по одной

## 2. Чтение в Engine

- [x] 2.1 (сама сессия: правка пакетов) `unity/Packages/manifest.json` и `packages-lock.json` — `com.unity.nuget.newtonsoft-json` 3.2.2 прямой зависимостью; `MythicalWars.Engine.asmdef` и `MythicalWars.Engine.Tests.asmdef` — `Newtonsoft.Json.dll`; `.meta` новых файлов создаёт Editor; проверить: `recompile` `completed`, консоль без ошибок, в обоих `.csproj` есть ссылка на Newtonsoft, другие пакеты в lock не сменились
  - 2026-11-25: `recompile` completed, ссылка в обоих `.csproj`; в lock сменилась только `depth` Newtonsoft с 1 на 0
- [x] 2.2 `Engine/Cards/`: `CardVocabulary.cs` (enum-ы и таблицы), `CardDefinition.cs` (с `CardField`), `HeroDefinition.cs`, `DeckDefinition.cs`, `CardDataException.cs` по Contract «API и типы» и «Словарь»; проверить: compile-check `MythicalWars.Engine` зелёный
- [x] 2.3 `Engine/Cards/CardData.cs`: `Parse` и `Read`, все случаи Contract «Ошибки чтения», только LINQ to JSON; проверить: compile-check `MythicalWars.Engine` зелёный, grep `JsonConvert|JsonSerializer|ToObject|FromObject|Value<|UnityEngine` по `Engine/` пуст

## 3. Тесты и документы

- [x] 3.1 `Tests/Engine/CardDataTests.cs`: файл читается как `TextAsset` через `AssetDatabase`; 167/11/3/5; строка из `Fields` каждой карты и токена равна строке файла; каждое свойство равно своему полю, строка → enum → та же строка; таблицы словаря без повторов значений, каждая строка словаря, кроме «Дружыннік», встречается в данных; герои и пять колод поэлементно с порядком, по 30 карт; `Parse` и `Read` дают одно и то же; проверить: EditMode зелёные
  - 2026-11-25: EditMode зелёные (см. 4.3)
- [x] 3.2 `Tests/Engine/CardDataErrorTests.cs`: тест на каждый случай Contract «Ошибки чтения», в сообщении есть ID и поле; отдельно — латинская `i` вместо `і` в «Дзень і Ноч», пробел в конце класса, `null` вместо строки вида; строка, похожая на дату ISO, в тексте карты читается без изменений; проверить: EditMode зелёные
  - 2026-11-25: EditMode зелёные (см. 4.3)
- [x] 3.3 `AGENTS.md`, «Где что лежит» и «Проверка»: JSON, типы, команда выгрузки после правки данных в вебе, затем Node-тест и EditMode; JSON руками не править; проверить: пути из текста существуют

## 4. Проверка

- [x] 4.1 `node --test tests/*.test.cjs tests/*.test.js` и `node tests/node_deck_battle_tests.cjs` зелёные на копии с `core.autocrlf=false`; на рабочей копии красных не больше известных из-за CRLF (`AGENTS.md`, ловушки), новый тест зелёный
  - 2026-11-25: копия с LF — 332/332 и 14/14; рабочая копия 326/332, красные — те же 6 проверок хэшей из-за CRLF
- [x] 4.2 Распаковка поля, `check_static_site.py`, `build_pages.py`, `check_static_site.py --root _site` зелёные на той же копии; в `_site` нет `unity/`, число файлов то же, что до change
  - 2026-11-25: 456 и 450 проверок PASS, `_site` 644 файла, `unity/` нет
- [x] 4.3 После `recompile` — `compile-check.ps1` для `MythicalWars.Engine`, `MythicalWars.Game`, `MythicalWars.Engine.Tests` зелёный; все EditMode-тесты зелёные, включая `EngineAssemblyTests`
  - 2026-11-25: compile-check 3 сборки OK (в Engine предупреждение CS1701 о версии netstandard у Newtonsoft); EditMode 71/71, включая `EngineAssemblyTests`
- [x] 4.4 Критерии приёмки: публичный API совпадает с Contract, типов Newtonsoft в нём нет; словарь — в одном файле, локализованных строк-ключей логики в `Engine/` вне его нет; пары «Мярцвяк»/«Нежыць», «Нячысьцік»/«Нечысць», «Дружына»/«Дружыннік», «»/«—» — разные значения; `openspec validate port-card-data --strict` зелёный
  - 2026-11-25: типов Newtonsoft в публичном API нет; локализованных строк в `Engine/` вне `CardVocabulary.cs` нет; `openspec validate --strict` зелёный
- [x] 4.5 Сборка Windows проходит без ошибок с `Newtonsoft.Json.dll` в Engine
  - 2026-11-25: Succeeded, 0 ошибок, `Newtonsoft.Json.dll` в сборке, в логе запуска без окна исключений нет; git не изменился
- [x] 4.6 [Данные карт] `git diff` не содержит `card-catalog.js`, `v05-library-seed.js`, `approved-test-content.js`, `mw-q010-*.js`; пять колод валидны 30/30 (1.2); замена: `tests/t02_militia_catalog.test.cjs` и `tests/t03_legacy_card_fields.test.cjs` против `library-r165.json` — `tools/sync_approved_three_decks.cjs` падает на текущем каталоге (снимок 18.11 старше r165, recon «Код»)
  - 2026-11-25: файлы данных веба не изменены; пять колод 30/30; t02 и t03 зелёные в прогоне 332/332
- [x] 4.7 [Паритет порта] замена: поэлементное сравнение данных JS и C# (1.2: JS = JSON и `s.cards`; 3.1: JSON = `Fields` = свойства) — движка на C# ещё нет, selfplay и повторы проигрывать нечем; осознанных отличий данных нет, строк в `openspec/rules-divergences.md` не добавлено
  - 2026-11-25: JS = JSON = `Fields` = свойства; отличий нет
- [x] 4.8 [Ассеты и сцены] консоль Editor без ошибок, Missing-ссылок нет; `.meta` есть у каждого нового файла и папки в `unity/Assets`, прежние GUID не сменились; сцена `Boot` не изменена; хэш `editor_manifest.json` прежний, `check_static_site` зелёный (4.2)
  - 2026-11-25: консоль после `recompile` 0 ошибок, `missing=0`, `.meta` у всех новых файлов и папок, прежние `.meta` и `Boot` не изменены, хэш `editor_manifest.json` прежний

## Анализ

Противоречия: нет. ADR 0001 оставлял источник данных открытым — решён человеком 2026-11-25, закрывает ADR 0002 на `/feat-close`; активных change на те же файлы нет, в `plan.md` других строк нет
Пробелы: IL2CPP не проверяется (Windows на Mono); `schoolId` и `spellForm` не сверены с r165, живая Библиотека и ТЗ не сверены (recon «Правила»); EditMode-тесты в CI не идут — новую строку каталога ловит локальный прогон; «Дружыннік» в словаре данными не подтверждён, только сравнением движка
Легаси: `card-catalog.js` и `card-data.json` живут рядом, пока веб-версия — эталон, рассинхрон ловит `tests/unity_card_data.test.cjs`; `tools/sync_approved_three_decks.cjs` и литерал `TOKENS` — `openspec/backlog.md` `[→ plan]`; `heroName`, `questId` и условия боя Q010 — `openspec/backlog.md` `[→ plan]`
