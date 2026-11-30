# Design

## Визуальная спецификация

Эталоны лежат в `.design-cache/add-world-map/reference/`: `living_map_day.png`, `living_map_night.png` (прототип), `menu-1920.png`, `menu-1280x720.png`. Компоновка — по `source.png` (картинка человека). Координаты ниже даны в пикселях исходника 1280×685 (левый верх — 0,0). В сцену 1920×1080 они переводятся так: ×1,5 по обеим осям, плюс 26,25 по y.

| Экран, состояние | Раскладка и вид | Тайминги |
|---|---|---|
| Карта, день | Подложка Stage — цвет (0.08, 0.06, 0.05). Карта вписана по ширине: (0; 26,25) размером 1920×1027,5 px. Полосы по 26,25 px сверху и снизу. Рамка, HUD и таблички — из текстур, как в прототипе | Авто-цикл 80 с: время без масштаба |
| Карта, ночь | Как в `living_map_night.png`, поверх — `BattleLook` камеры холста | Переход по медальону — `Motion.DayNightToggle` = 1,5 с |
| Наведение на табличку | `Ui.Light`: `Fx.Glow`, Ui.Gold, альфа 0,35; прямоугольник таблички ±8 px | Появление и уход — 0,16 с без масштаба (как `ButtonMotion`) |
| Выбранная табличка | Рамка `Ui.Frame` (Ui.Gold) по прямоугольнику ±8 px и свечение под ней | Пульс альфы свечения 0,25↔0,5, период `Motion.MapPulse` = 1,6 с; при «меньше движения» — постоянно 0,4 |
| Панель | Поверх залатанной центральной панели (375..855; 583..677). Миниатюра (410..530; 592..668) — только у лагеря. Название — `Ui.Title` 38, Ui.Gold. Строка — `Ui.Text` 26, Ui.Pale. Кнопка — `Ui.Button` 34, Ui.Chosen, 200×64, у правого края панели. Без миниатюры текст начинается от x 400 | Новое содержимое — `Ui.PopIn` (`Motion.Window`) |
| Значки HUD | Медальон (25..135; 15..115), значок карт (145..235), «?» (1185..1245) — подсветка `Ui.Light`, как у табличек. Портрет, книга, календарь, часы — подсказка «Скоро» (`Ui.Text` 24, Ui.Amber на плашке Ui.Ink) над значком | 0,16 с |
| Справка | Затемнение 0,72, `Ui.Window` 760×420 по центру, заголовок 56, текст 28, кнопка «Закрыть» | `Ui.PopIn`, `Sfx.Open` |
| Выход | `Ui.Button` «В меню», размер 28, Ui.Dark, 150×58 в (1731; 65) сцены — правый верх внутри рамки | — |
| Подтверждение | `MainMenu.Confirm` без изменений | — |
| Бой с карты | Пауза: «Выйти на карту» (кнопка 500 px, 40). Итог: «На карту» (кнопка 380 px, 44) | — |
| 1280×720 | Тот же кадр в масштабе ⅔ | — |
| 1024×768 | Stage 1024×576 с чёрными полосами камеры, внутри — полосы карты | — |

Точные прямоугольники значков и панели замеряются по `source.png` в задаче 3.1. Если замер расходится с таблицей больше чем на 10 px, это записывается в tasks подпунктом `отклонение:`.

## Contract

**ADR:** 0004, 0005, 0006, 0007, 0009, 0010; черновик 0011 (камера карты).

