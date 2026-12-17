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
using UnityEngine.SceneManagement;

namespace MythicalWars.Game
{
    public sealed partial class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private TextAsset _cardData;
        [SerializeField] private BattleArt _art;
        [SerializeField] private Font _titleFont;
        [SerializeField] private Font _textFont;
        [SerializeField] private Font _fallbackFont;
        [SerializeField] private Shader _glowShader;
        [SerializeField] private Shader _dissolveShader;
        [SerializeField] private SoundBank _sound;
        [SerializeField] private WarriorIntro _warriorIntro = new WarriorIntro();

        private CardData _data;
        private SaveStore _store;
        private int _shownProblems;
        private bool _lastMoveLost;
        private RectTransform _stage;
        private BattleScreen _battle;
        private Image _curtain;
        private bool _switching;
        private Coroutine _introRoutine;

        private BelchitsyRoadPrototype _banditRoad;

        private void Awake()
        {
            _banditRoad = BelchitsyRoadPrototype.PendingBanditRoad;
            if (_banditRoad == null)
                Initialize();
        }

        private void Start()
        {
            if (_banditRoad == null) return;
            // Start runs after the additive scene is loaded, so its Canvas and EventSystem
            // are created in the battle scene and unloaded together on return.
            SceneManager.SetActiveScene(gameObject.scene);
            Initialize();
        }

        private void Initialize()
        {
            Application.targetFrameRate = 60;
            PrimeTweenConfig.warnEndValueEqualsCurrent = false;
            PrimeTweenConfig.SetTweensCapacity(800);
            Fx.Use(_glowShader, _dissolveShader);
            Sound.Use(_sound, transform);
            Ui.UseFonts(_titleFont, _textFont, _fallbackFont);
            Ui.FrameSprite = _art["Board/frame"];
            _data = CardData.Parse(_cardData.text);
            _art.BindCards(_data);
            _store = new SaveStore(Application.persistentDataPath);
            GameSettings.Load(_store);
            _stage = CreateStage();
            _curtain = CreateCurtain();
            if (_banditRoad != null)
                OpenRoadBanditBattle();
            else
                OpenMenu();
        }

        private void OpenRoadBanditBattle()
        {
            var player = _data.Decks.FirstOrDefault(d => d.DeckId == "D_YAROMIR_START");
            var enemy = _data.Decks.FirstOrDefault(d => d.DeckId == "D_BANDITS_START" && d.QuestId == "Q015");
            if (player == null || enemy == null || !DeckRules.Check(enemy, _data).Ok)
            {
                LeaveRoadBanditBattle(false, true);
                return;
            }
            var options = new BattleOptions
            {
                TimeMode = TimeMode.Floor,
                HeroProfiles = new[] { SelectionProfile(player), SelectionProfile(enemy) },
                HeroNames = new[] { player.HeroName, enemy.HeroName }
            };
            var engine = BattleEngine.Create(_data, player, enemy, options);
            Sound.PlayMusic(true, restart: true);
            _battle = _stage.gameObject.AddComponent<BattleScreen>();
            _battle.Show(engine, _art, () => StartCoroutine(Switch(OpenRoadBanditBattle)),
                () => LeaveRoadBanditBattle(false), onResult: winner =>
                {
                    bool won = winner == BattleWinner.Player;
                    var title = won ? CardLocalization.Text("Вы победили", "Вы перамаглі", "Zwycięstwo", "You won")
                        : winner == BattleWinner.Draw ? CardLocalization.Text("Ничья", "Нічыя", "Remis", "Draw")
                        : CardLocalization.Text("Поражение", "Паражэнне", "Porażka", "Defeat");
                    var back = CardLocalization.Text("На дорогу", "На дарогу", "Na drogę", "Back to the road");
                    BattleDialogs.CampaignResult(_stage, _art, title, "Q015 · " + CardLocalization.Label("Шиш"),
                        won, back, () => LeaveRoadBanditBattle(won));
                });
        }

        private bool _leavingBanditBattle;

