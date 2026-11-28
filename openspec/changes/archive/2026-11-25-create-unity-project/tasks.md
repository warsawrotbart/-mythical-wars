# Tasks

## 1. Проект

- [x] 1.1 Создать `unity/` через Unity CLI (6000.3.26f1, шаблон `3d` с URP, `--bare`, `--no-cloud`, без нового git-репозитория), платформа Windows; проверить лицензию; `ProjectVersion.txt` показывает 6000.3.26f1
  - лицензия Unity Personal активна; Unity Cloud не подключён
- [x] 1.2 `unity/Packages/manifest.json`: пакеты и версии из recon (без glTFast, ProBuilder и консоли отладки), реестры npm и Unity NuGet; лишнее из шаблона убрать; пакеты разрешаются, `packages-lock.json` в git
  - отклонение: `com.unity.inputsystem` 1.20.0 оставлен из шаблона — без него ввод пришлось бы переводить на устаревший Input Manager; решение о вводе — в change с вводом
- [x] 1.3 `.gitignore` (папки Unity внутри `unity/`, `unity/obj/`, `*.csproj`, `*.sln`) и `.gitattributes` (`*.sh` и YAML Unity — LF, `unityyamlmerge` не включать); правила `.gitattributes` не задевают веб-файлы: хэши `editor_manifest.json` и артов в git те же
  - отклонение: правила Unity вынесены в `unity/.gitignore` и `unity/.gitattributes`, в корневом `.gitattributes` только `tools/claude/*.sh` — так они не могут задеть веб-файлы

## 2. Каркас

- [x] 2.1 `unity/Assets/MythicalWars/`: asmdef `MythicalWars.Engine` (`noEngineReferences`), `MythicalWars.Game`, `MythicalWars.Engine.Tests`; в Engine — `AssemblyInfo.cs` с `InternalsVisibleTo`, в тестах — проверка, что Engine не ссылается на UnityEngine; тест зелёный
- [x] 2.2 Сцена `Boot` (камера), единственная в настройках сборки; образцы сцен и ассеты шаблона убрать; запуск в Editor без ошибок консоли
  - убраны сцена и ассеты шаблона, уровень качества Mobile и битые ссылки шаблона URP (8 полей, 9 пустых под-ассетов); имя продукта — «Mythical Wars»

## 3. Харнес

- [x] 3.1 `tools/check_static_site.py`: не заходить в `unity/Library|Temp|Logs|obj|UserSettings|Builds`; файлы `unity/`, попадающие в git, проверяются; `_site` по-прежнему проверяется целиком
  - с настоящей `unity/Library` проверка доходит до конца, остаётся только известная ошибка CRLF
- [x] 3.2 `tools/claude/compile-gate.sh`: для изменённого `.cs` брать имя сборки из ближайшего `*.asmdef`; проверить намеренной ошибкой в Engine — гейт красный, после отката зелёный
  - отклонение: доработан и `compile-check.ps1` — иначе новый `.cs` вне csproj в сборке asmdef не проверялся; ошибка в старом и в новом файле — гейт красный, после отката зелёный
- [x] 3.3 `AGENTS.md` (где `unity/`, версия, сборки, команды; убрать «проект ещё не создан») и `openspec/config.yaml`; ADR 0001 (версия, платформы, место, стек, рендер) пишет `/feat-close`
  - отклонение: `.mcp.json` закреплён на `unity/` (`--project-path`): при нескольких открытых Editor MCP мог попасть в чужой проект

## 4. Проверка

- [x] 4.1 `node --test tests/*.test.cjs tests/*.test.js` и `check_static_site.py` → `build_pages.py` → `--root _site` на копии с LF зелёные; в `_site` нет `unity/`, число файлов то же
  - 2026-11-25, копия с LF: 328/328 и 14/14; `check_static_site` 456 и 450 проверок PASS; `_site` 644 файла, `unity/` нет
- [x] 4.2 `compile-check.ps1 -Project MythicalWars.Engine` и `-Project MythicalWars.Game` зелёные; EditMode-тесты зелёные
  - 2026-11-25: `Engine`, `Game`, `Engine.Tests` OK; EditMode 1/1 (наш тест), в пакетном режиме 2/2 вместе с тестом Addressables
- [x] 4.3 Критерии приёмки: чистый клон открывается в 6000.3.26f1 без ошибок консоли; `git status` после открытия пуст; Unity MCP видит проект (`editor_status`)
  - 2026-11-25: чистый клон — пакетный импорт без ошибок компиляции, тесты 2/2, `git status` пуст; консоль Editor 0 ошибок — в рабочем проекте (клон — ниже); MCP `editor_status` отвечает по `unity/`
  - ревью 2026-11-25 (R10): клон открыт в Editor по короткому пути — консоль без ошибок проекта, `git status` пуст; по пути длиннее ~100 символов часть шейдеров пакета URP не импортируется (предел Windows 260)
- [x] 4.4 Сборка Windows проходит и запускается в пустую сцену
  - 2026-11-25: сборка Windows Success (100 МБ), 25 с работы в `-batchmode -nographics` без исключений; окно — ниже; настройки, которые переписывает первая сборка URP, перенесены в проект, повторная сборка git не меняет
  - ревью 2026-11-25 (R10): окно собранной игры просмотрено, сцена пустая и чёрная; пробная сцена в клоне с кубом URP/Lit отрисована верно
- [x] 4.5 [Ассеты и сцены] нет Missing-ссылок и ошибок консоли; у каждого файла в `unity/Assets` есть `.meta` в git; хэш `editor_manifest.json` прежний, `check_static_site` зелёный на исходниках и `_site`
  - 2026-11-25: Missing-ссылок нет, консоль 0 ошибок и 0 предупреждений; `.meta` у всех файлов `unity/Assets`; хэш `editor_manifest.json` прежний; `check_static_site` зелёный на исходниках и `_site` (копия с LF)

## Анализ

Противоречия: нет
Пробелы: ТЗ не сверено (нет доступа); если там названы другие платформы — вопрос человеку, смена платформы не ломает проект
Легаси: веб-версия остаётся эталоном рядом с `unity/`; её снятие в план не входит
