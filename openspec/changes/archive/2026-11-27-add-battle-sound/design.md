# Design

## Contract

То, что ревьюер сверяет с кодом. Меняется только через повторный `/feat-brief`, затем снова `/feat-run`.

**ADR:** 0001 (сборки), 0002 (LINQ to JSON в сохранениях), 0004 (uGUI из кода), 0005 (показ шагами, темп и пауза через `Time.timeScale`). Новый ADR 0009 «Звук Unity» пишет `/feat-close` по Decisions.

**Звуки** (группа = файлы `Sound/<Группа>-<n>.ogg`, n с 1; источник — `<набор>:Audio/<файл>`; канал U — интерфейс, B — бой):
| Sfx | Когда | Группа ← источник | Канал | Громк. | Высота | Интервал, с |
|---|---|---|---|---|---|---|
| Hover | наведение на доступную кнопку | Hover-1 ← interface `tick_001` | U | .35 | 1 | .06 |
| Click | нажатие кнопки | Click-1 ← interface `click_003` | U | .6 | 1 | .05 |
| Denied | подсказка-отказ | Denied-1 ← interface `error_004` | U | .6 | 1 | .2 |
| Open | окно замены, выбора, паузы | Open-1 ← interface `open_001` | U | .6 | 1 | .1 |
| CardPlay | `CardPlayed`, начало | CardPlay-1,2 ← casino `card-place-1`, `card-place-3` | B | .9 | 1 | .05 |
| CardDraw | `Draw`, начало (и у бота) | CardDraw-1,2 ← casino `card-slide-1`, `card-slide-5` | B | .7 | 1 | .05 |
| CardBurn | `Discard`, растворение | CardBurn-1 ← casino `card-shove-2` | B | .8 | 1 | .05 |
| Spell | заклинание растворяется (`CardPlayed`, тип Spell) | Spell-1 ← interface `maximize_003` | B | .8 | 1 | .05 |
| Weapon | оружие долетело до слота | Weapon-1 ← rpg `drawKnife1` | B | .9 | 1 | .05 |
| HeroPower | `HeroPower`, начало | HeroPower-1 ← impact `impactBell_heavy_003` | B | .7 | 1 | .1 |
| Attack | `Attack`, есть цель (и при «меньше движения») | Attack-1 ← rpg `knifeSlice` | B | .8 | 1 | .05 |
| Summon | `Summon`, `view.Appear()` | Summon-1 ← impact `impactWood_heavy_000` | B | .9 | 1 | .05 |
| HitLight | урон момента, наибольший ≤ 2 | HitLight-1,2 ← impact `impactPunch_medium_000`, `_002` | B | .8 | 1 | .05 |
| HitHeavy | наибольший 3–5 | HitHeavy-1 ← impact `impactPunch_heavy_001` | B | 1 | 1 | .05 |
| HitCrushing | наибольший ≥ 6; каждый `Blast` гибели героя | HitCrushing-1 ← impact `impactPlate_heavy_000` | B | 1 | 1 | .05 |
| Death | `Death`, есть убранный вид | Death-1 ← impact `impactSoft_heavy_001` | B | .9 | 1 | .05 |
| Heal | в моменте есть `Heal` | Heal-1 ← interface `glass_001` | B | .7 | 1 | .09 |
| Buff | в моменте есть `Buff` | Buff-1 ← interface `pluck_001` | B | .7 | 1 | .09 |
| Rebirth | `Rebirth`, `Appear` | Heal | B | .8 | .85 | .1 |
| TurnMine | `Turn`, Owner 0 | Turn-1 ← rpg `bookFlip1` | B | .8 | 1 | .2 |
| TurnEnemy | `Turn`, Owner 1 | Turn | B | .8 | .88 | .2 |
| Dawn | `Clock`, ночь → день | DayNight-1 ← impact `impactBell_heavy_002` | B | .7 | 1 | .5 |
| Dusk | `Clock`, день → ночь | DayNight | B | .7 | .8 | .5 |
| Victory | окно итога, победа | Victory-1 ← rpg `handleCoins` | B | 1 | 1 | 1 |
| Defeat | окно итога, поражение или ничья | Defeat-1 ← impact `impactBell_heavy_000` | B | 1 | 1 | 1 |

25 файлов, 22 группы (25 `Sfx`, три берут чужую группу: Rebirth — Heal, TurnEnemy — Turn, Dusk — DayNight). Наборы: `kenney_casino-audio.zip`, `kenney_rpg-audio.zip`, `kenney_impact-sounds.zip`, `kenney_interface-sounds.zip`. `Fatigue` и тихий `Clock` — без звука (урон усталости — свой шаг `Damage`). Один удар на момент: `Impact` играет `Hit(strongest)` один раз на группу, `Heal`/`Buff` — по разу.

