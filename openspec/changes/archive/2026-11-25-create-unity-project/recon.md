# Recon

## Код

- Unity-проекта нет: `ProjectVersion.txt` в репозитории не найден, `tools/claude/compile-check.ps1` выходит с кодом 2 «No Unity project yet».
- В корне есть веб-папка `assets/`; на Windows `Assets/` Unity совпала бы с ней — корень репозитория для проекта не годится.
- `compile-check.ps1` ищет проект в корне и в подпапках первого уровня — `unity/` найдёт сам.
- `tools/claude/compile-gate.sh` (`projects=(Assembly-CSharp)`) проверяет только `Assembly-CSharp` и `Assembly-CSharp-Editor`; код в отдельных asmdef он пропустит.
- `tools/check_static_site.py:124` — `root.rglob('*')` обходит весь репозиторий, исключая только `.git` и `_site`: файл больше 25 МиБ, папка `server` или имя `*secret*.json` в `unity/Library` дадут FAIL.
- `tools/build_pages.py:22` копирует `*.html|js|css` корня и папки из `RUNTIME_DIRS` — `unity/` на Pages не попадёт.
- `.github/workflows/ci.yml` — тесты только `tests/*.test.*`, на `unity/` не реагирует.
- `.gitignore:35` `obj/claude-compile-check*/` привязан к корню; папки Unity (`Library`, `Temp`, …) не игнорируются. `.gitattributes` нет, у людей с `core.autocrlf=true` YAML Unity получит CRLF.
- Машина: Unity 6000.3.26f1 с модулями Windows и Web (без Android и iOS); Unity CLI 1.0.0; .NET SDK 10.0.404; git-lfs 3.5.1.
- Образец версий пакетов под тот же редактор — `D:\Remanga\house-frontend\Packages\manifest.json` (R3, UniTask, VContainer 1.17.0, PrimeTween 1.3.8, Addressables 2.10.3, URP 17.3.0, uGUI 2.0.0, Test Framework 1.6.0, `com.unity.pipeline` 0.8.0-exp.1).
- Прогоны после слияния `origin/main`: копия с LF — 328/328 тестов, `check_static_site`, `build_pages`, проверка `_site` зелёные; в рабочей копии 322/328 и FAIL `check_static_site` — только хэши из-за CRLF (ловушка `AGENTS.md`).

## Данные

нет (данные карт переносит следующий change)

## Правила

- ТЗ `11IrO-…` — не сверено: у коннектора нет доступа. Платформы и движок там могли быть описаны.
- Правила 0.6 и ТЗ интеграции `1nYsrW82…` прочитаны поиском по словам: про Unity, платформы, устройства и движок ничего нет.
- D05 (целевые устройства) открыто: `docs/MW_Stage78_Report.md:76`, `README.md:54`. Платформы решает человек — «Вопросы» proposal.
- Правил боя change не касается.

## ADR и ловушки

- ADR нет; этот change даёт первый — 0001 (версия, место, стек).
- Ловушка «`core.autocrlf=true`» — нужен `.gitattributes` для файлов Unity.

## Заменяется

нет (`evolve brief` не запускался: кода порта ещё нет, заменять нечего)

## Бэклог

забираю [→ create-unity-project]: 1 строка (ADR порта)

## Риски

| Риск | Да/нет | Почему |
|---|---|---|
| Правила боя | нет | движок не трогаем, C#-логики нет |
| Данные карт | нет | каталог и колоды не меняются |
| Паритет порта | нет | переносимого поведения ещё нет |
| Сохранения | нет | ключи и форматы не меняются |
| Презентация | нет | анимаций нет |
| Ассеты и сцены | да | новый проект, первая сцена, `.meta`, настройки рендера |
| Вёрстка и устройства | нет | экранов нет, только пустая сцена |
| Производительность | нет | нечего мерить |
| Расхождение с правилами | нет | правил игры не касается; платформы решил человек |

Неизвестное: активна ли лицензия Unity на машине и доступны ли реестры пакетов — выяснится в задачах 1.1–1.2.
