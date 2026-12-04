using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using MythicalWars.Engine.Saves;
using PrimeTween;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private TextAsset _cardData;
        [SerializeField] private BattleArt _art;
        [SerializeField] private Font _titleFont;
        [SerializeField] private Font _textFont;
        [SerializeField] private Font _fallbackFont;
        [SerializeField] private Shader _glowShader;
        [SerializeField] private Shader _dissolveShader;
        [SerializeField] private Shader _titleShader;
        [SerializeField] private Shader _mapShader;
        [SerializeField] private Shader _mapParticleShader;
        [SerializeField] private Texture2D _mapMask;
        [SerializeField] private Texture2D _mapFlow;
        [SerializeField] private Camera _mapCamera;
        [SerializeField] private SoundBank _sound;

        private CardData _data;
        private SaveStore _store;
        private int _shownProblems;
        private bool _lastMoveLost;
        private RectTransform _stage;
        private BattleScreen _battle;
        private Image _curtain;
        private bool _switching;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            PrimeTweenConfig.warnEndValueEqualsCurrent = false;
            PrimeTweenConfig.SetTweensCapacity(800);
            Fx.Use(_glowShader, _dissolveShader);
            EffectSprites.Warm();
            WorldMapWorld.Use(_mapShader, _mapParticleShader, _mapMask, _mapFlow);
            Sound.Use(_sound, transform);
            Ui.UseFonts(_titleFont, _textFont, _fallbackFont);
            Ui.UseTitleShader(_titleShader);
            _data = CardData.Parse(_cardData.text);
            _art.BindCards(_data);
            _store = new SaveStore(Application.persistentDataPath);
            GameSettings.Load(_store);
            UiClock.Create(gameObject);
            _stage = CreateStage();
            _curtain = CreateCurtain();
            OpenMenu();
        }

        private void ShowMenu()
        {
            Flush();
            StartCoroutine(Switch(OpenMenu));
        }

        // A failed write of the battle is told in the next menu.
        private void Flush()
        {
            if (!_store.FlushBattle())
                _lastMoveLost = true;
        }

        private void ShowMap()
        {
            Flush();
            StartCoroutine(Switch(OpenMap));
        }

        // The map asks before a new battle only while an unfinished one is saved.
        private void OpenMap()
        {
            Flush();
            var unfinished = _store.LoadBattle(_data) != null;
            WorldMapScreen.Show(_stage, _art, _mapCamera, unfinished, StartTraining, () => ShowCollection(ShowMap), ShowMenu);
        }

        private void ShowDecks()
        {
            StartCoroutine(Switch(() =>
                DeckScreen.Show(_stage, _art, _data, StartBattle, ShowMenu)));
        }

        // "Back" leads where the collection was opened from: the menu or the map.
        private void ShowCollection(Action onBack)
        {
            StartCoroutine(Switch(() =>
                CollectionScreen.Show(_stage, _art, _data, _store, onBack)));
        }

        private void StartBattle(DeckDefinition deck, DeckDefinition enemyDeck)
        {
            StartCoroutine(Switch(() => NewBattle(deck, enemyDeck, null, BattleExit.Menu)));
        }

        private void StartTraining()
        {
            var quest = Quest("Q010");
            StartCoroutine(Switch(() => NewBattle(quest.PlayerDeck, quest.EnemyDeck, quest.QuestId, BattleExit.Map)));
        }

        private void ContinueBattle(BattleSave save)
        {
            StartCoroutine(Switch(() => OpenBattle(save, BattleExit.Menu)));
        }

        private QuestDefinition Quest(string questId)
        {
            return _data.Quests.First(entry => entry.QuestId == questId);
        }

        // The saved battle is read again each time: the menu offers it while the file is there.
        private void OpenMenu()
        {
            Flush();
            var save = _store.LoadBattle(_data);
            var onContinue = save == null ? (Action)null : () => ContinueBattle(save);
            MainMenu.Show(_stage, _art, onContinue, ShowMap, ShowDecks, () => ShowCollection(ShowMenu), Quit, TakeNotice());
        }

        // Problems of reading and a lost write are shown once, in the next menu.
        private string TakeNotice()
        {
            var moved = new List<string>();
            var kept = new List<string>();
            var problems = _store.Problems;
            for (; _shownProblems < problems.Count; _shownProblems++)
            {
                var problem = problems[_shownProblems];
                var kinds = problem.MovedTo == null ? kept : moved;
                var kind = Path.GetFileName(problem.File) == "settings.json" ? "настройки"
                    : Path.GetFileName(problem.File) == "battle.json" ? "партия" : "колода";
                kind = CardLocalization.Label(kind);
                if (!kinds.Contains(kind))
                    kinds.Add(kind);
            }
            var lines = new List<string>();
            if (moved.Count > 0)
            {
                var files = string.Join(", ", moved);
                lines.Add(CardLocalization.Text($"Не удалось прочитать сохранения ({files}). Резервные файлы сохранены с расширением .bak.",
                    $"Не ўдалося прачытаць захаванні ({files}). Рэзервовыя файлы захаваныя з пашырэннем .bak.",
                    $"Nie udało się odczytać zapisów ({files}). Kopie zapisano z rozszerzeniem .bak.",
                    $"Could not read saves ({files}). Backups were saved with the .bak extension."));
            }
            if (kept.Count > 0)
            {
                var files = string.Join(", ", kept);
                lines.Add(CardLocalization.Text($"Не удалось прочитать сохранения ({files}). Файлы не изменятся до перезапуска.",
                    $"Не ўдалося прачытаць захаванні ({files}). Файлы не зменяцца да перазапуску.",
                    $"Nie udało się odczytać zapisów ({files}). Pliki nie zmienią się do ponownego uruchomienia.",
                    $"Could not read saves ({files}). The files will stay in place until restart."));
            }
            if (_lastMoveLost)
                lines.Add(CardLocalization.Label("Последний ход не удалось сохранить."));
            _lastMoveLost = false;
            return lines.Count == 0 ? null : string.Join("\n", lines);
        }

        private static string SelectionProfile(DeckDefinition deck)
        {
            return deck.DeckId switch
            {
                "D_FORGE" => BattleEngine.ForgeProfile,
                "D_VARGIN" => BattleEngine.VarginProfile,
                "D_PEASANTS" => BattleEngine.PeasantsProfile,
                "D_TRAINING_WARRIOR" => BattleEngine.TrainingProfile,
                "D_START_MILITIA" => BattleEngine.PakaciharoshakProfile,
                _ => BattleEngine.ApprovedProfile
            };
        }

        private void NewBattle(DeckDefinition deck, DeckDefinition enemyDeck, string questId, BattleExit exit)
        {
            var options = questId == null
                ? new BattleOptions
                {
                    TimeMode = TimeMode.Floor,
                    HeroProfiles = new[] { SelectionProfile(deck), SelectionProfile(enemyDeck) },
                    HeroNames = new[] { deck.HeroName, enemyDeck.HeroName }
                }
                : BattleOptions.ForQuest(Quest(questId));
            var save = new BattleSave(BattleEngine.Create(_data, deck, enemyDeck, options), deck, enemyDeck, questId);
            Commit(save);
            OpenBattle(save, exit);
        }

        // A new battle, "again" and "continue" all open a save. Where the battle leads is known only in this session:
        // the training from the map goes back to it, "again" keeps the way of its battle.
        private void OpenBattle(BattleSave save, BattleExit exit)
        {
            string notice = null;
            if (save.QuestId != null)
            {
                var quest = Quest(save.QuestId);
                var heading = $"{quest.QuestId} · {quest.Hour:00}:00";
                notice = CardLocalization.Text(
                    $"Тестовый сценарий {heading}: без таймера, сил героя и наград кампании.",
                    $"Тэставы сцэнарый {heading}: без таймера, сіл героя і ўзнагарод кампаніі.",
                    $"Scenariusz testowy {heading}: bez limitu czasu, mocy bohatera i nagród kampanii.",
                    $"Test scenario {heading}: no timer, hero powers, or campaign rewards.")
                    + "\n" + CardLocalization.Text("Соперник: ", "Супернік: ", "Przeciwnik: ", "Opponent: ") + quest.EnemyHeroName;
            }
            // The battle is left for a new one: a failed write of it does not matter any more.
            Action again = () =>
            {
                _store.FlushBattle();
                StartCoroutine(Switch(() => NewBattle(save.PlayerDeck, save.EnemyDeck, save.QuestId, exit)));
            };
            _battle = _stage.gameObject.AddComponent<BattleScreen>();
            _battle.Show(save.Engine, _art, again, exit == BattleExit.Map ? ShowMap : ShowMenu, notice, () => Commit(save), exit);
        }

        // The state is taken at once and written in the background; a finished battle is not continued.
        // False tells the screen that an earlier write failed.
        private bool Commit(BattleSave save)
        {
            _store.SaveBattleLater(save);
            // The finished state is written first: if the delete fails, the next load finds it finished and deletes it.
            if (save.Engine.State.Phase == BattlePhase.Ended)
                _store.DeleteBattle();
            return !_store.BattleWriteFailed;
        }

        // The last state of the battle reaches the disk before the game closes.
        private void OnApplicationQuit()
        {
            _store?.FlushBattle();
        }

        private void OnDestroy()
        {
            _store?.FlushBattle();
        }

        // The old screen goes behind the curtain, the new one appears from behind it.
        private IEnumerator Switch(Action open)
        {
            if (_switching)
                yield break;
            _switching = true;
            _curtain.raycastTarget = true;
            yield return Draw(1, .2f);
            ClearStage();
            yield return null;
            try
            {
                open();
            }
            catch (Exception error)
            {
                // A screen that failed to open must not leave the curtain closed: the menu is shown instead.
                Debug.LogException(error);
                ClearStage();
                try
                {
                    OpenMenu();
                }
                catch (Exception menuError)
                {
                    Debug.LogException(menuError);
                }
            }
            _curtain.raycastTarget = false;
            _switching = false;
            yield return Draw(0, .35f);
        }

        private IEnumerator Draw(float alpha, float duration)
        {
            var start = _curtain.color.a;
            for (var time = 0f; time < duration && (!_switching || alpha > 0); time += Time.unscaledDeltaTime)
            {
                _curtain.color = new Color(0, 0, 0, Mathf.Lerp(start, alpha, time / duration));
                yield return null;
            }
            if (!_switching || alpha > 0)
                _curtain.color = new Color(0, 0, 0, alpha);
        }

        private void ClearStage()
        {
            if (_battle != null)
                DestroyImmediate(_battle);
            // Stopped before the pause is lifted: a held battle sound must not sound again for a moment.
            Sound.Stop(SoundChannel.Battle);
            GameSettings.Paused = false;
            Tween.StopAll();
            Ui.Clear(_stage);
        }

        private Image CreateCurtain()
        {
            var curtain = new GameObject("Curtain", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            curtain.transform.SetParent(_stage.parent, false);
            curtain.rectTransform.anchorMin = Vector2.zero;
            curtain.rectTransform.anchorMax = Vector2.one;
            curtain.rectTransform.sizeDelta = Vector2.zero;
            curtain.color = Color.clear;
            curtain.raycastTarget = false;
            return curtain;
        }

        private static RectTransform CreateStage()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            // The camera of the scene draws the canvas: its post-processing spreads the light of the effects.
            var view = canvas.GetComponent<Canvas>();
            view.renderMode = RenderMode.ScreenSpaceCamera;
            view.worldCamera = Camera.main;
            view.planeDistance = 10;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Ui.Width, Ui.Height);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var stage = (RectTransform)new GameObject("Stage", typeof(RectTransform), typeof(RectMask2D)).transform;
            stage.SetParent(canvas.transform, false);
            stage.sizeDelta = new Vector2(Ui.Width, Ui.Height);
            return stage;
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