**Ассеты.** `unity/Assets/MythicalWars/Sound/`: 25 `.ogg`, `Kenney-Casino-Audio-License.txt`, `Kenney-RPG-Audio-License.txt`, `Kenney-Impact-Sounds-License.txt`, `Kenney-Interface-Sounds-License.txt` (байт в байт `License.txt` наборов), `Sources.txt` (строка `<файл> ← <архив>:<путь>`), `SoundBank.asset`; все с `.meta`.
- `tools/export_unity_sounds.py <папка с архивами>` (`py -3 -I`, только stdlib): таблица выше в коде; читает из zip только перечисленные пути, без распаковки на диск; пишет файлы, `.meta` не трогает; проверяет Ogg Vorbis и длительность ≤ 2 с (по заголовкам), печатает «файл, Гц, каналы, с, байт»; лишние `.ogg` в `Sound/` — список и код 1, ничего не удаляет; нет архива или пути — код 1.
- `Game/Editor/SoundImport.cs` — `AssetPostprocessor`, `GetVersion` 3, `OnPreprocessAudio` для `Assets/MythicalWars/Sound/`: `forceToMono` с нормализацией (умолчание Unity: у 24 клипов пик и так 0,74–1,0, а `drawKnife1` в наборе почти беззвучен — пик 0,044), `loadInBackground = false`, `ambisonic = false`; по умолчанию `loadType DecompressOnLoad`, `compressionFormat Vorbis`, `quality .6`, `sampleRateSetting PreserveSampleRate`, `preloadAudioData true`. Меню `Mythical Wars/Rebuild sound` → `Sound/SoundBank.asset`: группы по имени до последнего `-`, клипы по n по возрастанию.

**API и типы** (`MythicalWars.Game`):
```csharp
public sealed class SoundBank : ScriptableObject            // как BattleArt
{
    public IEnumerable<string> Groups { get; }
    public IReadOnlyList<AudioClip> Clips(string group);     // нет — пустой список
    public void SetEntries(IEnumerable<KeyValuePair<string, AudioClip[]>> groups);
    [Serializable] private struct Entry { public string Name; public AudioClip[] Clips; }
}
internal enum Sfx { Hover, Click, Denied, Open, CardPlay, CardDraw, CardBurn, Spell, Weapon, HeroPower, Attack, Summon,
    HitLight, HitHeavy, HitCrushing, Death, Heal, Buff, Rebirth, TurnMine, TurnEnemy, Dawn, Dusk, Victory, Defeat }
internal enum SoundChannel { Ui, Battle }
internal readonly struct SoundCue { public readonly string Group; public readonly SoundChannel Channel; public readonly float Volume, Pitch, MinInterval; }
internal static class SoundCues                               // таблица выше
{
    public static readonly int[] VolumeSteps = { 100, 70, 40, 0 };
    public static SoundCue Of(Sfx sfx);
    public static Sfx Hit(int strongest);                     // ≤2 Light, 3–5 Heavy, ≥6 Crushing
    public static int NextVolume(int volume);                 // первая ступень ниже текущей; после 0 — 100
    public static string VolumeLabel(int volume);             // «Звук: 70%», 0 — «Звук: выкл»
}
internal struct VoiceState { public bool Busy; public string Group; public float Started; }
internal sealed class SoundThrottle                           // без UnityEngine-состояния, время — аргумент
{
    public const int SameGroupLimit = 3;
    public bool Allow(Sfx sfx, float now);                    // false, если с прошлого запуска sfx < MinInterval
    public static int Pick(IReadOnlyList<VoiceState> voices, string group); // ≥3 занятых своей группы — старейший из них; иначе первый свободный; иначе старейший
}
internal static class Sound
{
    public const int BattleVoices = 10, UiVoices = 4;
    public static void Use(SoundBank bank, Transform host);   // объект «Sound» с 14 AudioSource: 2D, без playOnAwake; Ui — ignoreListenerPause
    public static bool Play(Sfx sfx);                         // нет банка/клипа или отказ Throttle → false, без исключений
    public static void Stop(SoundChannel channel);
    public static int Played(Sfx sfx); public static int Throttled(Sfx sfx); public static void ResetCounts();
}
```
- `Play`: время — `Time.unscaledTime`; вариант — `UnityEngine.Random`, не тот же, что прошлый у группы (если вариантов > 1); высота канала B — `Pitch × Random.Range(.96, 1.04)`, канала U — `Pitch`; `source.clip` + `Play()`.
- `GameSettings`: `int Volume` (сеттер пишет `settings.json` как `Fast`); `Apply`: `Time.timeScale` как было, `AudioListener.pause = Paused`, `AudioListener.volume = Volume / 100f`.
- `BattleField.Refuse(string reason)` = `Toast` + `Denied`; отказы `BattleScreen` (`status.Reason`, `AttackProblem` ×2, `power.Reason`, «Недопустимая цель», `result.Reason`) — через `Refuse`; отказ движка в окне выбора (`BattleDialogs.Choose`, красная строка причины) — тоже `Denied`; прочие подсказки — `Toast` без звука. Кнопка «Конец хода» звучит как остальные кнопки (`Hover` у доступной, `Click`). `ClearStage`: сначала `Sound.Stop(Battle)`, потом снятие паузы. `Sound.Play`: нет клипа (пустая ссылка в банке) → false, счётчики не растут.
- `ButtonMotion`: `OnPointerEnter` при `interactable` → `Hover`; `Bind` добавляет `onClick` → `Click`. `BattleDialogs.Mulligan`, `Choose`, `PauseMenu.Open` → `Open`; `BattleDialogs.Result` → `Victory` (Player) или `Defeat`; `BattleScreen.Blast` → `HitCrushing`; шаги — по таблице в `BattlePlayback`.
- `GameBootstrap`: поле `[SerializeField] SoundBank _sound`; `Awake` — `Sound.Use(_sound, transform)` после `Fx.Use`, до меню; `ClearStage` — `Sound.Stop(SoundChannel.Battle)`.

