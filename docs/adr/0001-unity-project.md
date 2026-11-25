# 0001. Unity-проект: место, версия, платформа, стек

Статус: Принято
Дата: 2026-11-25

## Контекст

Игра переносится с веб-версии на Unity; веб-версия остаётся рабочей игрой и эталоном поведения. До переноса данных и движка надо закрепить место проекта, версию, платформу и стек, чтобы проверки веб-версии и Pages не сломались.

## Решение

- **Место:** `unity/` в этом репозитории. Код — `unity/Assets/MythicalWars/`.
- **Версия и платформа:** Unity 6000.3.26f1 (6.3 LTS), сборка для Windows.
- **Рендер:** URP 17.3.0 с обычным (3D) рендером, один уровень качества `PC`. Подходит и для 2D-поля, и для 3D-гавани; каким будет поле боя, решается позже.
- **Сборки:** `MythicalWars.Engine` — правила боя, `noEngineReferences`, без UnityEngine; `MythicalWars.Game` — всё остальное, ссылается на Engine; `MythicalWars.Engine.Tests` — EditMode.
- **Стек:** uGUI/TextMeshPro, PrimeTween 1.3.8, VContainer 1.17.0, R3, UniTask, Addressables 2.10.3, Test Framework 1.6.0, `com.unity.pipeline` 0.8.0-exp.1 (Unity MCP). Версии закреплены в `unity/Packages/manifest.json` и `packages-lock.json`.
- **Git:** правила Unity лежат в `unity/.gitignore` и `unity/.gitattributes` (LF), корневой `.gitattributes` веб-файлы не задевает. Git LFS не подключён.

Платформу, место, стек и отсрочку решения о поле выбрал человек 2026-11-24.

## Отвергнуто

- Проект в корне репозитория — `Assets/` на Windows совпадает с веб-папкой `assets/`.
- Отдельный репозиторий — JS-эталон и сверка JS ↔ C# окажутся в разных местах.
- Минимальный стек (только PrimeTween и пакеты Unity) — человек выбрал оба набора вместе.
- 2D-рендерер URP — закрыл бы 3D-поле до решения о нём.
- Сборки Web, Android, iOS — не выбраны; на машине разработки нет модулей Android и iOS.

## Последствия

- Правило боя живёт только в `MythicalWars.Engine`; ссылку на UnityEngine ловят `noEngineReferences` и тест `EngineAssemblyTests`.
- Новая сборка или ссылка в asmdef — `recompile` в Editor, чтобы обновились `*.csproj`; проверка — `tools/claude/compile-check.ps1`.
- `tools/check_static_site.py` пропускает папки из `unity/.gitignore`; `tools/build_pages.py` `unity/` не публикует.
- Не решено: система ввода (Input System 1.20.0 стоит из шаблона), название компании и идентификатор приложения, источник данных карт и артов — `openspec/backlog.md`, «Unity-порт».

## История
