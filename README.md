# Мифические войны

Коллекционная карточная игра на Unity: карта мира, бой против бота за героев квестовых колод, тренировочный бой Q010, коллекция и редактор колод, сохранения, звук.

## Запуск

Unity 6000.3.26f1 (URP, Windows; версия записана в [ProjectVersion.txt](unity/ProjectSettings/ProjectVersion.txt)). Откройте папку `unity/` в Unity Hub, сцена — `Assets/MythicalWars/Scenes/Boot.unity`, затем Play. Первое открытие показывает окна «URP Material upgrade» и «Importing scoped registries» — закройте их.

Путь до `unity/` держите коротким (до ~100 символов): иначе Windows упирается в предел 260 символов и шейдеры URP не импортируются.

## Данные и тестирование

- [Источники данных Unity](docs/UNITY_DATA_SOURCES.md) описывают согласование карт, правил, колод и квестов, экспорт каталога и импорт портретов.
- Каталог обновляется командой `node tools/export_unity_card_data.cjs` из корня репозитория.
- Проверки движка, сохранений, колод и ассетов запускаются в Unity Test Runner на вкладке **Edit Mode**. Внешний вид и игровые действия проверяются в **Play Mode** на сцене `Boot`.

## Где что

| Что | Где |
|---|---|
| Код, сцены, арты, звук, данные карт | [unity/Assets/MythicalWars](unity/Assets/MythicalWars) |
| Контрольные данные тестов | [unity/TestData](unity/TestData) |
| Правила для агентов и команды проверки | [AGENTS.md](AGENTS.md) |
| Цикл фич, карта рисков, гейты | [docs/ai-pipeline.md](docs/ai-pipeline.md) |
| Архитектурные решения | [docs/adr](docs/adr/README.md) |
| Требования, очередь, бэклог | [openspec](openspec/) |
| Передача между сессиями | [WORK_CONTEXT.md](WORK_CONTEXT.md) |
| Оглавление документации | [docs/README.md](docs/README.md) |

## Веб-версия

Прежняя веб-версия на JS (GitHub Pages), с которой портированы движок, данные карт и арты, удалена из репозитория. Последний коммит с ней — `4a0c664`:

```powershell
git worktree add ..\mw-web 4a0c664
```