**Раскладка.** `SettingsPanel`: третий переключатель `SoundCues.VolumeLabel(GameSettings.Volume)` на y + 232, `Height = 356`. Меню: «Назад» на `520 + Height` (876). Пауза: окно y 80 высотой 920, «Пауза» y 106, линия 222, «Продолжить» 260, настройки 390, «Начать заново» 750, «Выйти в меню» 866.

**Данные и сохранения.** `settings.json`: `{"format":"mythical-wars-settings","version":2,"fast":false,"reducedMotion":false,"volume":70}`.
- `SettingsData.Volume` (`int`, умолчание 100). `SaveStore`: константа версии настроек 2 (у партии и колод — прежняя 1); чтение: версия 1 — поля `format, version, fast, reducedMotion` (громкость 100), версия 2 — плюс обязательный `volume` (целое 0…100); иное (версия 3, `volume` в версии 1, `volume` 101 или не целое) — ошибка → `.bak`, умолчания, как в контракте add-unity-saves. Запись — всегда версия 2; загрузка файл не переписывает. `SaveSettings` с `Volume` вне 0…100 — `ArgumentOutOfRangeException`.

**Сборки и сцены.**
- Новая `Tests/Game/MythicalWars.Game.Tests.asmdef` (Editor; `MythicalWars.Game`, `MythicalWars.Engine`, TestRunner, `nunit.framework.dll`; `UNITY_INCLUDE_TESTS`); `Game/AssemblyInfo.cs` — `InternalsVisibleTo("MythicalWars.Game.Tests")`.
- `Boot.unity`: у `GameBootstrap` новое поле `_sound` → `Sound/SoundBank.asset`; больше в сцене ничего (`AudioListener` камеры уже есть). Префабов нет.

**Удаляется.** нет.

**Не трогать.** Движок, `randomState`, тайминги `Motion`, порядок и длительность показа, `AudioManager.asset`, веб.

## Decisions

1. **Каталог как у артов** — `ScriptableObject` + импортёр + меню: один путь загрузки, без Addressables и `Resources`.
2. **Звук — побочный вызов в показе**, не новые шаги и не ожидания: показ и исход не меняются, ввод блокируется как раньше.
3. **Один удар на момент по наибольшему урону** + интервал и лимит голосов — против треска массового урона и быстрого темпа.
4. **Пауза через `AudioListener.pause`**, кнопки — `ignoreListenerPause`; темп не сдвигает высоту (быстрый темп ускоряет только показ).
5. **Громкость ступенями в `AudioListener.volume`** — один переключатель как соседние, без микшера.
6. **Версия 2 настроек с чтением версии 1** — громкость не теряет уже записанные темп и движение.
7. **Моно, Vorbis, распаковка при загрузке** — клипы короткие (≤ 1,5 с), без задержки старта; ~1,5 МБ в памяти.

## Rejected

- **`AudioMixer`** — нужен при музыке и раздельных громкостях; сейчас лишний ассет.
- **Ползунок громкости** — новый элемент uGUI ради одной настройки.
- **Звук на каждый шаг урона** — треск при массовом уроне.
- **Сдвиг высоты в быстром темпе** — «мультяшный» звук.
- **Поле `volume` в версии 1** — нарушает правило «лишнее поле — ошибка» и откладывает файл у старой сборки молча.
- **Распаковка архивов скриптом на диск** — архивы недоверенные; чтение отдельных путей в памяти.

## Risks

- [Подбор файлов не на слух] → приёмка человеком на `/feat-review`; замена — правка таблицы (повторный бриф).
- [Уровни наборов разные] → тест пишет пик и RMS каждого клипа; громкости таблицы правятся вместе с файлами.
- [Сборка add-unity-saves откроет файл версии 2] → отложит его в `.bak` и возьмёт умолчания; только при откате сборки, записано в ADR.
- [Новая тестовая сборка без `recompile`] → задача начинается с `recompile` в Editor.
