# Источники данных Unity

Рабочий проект находится в папке `unity/` основного репозитория. Согласованные изменения в игре ведём через [папку «Документация» на Google Drive](https://drive.google.com/drive/folders/1sRHSVQ202BggbXGDZTDx8a9czaUhndCx).

| Источник | За какие данные отвечает |
| --- | --- |
| [Библиотека карт](https://docs.google.com/spreadsheets/d/1R8VdNxiRgrvQLbToHcegzOGVNaUPEFxauaGS21ZZfFU/edit) | ID, характеристики и тексты карт и токенов, герои, силы, локализация и ссылки на арты. |
| [Правила игры 0.6](https://docs.google.com/document/d/1OASn6ccVzBsBOUT6LUa3K0PI9VBu2Af_XU1i7KoKwgg/edit) | Правила механик, очерёдность действий и разрешение эффектов. |
| [Игровые колоды для квестов](https://docs.google.com/spreadsheets/d/1XpgRg8phBIIaWQop_kDkmV9i54N2i3FGwyhX9_iuX5M/edit) | Составы колод и количество копий. |
| [Квесты демоверсии](https://docs.google.com/spreadsheets/d/1vbN-M78YGWupZXzq8ksYilA3MOxLfeI2JcnGSfDtEzo/edit) | Участники, стартовые условия, награды и переходы между квестами. |

## От документа до Unity

1. Согласуй изменение в соответствующем документе. При переносе сверь ID, название и механику. Если имя файла арта расходится с ID в библиотеке, используй ID из библиотеки.
2. Обнови [локальный снимок каталога](../integration-data/unity-card-data.snapshot.json). Проверь [файл согласованных правок](../integration-data/approved-unity-test-cards-2026-12-03.json), если изменение затрагивает запись, которую он переопределяет.
3. Из корня репозитория запусти `node tools/export_unity_card_data.cjs`. Генератор записывает `unity/Assets/MythicalWars/Data/card-data.json`. Проверь diff сгенерированного каталога.
4. Запусти Edit Mode-тесты и проверь затронутые сценарии в Play Mode. После локальной проверки сохрани в одном коммите относящиеся к задаче данные, код и тесты.

Базовый снимок собран 3 декабря 2026 года из текущего каталога Unity. Полная сверка всех его строк с документами Drive ещё предстоит. Генератор работает локально. Изменения в Google Sheets попадают в сборку после переноса в снимок и повторного экспорта.

## Локальные инструменты Unity

Проверки правил колод читают контрольные данные из `unity/TestData`. Генератор каталога читает два файла из `integration-data`.

Обычный импорт арта уже работает в Unity. Сохрани исходную иллюстрацию как `unity/Assets/MythicalWars/Art/Illustrations/<ID>.png`, дождись импорта и запусти **Mythical Wars → Rebuild art**. Шаблон карты использует иллюстрацию по ID. Боевой портрет с готовой рамкой подключается отдельно из `Art/BoardIllustrations/<ID>.png`.

Для артов Unity использует готовые ассеты в `unity/Assets/MythicalWars/Art`. Старые инструменты браузерного экспорта сохранены в ветке `codex/archive-web-before-unity-only`. Для новых портретов запусти `powershell -NoProfile -File tools/unity-art/export-board-portrait.ps1 -Illustration <исходник> -Output <новый-PNG>`. Инструмент рендерит локальный исходник со штатной рамкой в PNG 256×304. Он использует Chrome или другой Chromium-браузер, указанный через `-Browser`, и не открывает старую игру. Готовый PNG подключается в Unity через **Rebuild art**.