**API и типы** (всё `internal`, namespace `MythicalWars.Game`, сборка `MythicalWars.Game`, тесты видят через `InternalsVisibleTo`).
```csharp
internal enum MapLocationKind { Training, Stronghold, Closed }

internal sealed class MapLocation
{
    public string Id { get; }            // camp, polatsk, hut, vargin, rusalki, mill, ekiman, robbers
    public string Name { get; }          // как на табличке
    public Rect Label { get; }           // табличка, px исходника, левый верх
    public MapLocationKind Kind { get; }
    public string Line { get; }          // строка панели
    public string Action { get; }        // подпись кнопки; null — кнопки нет
    public string QuestId { get; }       // "Q010" у лагеря, иначе null
}

internal static class WorldMapLocations
{
    public const string StartId = "camp";
    public static IReadOnlyList<MapLocation> All { get; }   // 8, порядок — recon «Таблички»
    public static MapLocation Find(string id);              // неизвестный id — null
}

internal static class WorldMapLayout
{
    public const float SourceWidth = 1280, SourceHeight = 685, Scale = 1.5f, Top = 26.25f;
    public static readonly Rect Medallion, Portrait, Cards, Book, Panel, CampThumbnail, Calendar, Hourglass, Help; // px исходника
    public static Rect ToStage(Rect source);                 // в координаты Ui (левый верх)
    public static Vector2Int TextureSize(float canvasScale); // экранный размер карты, не больше 1920×1028, не меньше 1×1
}

internal sealed class MapDayNight
{
    public const float CycleSeconds = 80;
    public MapDayNight(bool auto);       // auto = !ReducedMotion
    public float Night { get; }          // 0 — день, 1 — ночь
    public bool IsNight { get; }         // Night >= 0.5
    public void Advance(float seconds);  // без масштаба времени; без auto — ничего
    public void Toggle();                // к противоположному: auto — за Motion.DayNightToggle с продолжением цикла, иначе сразу
}

internal enum BattleExit { Menu, Map }
internal static class BattleExits
{
    public static string PauseLabel(BattleExit exit);   // «Выйти в меню» | «Выйти на карту»
    public static string ResultLabel(BattleExit exit);  // «В меню» | «На карту»
}

internal sealed class WorldMapWorld : MonoBehaviour     // порт LivingMap.cs
{
    public static void Use(Shader map, Shader particle, Texture2D mask, Texture2D flow); // из GameBootstrap.Awake, как Fx.Use
    public static WorldMapWorld Create(BattleArt art, Camera camera, bool reducedMotion);
    public RenderTexture Target { get; }
    public void Fit(Vector2Int size);    // пересоздаёт RT при смене размера, старую освобождает
    public MapDayNight DayNight { get; }
}

internal sealed class WorldMapScreen : MonoBehaviour
{
    public static WorldMapScreen Show(RectTransform stage, BattleArt art, Camera mapCamera, bool unfinishedBattle,
        Action onTraining, Action onCollection, Action onMenu);   // Полацк и значок карт — оба onCollection
}
```
Изменения сигнатур:
- `MainMenu.Show(stage, art, onContinue, onPlay, onFreeBattle, onCollection, onQuit, notice)` — `onTraining` заменён на `onFreeBattle` (пункт «Вольный бой» вторым после «Играть»). При незаконченной партии в `Confirm` обёрнут только `onFreeBattle`; «Играть» ведёт на карту без вопроса. Число пунктов прежнее (5, с «Продолжить» — 6). `MainMenu.Abandon` становится `internal const`.
- `BattleScreen.Show(engine, art, onAgain, onExit, notice = null, onCommit = null, BattleExit exit = BattleExit.Menu)`.
- `PauseMenu.Open(stage, art, onRestart, onExit, BattleExit exit)`.
- `BattleDialogs.Result(stage, art, winner, onAgain, onExit, BattleExit exit)`.
- `Motion` получает `DayNightToggle = 1.5f` и `MapPulse = 1.6f`.

Флоу в `GameBootstrap`:
- «Играть» → `ShowMap`. `OpenMap` перед показом зовёт `Flush` и `_store.LoadBattle(_data) != null`.
- «Вольный бой» → `ShowDecks` → `DeckScreen.Show(…, StartBattle, ShowMenu)` (как прежнее «Играть») → `BattleExit.Menu`.
- Лагерь → `NewBattle(Q010, BattleExit.Map)`. `StartTraining` остаётся действием лагеря.
- Полацк (`Stronghold`) и значок карт → `CollectionScreen.Show(…, ShowMap)`; из меню → `ShowMenu`. Выбранная локация живёт в статическом поле экрана, поэтому «Назад» возвращает с выбранным Полацком.
- `ContinueBattle` → `BattleExit.Menu`. «Ещё раз» сохраняет `exit` своей партии.
- Подтверждение на карте — `MainMenu.Confirm(stage, art, MainMenu.Abandon, "Начать новую", …)` только на кнопке «В бой» лагеря. У Полацка подтверждения нет: коллекция партию не бросает.
- Esc на карте: `EscapeClose.Add(<корень карты>, onMenu)`. Корень открыт первым, поэтому любое окно поверх закрывается раньше. API `EscapeClose` не меняется.

