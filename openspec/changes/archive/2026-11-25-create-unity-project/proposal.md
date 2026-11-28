# Proposal

Состав: recon, proposal, tasks, review; риски: Ассеты и сцены
Утверждено: 2026-11-24, Valerii — запуск /feat-run

## Why

Порт на Unity начинается с пустого места: нет проекта, а версия, платформы, место в репозитории и стек не закреплены. Без этого нельзя переносить данные карт и движок и нельзя включить уже подключённые проверки C#. Если положить проект рядом с веб-версией без подготовки, он сломает её проверки (recon: `check_static_site.py:124`, папка `assets/`, окончания строк).

## What Changes

- Unity-проект в `unity/`: 6000.3.26f1, URP с обычным (3D) рендером, платформа сборки Windows.
- Пакеты: uGUI/TextMeshPro, Test Framework, Unity Pipeline (MCP), PrimeTween, VContainer, R3, UniTask, Addressables. Версии — как в «домике».
- Сборки кода: `MythicalWars.Engine` (без ссылок на UnityEngine), `MythicalWars.Game`, `MythicalWars.Engine.Tests` (EditMode).
- Пустая стартовая сцена `Boot` в настройках сборки.
- Git: `.gitignore` и `.gitattributes` для `unity/`.
- Харнес: `check_static_site.py` не заходит в генерируемые папки Unity; `compile-gate.sh` проверяет сборки asmdef; `AGENTS.md` описывает созданный проект; ADR 0001 — на `/feat-close`.

**Вне объёма:** данные карт, движок на C#, сверочный стенд JS ↔ C#, карты, поле, HUD, арты, звук, сборка для Web, Android и iOS, CI для Unity, Git LFS.

## Capabilities

### New Capabilities

### Modified Capabilities

## Impact

`unity/` (новая), `.gitignore`, `.gitattributes` (новый), `tools/check_static_site.py`, `tools/claude/compile-gate.sh`, `AGENTS.md`, `openspec/config.yaml`, `docs/adr/`. Поведение веб-версии и состав Pages не меняются.

## Вопросы

| Вопрос | Варианты / ответ | Кто решил |
|--------|------------------|-----------|
| Платформы Unity-версии | Windows, Web, Android, iOS → Windows | человек, 2026-11-24 |
| Где лежит проект | `unity/` в этом репозитории, отдельный репозиторий → `unity/` | человек, 2026-11-24 |
| Стек | минимальный (PrimeTween и пакеты Unity); как в «домике» (плюс VContainer, R3, UniTask, Addressables) → «и то и то»: оба набора вместе | человек, 2026-11-24 |
| Поле боя | 2D, 3D-гавань, решить позже → позже; рендер выбран так, чтобы подошло любое | человек, 2026-11-24 |
