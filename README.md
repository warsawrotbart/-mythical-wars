# Мифические войны

Рабочая ветка Unity — `codex/library-localization-v05`. Открывайте папку `unity/` из этой рабочей копии через Unity Hub. Версия редактора записана в [ProjectVersion.txt](unity/ProjectSettings/ProjectVersion.txt). Стартовая сцена — `Assets/MythicalWars/Scenes/Boot.unity`.

## Данные и тестирование

- [Источники данных Unity](docs/UNITY_DATA_SOURCES.md) описывают согласование карт, правил, колод и квестов, экспорт каталога и импорт портретов.
- Каталог обновляется командой `node tools/export_unity_card_data.cjs` из корня репозитория.
- Проверки движка, сохранений, колод и ассетов запускаются в Unity Test Runner на вкладке **Edit Mode**. Внешний вид и игровые действия проверяются в **Play Mode** на сцене `Boot`.

## История проекта

Веб-версия сохранена в локальной ветке `codex/archive-web-before-unity-only`. Старые отчёты и исходники можно найти в истории Git. [Оглавление документации](docs/README.md).