**Соответствие прототипу.**
| Прототип | Game | Сверка |
|---|---|---|
| `LivingMap.cs:79-115` `Awake` | `WorldMapWorld.Create`: те же точки, эффекты, порядки; объекты на слое `WorldMap` | кадры против `living_map_day/night.png` |
| `:117-161` `Update`, `Time.time` | собственные часы `+= Time.unscaledDeltaTime` (шаг не больше 0,1 с), `MapDayNight` | темп «быстро» — та же скорость |
| `:181-191` `FitCamera` | не переносится: камера сцены «World Map Camera» | `Camera.main` без изменений |
| `LivingMap.shader` `_Time.y` | свойство `_MapTime` материала | — |
| `Particles()` | `main.useUnscaledTime = true`; при «меньше движения» не создаются | — |
| `LivingMapEditor.cs:8-44` | правило `Art/Map/` в `BattleArtImport` | `.meta`: сжатие, sRGB |

**Рендер карты.**
- Камера — объект сцены «World Map Camera»: Untagged, без `AudioListener`, `Camera` выключена. Позиция (0, −100, −10); мир — в позиции камеры + (0, 0, 10).
- Настройки камеры: ортография, size 3,425, near 0,3, far 20, SolidColor (0.08, 0.06, 0.05, 1), culling mask — только `WorldMap`, depth −10, MSAA выкл, HDR вкл, occlusion culling выкл.
- `UniversalAdditionalCameraData`: Base, `m_RendererIndex 1`, `m_RenderPostProcessing 0`, `m_RequiresDepthTextureOption 0` (Off), `m_RequiresOpaqueTextureOption 0` (Off), `m_RenderShadows 0`, `m_VolumeLayerMask 0`, `m_Antialiasing 0`.
- Рендерер `Assets/Settings/WorldMap_Renderer.asset`: Universal, Forward (`m_RenderingMode 0`), без фич (SSAO нет), без depth priming. Добавляется вторым в `PC_RPAsset` `m_RendererDataList`; рендерер по умолчанию остаётся 0.
- Слой `WorldMap` — индекс 8 в `TagManager`. `Main Camera` в `Boot.unity`: culling mask Everything без бита 8 (4294967039). Других изменений `Main Camera` нет, в коде камера не настраивается.
- RT: `GraphicsFormat.B10G11R11_UFloatPack32` (без альфы, значения выше 1 сохраняются), глубина `D16_UNorm` (рендер-граф URP требует буфер глубины у цели камеры, без него ошибки в консоли каждый кадр), без мипов, Bilinear. Размер — `WorldMapLayout.TextureSize(canvas.scaleFactor)`, проверяется в `LateUpdate` экрана. При смене размера — `Fit`: новая RT, `camera.targetTexture` и `RawImage.texture` переназначаются, старая RT освобождается. Ожидаемые размеры: 1920×1080 → 1920×1028, 1280×720 → 1280×685, 1024×768 → 1024×548.
- `RawImage` лежит в Stage в `ToStage(0, 0, 1280, 685)`, `raycastTarget false`; клипуется `RectMask2D` Stage.
- Уборка: `WorldMapScreen` — компонент на ребёнке Stage, его уничтожает `Ui.Clear`. `OnDestroy` уничтожает мир, материалы, `Sprite.Create`-спрайты и RT, а камере ставит `targetTexture = null`, `enabled = false`.

**Данные и сохранения.** Не меняются. Откуда начат бой — `BattleExit` в замыкании `OpenBattle`, только в памяти сессии. Формат `battle.json` прежний, `settings.json` прежний.

**Эталон `unity/TestData/`.** Не задет.