        private void LeaveRoadBanditBattle(bool won, bool failed = false)
        {
            if (_leavingBanditBattle || _banditRoad == null) return;
            _leavingBanditBattle = true;
            var battleScene = gameObject.scene;
            var road = _banditRoad;
            GameSettings.Paused = false;
            Sound.Stop(SoundChannel.Battle);
            SceneManager.SetActiveScene(road.gameObject.scene);
            SceneManager.UnloadSceneAsync(battleScene).completed += _ => {
                if (road != null) road.ResumeFromBandits(won, failed);
            };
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

        private void ShowDecks()
        {
            StartCoroutine(Switch(() =>
                DeckScreen.Show(_stage, _art, _data, StartBattle, ShowMenu)));
        }

        private void ShowCollection()
        {
            StartCoroutine(Switch(() =>
                CollectionScreen.Show(_stage, _art, _data, _store, ShowMenu)));
        }

        private void StartBattle(DeckDefinition deck, DeckDefinition enemyDeck)
        {
            StartCoroutine(Switch(() => NewBattle(deck, enemyDeck, null)));
        }

        private void ShowStory() => OpenStorySelection();

        private void OpenStorySelection(Action exitToMenu = null)
        {
            StoryScreen.Show(_stage, _art, HamletRouteProgress.HasSave, OpenRouteFromStories,
                () => StartCoroutine(ResumeWorldRoute()), ResetCampaign, exitToMenu);
            bool ResetCampaign()
            {
                if (_switching || _routeBusy)
                    return false;
                if (File.Exists(RouteCampFile) && !CampaignRun.Reset(RouteCampFile))
                    return false;
                HamletRouteProgress.ClearSave();
                OpenCampaign(() => OpenStorySelection(ShowMenu));
                return true;
            }
        }

        private IEnumerator ResumeWorldRoute()
        {
            if (_switching || _routeBusy)
                yield break;
            _switching = true;
            yield return IntroCurtain(1, .2f);
            ClearStage();
            yield return LoadRoute(true, true);
        }

        private void StartWarriorIntro(string storyId)
        {
            if (_switching || storyId != "Warrior")
                return;
            _introRoutine = StartCoroutine(RunWarriorIntro(storyId));
        }

        private IEnumerator RunWarriorIntro(string storyId)
        {
            _switching = true;
            _warriorIntro.EnableInput();
            yield return IntroCurtain(1, _warriorIntro.FadeOut);
            ClearStage();

            WarriorIntro.Assets assets = null;
            Exception failure = null;
            yield return _warriorIntro.Load(result => assets = result, error => failure = error);
            if (failure != null)
            {
                _warriorIntro.DisableInput();
                yield return IntroError(failure, () => StartWarriorIntro(storyId));
                yield break;
            }

            var intro = Ui.Rect("SC03", _stage, 0, 0, Ui.Width, Ui.Height);
            EscapeClose.Add(intro.gameObject, () =>
            {
                if (_introRoutine != null)
                    StopCoroutine(_introRoutine);
                _introRoutine = null;
                _warriorIntro.DisableInput();
                _switching = false;
                OpenCampaign(() => OpenStorySelection(ShowMenu));
            });
            yield return _warriorIntro.Play(intro, assets, IntroCurtain);
            _warriorIntro.DisableInput();
            ClearStage();
            yield return LoadRoute(false, true);
        }

        private IEnumerator IntroError(Exception error, Action retry)
        {
            Debug.LogException(error);
            var view = Ui.Panel("CampaignIntroError", _stage, null, Color.black, 0, 0, Ui.Width, Ui.Height, true);
            Ui.Text("Error", view.transform, CardLocalization.Text(
                "Не удалось открыть кампанию.", "Не ўдалося адкрыць кампанію.",
                "Nie udało się otworzyć kampanii.", "Could not open the campaign."), 44, 315, 380, 1290, 105);
            Ui.Button("Retry", view.transform, _art["Board/panel"], Ui.Chosen,
                CardLocalization.Text("Повторить", "Паўтарыць", "Spróbuj ponownie", "Retry"),
                32, 500, 568, 432, 88, retry);
            Ui.Button("Menu", view.transform, _art["Board/panel"], Ui.Dark,
                CardLocalization.Text("В меню", "У меню", "Do menu", "Back to menu"),
                32, 988, 568, 432, 88, ShowMenu);
            yield return IntroCurtain(0, _warriorIntro.FadeIn, keepInputBlocked: true);
            _curtain.raycastTarget = false;
            _switching = false;
            _introRoutine = null;
        }

        private IEnumerator IntroCurtain(float alpha, float seconds) => IntroCurtain(alpha, seconds, false);

        private IEnumerator IntroCurtain(float alpha, float seconds, bool keepInputBlocked)
        {
            _curtain.raycastTarget = true;
            yield return Draw(alpha, seconds, uninterrupted: true);
            _curtain.raycastTarget = alpha > 0 || keepInputBlocked;
        }


        private void OpenCampaign(Action next) => StartCoroutine(Switch(next));

        private void StartTraining()
        {
            var quest = Quest("Q010");
            StartCoroutine(Switch(() => NewBattle(quest.PlayerDeck, quest.EnemyDeck, quest.QuestId)));
        }

        private void ContinueBattle(BattleSave save)
        {
            StartCoroutine(Switch(() => OpenBattle(save)));
        }

        private QuestDefinition Quest(string questId)
        {
            return _data.Quests.First(entry => entry.QuestId == questId);
        }

        // The saved battle is read again each time: the menu offers it while the file is there.
        private void OpenMenu()
        {
            Sound.PlayMusic(false);
            Flush();
            var save = _store.LoadBattle(_data);
            var onContinue = save == null ? (Action)null : () => ContinueBattle(save);
            MainMenu.Show(_stage, _art, onContinue, ShowDecks, StartTraining, ShowCollection, ShowStory, Quit, TakeNotice());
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

        internal const string TriznaDeckId = "sample-necro";

        internal static string SelectionHeroName(DeckDefinition deck) =>
            deck.DeckId == TriznaDeckId ? HeroArt.TriznaHeroName : deck.HeroName;

        internal static string SelectionProfile(DeckDefinition deck)
        {
            return deck.DeckId switch
            {
                "D_BANDITS_START" => BattleEngine.ShishProfile,
                "D_YAROMIR_START" => BattleEngine.YaromirStarterProfile,
                "D_YAROMIR_TEST" => BattleEngine.YaromirProfile,
                "D_MILL" => BattleEngine.MeneskProfile,
                "D_FORGE" => BattleEngine.ForgeProfile,
                "D_VARGIN" => BattleEngine.VarginProfile,
                "D_PEASANTS" => BattleEngine.PeasantsProfile,
                "D_TRAINING_WARRIOR" => BattleEngine.TrainingProfile,
                "D_START_MILITIA" => BattleEngine.PakaciharoshakProfile,
                _ => BattleEngine.ApprovedProfile
            };
        }

        private void NewBattle(DeckDefinition deck, DeckDefinition enemyDeck, string questId)
        {
            var options = questId == null
                ? new BattleOptions
                {
                    TimeMode = TimeMode.Floor,
                    HeroProfiles = new[] { SelectionProfile(deck), SelectionProfile(enemyDeck) },
                    HeroNames = new[] { SelectionHeroName(deck), SelectionHeroName(enemyDeck) }
                }
                : BattleOptions.ForQuest(Quest(questId));
            var save = new BattleSave(BattleEngine.Create(_data, deck, enemyDeck, options), deck, enemyDeck, questId);
            Commit(save);
            OpenBattle(save);
        }

        // A new battle, "again" and "continue" all open a save.
        private void OpenBattle(BattleSave save)
        {
            Sound.PlayMusic(true, restart: true);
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
                StartCoroutine(Switch(() => NewBattle(save.PlayerDeck, save.EnemyDeck, save.QuestId)));
            };
            _battle = _stage.gameObject.AddComponent<BattleScreen>();
            _battle.Show(save.Engine, _art, again, ShowMenu, notice, () => Commit(save),
                onChooseDecks: save.QuestId == null ? ShowDecks : null);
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
            _warriorIntro.DisableInput();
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

        private IEnumerator Draw(float alpha, float duration, bool uninterrupted = false)
        {
            var start = _curtain.color.a;
            for (var time = 0f; time < duration && (uninterrupted || !_switching || alpha > 0); time += Time.unscaledDeltaTime)
            {
                if (uninterrupted && _introRoutine != null && _warriorIntro.ConsumePress())
                    time = Mathf.Max(time, duration - .12f);
                _curtain.color = new Color(0, 0, 0, Mathf.Lerp(start, alpha, time / duration));
                yield return null;
            }
            if (uninterrupted || !_switching || alpha > 0)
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