**Префабы и сцены.**
- `Boot.unity`: новый объект «World Map Camera» (выше), culling mask `Main Camera`, новые поля `GameBootstrap`: `_mapShader`, `_mapParticleShader` (Shader), `_mapMask`, `_mapFlow` (Texture2D), `_mapCamera` (Camera).
- Ассеты переносятся вместе с `.meta`, GUID сохраняются:
  - `Art/Map/living_map{,_frame,_labels,_ship,_wheel,_bird,_glow,_smoke,_mask,_flow}.png`;
  - новый `Art/Map/living_map_camp.png`;
  - `Game/Shaders/WorldMap.shader` («MythicalWars/World Map», guid `da8f56b6…`);
  - `Game/Shaders/WorldMapParticle.shader` («MythicalWars/World Map Particle», guid `ff350bbe…`).
- Правило импорта `Art/Map/` в `BattleArtImport.OnPreprocessTexture`, `GetVersion` 3 → 4:
  - общее: без мипов, Uncompressed, Clamp, Bilinear, NPOT None, PPU 100, `FullRect`, у корабля опора снизу по центру;
  - `living_map_mask`, `living_map_flow` — тип Default, sRGB выкл, `alphaIsTransparency` выкл (не попадают в каталог);
  - остальные — Sprite, `alphaIsTransparency` вкл; ключи каталога `Map/<имя>` (9 спрайтов).
- Генератор: `tools/export_unity_world_map.py <source> <Art/Map>`. Исходник — `tools/world_map_source.png`, побайтно равен `source.png`. Генератор латает в `living_map_frame.png` текст панели, следы и «3», кнопку «ПАЧАЦЬ» и миниатюру, а миниатюру вырезает в `living_map_camp.png`.

**Удаляется.**
- `Prototypes/LivingMap/Scripts/LivingMap.cs` — после порта, задача 8.1.
- `Prototypes/LivingMap/Editor/LivingMapEditor.cs`: правило импорта сливается в задаче 2.1, меню сборки сцены снимается в задаче 8.1.
- `LivingMapPrototype.unity` с `.meta`, папка `Assets/Prototypes/` и `Assets/Prototypes.meta` — задача 8.1.
- `Tools~/make_textures.py`, `Tools~/source.png` — переносятся в `tools/`, задача 2.6.
- `FitCamera` — не переносится, задача 5.1.
- Пункт «Тренировочный бой», параметр `onTraining`, обёртки `Confirm` у «Играть» и «Тренировочного боя» (`MainMenu.cs:34-43`) — задача 7.1; на их месте — «Вольный бой» с `Confirm`.
- Привязка «Играть» → `ShowDecks` (`GameBootstrap.cs:106`) — задача 7.2; `ShowDecks` и `DeckScreen` «Назад» → меню остаются за «Вольным боем».
- Зашитые «Выйти в меню» и «В меню» (`PauseMenu.cs:23`, `BattleDialogs.cs:132`) — задача 7.3.
- Запечённые портрет, книга, календарь, часы, медальон и заплатки генератора снять нельзя — арта без HUD нет. В бэклог: `[→ триггер: чистовой арт карты от художника] заменить запечённый HUD и заплатки генератора слоями`.

**Не трогать.**
- `Engine/`, `Data/card-data.json`, `unity/TestData/`, `Engine/Saves/` и форматы файлов.
- `DeckScreen`, `CollectionScreen`.
- Кнопка «Меню» на поле (`BattleField.cs:83`).
- `MainMenu.Confirm` и `EscapeClose` (поведение).
- `PC_Renderer.asset` (SSAO остаётся камере холста), `BattleLook.asset`.
- `source.png` (байты) и текстуры карты, кроме `_frame` и `_camp`.

## Decisions

1. **Своя камера → RenderTexture → `RawImage` в Stage.** Мир на камере холста не годится: камера перспективная, а `RectMask2D` Stage не обрезает мировые объекты. На 4:3 карта вылезла бы за letterbox. Кроме того, ADR 0006 отверг `ParticleSystem` на холсте камеры. RT в `RawImage` клипуется сценой и проходит постобработку холста, как меню (ADR 0006).
2. **Камера — объект сцены, а не код.** Её настройки URP видны и сверяются в `Boot.unity`. `MythicalWars.Game` не нужна ссылка на URP (asmdef не меняется), а `Camera.main` не трогается кодом.
3. **Свой рендерер вместо флагов камеры.** Глубину, копию кадра, тени и постобработку выключают флаги `UniversalAdditionalCameraData`, а SSAO — фича рендерера, и выключить её можно только другим рендерером.
4. **Слой `WorldMap`.** Явное разделение двух камер, не зависящее от FOV и позиции главной камеры. Решение о 3D-поле открыто (ADR 0004), и главная камера может поменяться.
5. **Формат RT без альфы.** Смешивание прозрачных спрайтов портит альфу RT, `RawImage` показал бы дыры. На Windows (ADR 0001) DX11+ гарантирует R11G11B10_FLOAT как цель рендера.
6. **Вписывание по ширине.** При обрезке по высоте ушли бы рамка (18 px) и часть медальона.
7. **Цветные текстуры — спрайты каталога `BattleArt`.** Маски, течение и шейдеры приходят полями `GameBootstrap`, как `_glowShader`: ссылка из сцены сохраняет их в сборке (ADR 0006).
8. **Время без масштаба** у мира, шейдера и частиц. Темп и пауза боя (ADR 0005) на карту не действуют.
9. **«Меньше движения»** — без частиц, корабля, птиц, колеса, моргания, мерцания и анимации шейдера; медальон переключает сразу (ADR 0006, «Последствия»).
10. **Логика без MonoBehaviour** (`WorldMapLocations`, `WorldMapLayout`, `MapDayNight`, `BattleExits`) покрыта EditMode-тестами.
11. **Подписи выхода:** «Выйти на карту» и «На карту» для тренировочного боя с карты, «Выйти в меню» и «В меню» — для вольного боя и продолженной партии.
12. **Полацк — оплот без боя** (ответ человека на вопрос о Правилах 18, 30.11.2026): `Stronghold` открывает коллекцию и колоды; вольный бой остаётся пунктом главного меню через прежний `DeckScreen`, поэтому `DeckScreen` и его выход в меню не меняются, а `BattleExit.Map` бывает только у Q010 из лагеря.

**Черновик ADR 0011** (камера карты) — `.design-cache/add-world-map/adr-0011-draft.md`; в `docs/adr/` его пишет `/feat-close`.

## Rejected

- **Мир перед `Camera.main`.** Перспектива, нет клипа Stage, частицы на холсте (ADR 0006).
- **Перенастройка `Camera.main`, как `FitCamera`.** Ломает холст боя и меню.
- **Весь мир на uGUI.** ≈26 `ParticleSystem` пришлось бы переписать.
- **Камера из кода.** Нужна ссылка asmdef на URP, а настройки скрыты в коде.
- **Только сдвиг мира без слоя.** Зависит от фрустума главной камеры.
- **Отдельный ScriptableObject для арта карты.** Третий способ ссылок рядом с `BattleArt` и полями `GameBootstrap`.
- **Сохранять «откуда начат бой» в `battle.json`.** Меняет формат (ADR 0007), а по решению 3 не нужно.
- **Своё окно подтверждения.** `MainMenu.Confirm` — единственное окно игры.
- **Полацк → выбор колод (вольный бой с карты).** Переназначает стартовый город Правил 18 под бой; человек выбрал «Полацк как Оплот».
- **Убрать вольный бой из игры.** Теряется бой своей колодой; человек оставил его пунктом меню.

## Risks

- Bloom, виньетка и цвет `BattleLook` меняют вид карты против эталона прототипа → сверка кадров в 9.6. Если огни засвечены — поправка яркости в шейдере карты, без смены профиля.
- Если B10G11R11 не поддерживается как цель рендера, карты не видно → `SystemInfo.IsFormatSupported` и `Debug.LogError` при показе; проверка в сборке (9.9).
- Шейдеры карты могут выпасть из сборки → ссылки из сцены, проверка в сборке.
- Кадр на 4K: RT ограничена 1920×1028 → замер 9.7.
- Перенос в `Art/` до нового правила импорта пережмёт маски → правило (2.1) идёт до переноса (2.2).
- QA в Play Mode перезапишет `battle.json` человека → копия папки игрока (1.4) и возврат (9.10).
