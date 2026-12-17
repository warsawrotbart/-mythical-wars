using System;
using System.Collections;
using System.Linq;
using System.IO;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    public sealed partial class GameBootstrap
    {
        internal const string RouteScenePath = "Assets/MythicalWars/Scenes/Belchitsy_Prototype.unity";
        private string RouteCampFile => Path.Combine(Application.persistentDataPath, "campaign-route-camp.json");
        private HamletPrototype _routeMap;
        private HamletRouteProgress _routeProgress;
        private Scene _routeScene;
        private Camera _routeBootCamera;
        private bool _routeBusy;
        private string _routeEncounter;

        private void OpenRouteFromStories(string id)
        {
            if (id == "Warrior" && !_switching && !_routeBusy)
                _introRoutine = StartCoroutine(RunWarriorIntro(id));
        }

        private IEnumerator LoadRoute(bool resume, bool fadeIn, bool persist = true)
        {
            if (_routeBusy) yield break;
            _routeBusy = true;
            _routeBootCamera = _stage.GetComponentInParent<Canvas>().worldCamera;
            var loading = SceneManager.LoadSceneAsync(RouteScenePath, LoadSceneMode.Additive);
            if (loading != null) yield return loading;
            _routeScene = SceneManager.GetSceneByPath(RouteScenePath);
            _routeMap = _routeScene.IsValid() && _routeScene.isLoaded ? _routeScene.GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<HamletPrototype>(true)).FirstOrDefault() : null;
            if (!_routeMap || !_routeMap.HasStoryRoute)
            {
                if (_routeScene.IsValid() && _routeScene.isLoaded) yield return SceneManager.UnloadSceneAsync(_routeScene);
                _routeMap = null; _routeBusy = _switching = false;
                _introRoutine = null;
                _curtain.color = new Color(_curtain.color.r, _curtain.color.g, _curtain.color.b, 0);
                _curtain.raycastTarget = false;
                OpenStorySelection(ShowMenu);
                yield break;
            }
            _routeProgress = new HamletRouteProgress(persist, resume);
            _routeProgress.Save();
            _routeMap.ConfigureRoute(_routeProgress, RenderRouteHud);
            SetRouteView(true);
            RenderRouteHud();
            if (fadeIn) yield return IntroCurtain(0, _warriorIntro.FadeIn, keepInputBlocked: true);
            _curtain.raycastTarget = false;
            _switching = _routeBusy = false;
            _introRoutine = null;
        }

        private void SetRouteView(bool map)
        {
            var canvas = _stage.GetComponentInParent<Canvas>();
            if (_routeBootCamera) _routeBootCamera.enabled = !map;
            if (_routeMap)
            {
                _routeMap.enabled = map;
                _routeMap.GetComponent<Camera>().enabled = map;
                canvas.worldCamera = map ? _routeMap.GetComponent<Camera>() : _routeBootCamera;
            }
            else canvas.worldCamera = _routeBootCamera;
        }

        private string RoadText(string russian, string belarusian, string polish, string english) =>
            CardLocalization.Text(russian, belarusian, polish, english);

        private void RenderRouteHud()
        {
            if (!_routeMap || !_routeMap.HasStoryRoute) return;
            var existing = _stage.Find("CampaignRouteHUD");
            if (existing) { existing.gameObject.SetActive(false); Destroy(existing.gameObject); }
            var hud = Ui.Rect("CampaignRouteHUD", _stage, 0, 0, Ui.Width, Ui.Height);
            Ui.Panel("Legend", hud, _art["Board/panel"], Ui.Dark, 46, 40, 750, 128, true);
            Ui.Text("Title", hud, RoadText("Путь Яромира", "Шлях Яраміра", "Droga Jaromira", "Jaromir’s journey"), 33, 72, 54, 700, 47);
            string hint = !_routeProgress.Has("Q000")
                ? RoadText("Дойти до Полоцка", "Дайсці да Полацка", "Dotrzyj do Połocka", "Reach Polotsk")
                : !_routeProgress.Allows("Q005,Q010")
                    ? RoadText("Проверить ополчение и пройти тренировку", "Праверыць апалчэнне і прайсці трэніроўку", "Sprawdź milicję i ukończ trening", "Check the militia and finish training")
                    : RoadText("Сюжетная дорога открыта", "Сюжэтная дарога адкрыта", "Droga fabularna otwarta", "The story route is open");
            var point = _routeMap.NearRoutePoint();
            if (point != null && !_routeProgress.Has(point.name.Split(' ')[0]))
                hint = point.name.Substring(point.name.IndexOf(" · ", StringComparison.Ordinal) + 3);
            Ui.Text("Goal", hud, hint, 23, 72, 109, 700, 42);
            Ui.Button("Back", hud, _art["Board/panel"], Ui.Dark,
                RoadText("К историям", "Да гісторый", "Do historii", "Back to stories"), 25, 1435, 54, 435, 80, LeaveRoute);
            EscapeClose.Add(hud.gameObject, LeaveRoute);
            if (point == null) return;
            var id = point.name.Split(' ')[0];
            if (_routeProgress.Has(id)) return;
            if (id == "CAMP" || id == "Q040" || id == "MERCHANT")
            {
                Ui.Button("Interact", hud, _art["Board/panel"], Ui.Chosen,
                    id == "CAMP" ? RoadText("Устроить привал", "Зладзіць прывал", "Zrób postój", "Make camp") :
                        RoadText("Поговорить", "Пагаварыць", "Porozmawiaj", "Talk"), 30, 715, 932, 490, 85,
                    () => CompleteRoadEvent(id));
            }
            else if (RoadEnemy(id) != null)
                Ui.Button("Interact", hud, _art["Board/panel"], Ui.Chosen,
                    RoadText("Начать бой", "Пачаць бой", "Rozpocznij walkę", "Start battle"), 30, 715, 932, 490, 85,
                    () => BeginWorldBattle(id));
        }

        private void CompleteRoadEvent(string id)
        {
            var point = _routeMap ? _routeMap.NearRoutePoint() : null;
            if (point == null || !point.name.StartsWith(id + " · ", StringComparison.Ordinal) ||
                _routeBusy || _switching || _routeProgress.Has(id)) return;
            _routeBusy = true;
            ClearStage();
            if (id == "CAMP")
            {
                _routeMap.enabled = false;
                var campRun = CampaignRun.Load(_data, RouteCampFile) ?? new CampaignRun(_data, RouteCampFile);
                CampaignScreens.Camp(_stage, _art, _data, campRun, () =>
                {
                    if (!_routeMap || !_routeMap.HasStoryRoute) return;
                    _routeProgress.Complete(id);
                    ClearStage();
                    _routeMap.enabled = true;
                    _routeBusy = false;
                    RenderRouteHud();
                });
                return;
            }
            _routeMap.enabled = false;
            var dialog = Ui.Panel("World dialogue", _stage, _art["Board/panel"], Ui.Dark, 440, 715, 1040, 300, true);
            var line = id == "MERCHANT"
                ? RoadText("Торговцы: «Дорога к Полоцку опасная. Берегись волков и разбойников».",
                    "Гандляры: «Дарога да Полацка небяспечная. Сцеражыся ваўкоў і разбойнікаў».",
                    "Kupcy: „Droga do Połocka jest niebezpieczna. Uważaj na wilki i rozbójników”.",
                    "Merchants: ‘The road to Polotsk is dangerous. Watch for wolves and bandits.’")
                : RoadText("Вещунья: «Проверь кузню. Оттуда легче выйти на след Варгина».",
                    "Вяшчуння: «Правер кузню. Адтуль лягчэй выйсці на след Варгіна».",
                    "Wieszczka: „Sprawdź kuźnię. Stamtąd łatwiej trafisz na trop Wargina”.",
                    "Seer: ‘Check the forge. It will put you on Vargin’s trail.’");
            Ui.Text("Speech", dialog.transform, line, 30, 55, 35, 930, 135);
            Ui.Button("Continue", dialog.transform, _art["Board/panel"], Ui.Chosen,
                RoadText("Дальше", "Далей", "Dalej", "Continue"), 28, 330, 185, 380, 75, () =>
                {
                    _routeProgress.Complete(id);
                    ClearStage();
                    _routeMap.enabled = true;
                    _routeBusy = false;
                    RenderRouteHud();
                });
        }

        private DeckDefinition RoadEnemy(string id)
        {
            var deckId = id switch
            {
                "BEAST" => "D_WOLVES_ROAD_TEST",
                "Q015" or "Q060" => "D_BANDITS_START",
                "Q000" => "D_TUTORIAL_CHERNOBOG",
                "Q005" => "D_START_MILITIA",
                "Q010" => "D_TRAINING_WARRIOR",
                "Q020" => "D_FORGE",
                "Q030" => "D_PEASANTS",
                "Q050" => "D_MILL",
                "Q070" => "D_VARGIN",
                "Q080" => "D_HILL_WARLOCK",
                "Q120" => "D_DRAGON",
                "Q130" => "D_FINAL_CHERNOBOG",
                _ => null
            };
            return deckId == null ? null : _data.Decks.FirstOrDefault(x => x.DeckId == deckId);
        }

        private void BeginWorldBattle(string id)
        {
            var point = _routeMap ? _routeMap.NearRoutePoint() : null;
            if (_routeBusy || _switching || point == null || !point.name.StartsWith(id + " · ", StringComparison.Ordinal) ||
                _routeProgress.Has(id) || RoadEnemy(id) == null) return;
            _routeEncounter = id;
            SetRouteView(false);
            StartCoroutine(Switch(OpenWorldBattle));
        }

        private void OpenWorldBattle()
        {
            var id = _routeEncounter;
            var player = CampaignRun.Load(_data, RouteCampFile)?.PlayerDeck ?? _data.Decks.First(x => x.DeckId == "D_YAROMIR_START");
            var enemy = RoadEnemy(id);
            var name = id == "BEAST" ? RoadText("Волчья стая", "Воўчая зграя", "Wataha wilków", "Wolf pack") : enemy.HeroName;
            var engine = BattleEngine.Create(_data, player, enemy, new BattleOptions
            {
                TimeMode = TimeMode.Floor,
                HeroProfiles = new[] { SelectionProfile(player), SelectionProfile(enemy) },
                HeroNames = new[] { player.HeroName, name }
            });
            Sound.PlayMusic(true, restart: true);
            _battle = _stage.gameObject.AddComponent<BattleScreen>();
            _battle.Show(engine, _art, () => StartCoroutine(Switch(OpenWorldBattle)), () => EndWorldBattle(false),
                onResult: winner =>
                {
                    var won = winner == BattleWinner.Player;
                    BattleDialogs.CampaignResult(_stage, _art, won
                        ? RoadText("Победа", "Перамога", "Zwycięstwo", "Victory")
                        : RoadText("Бой не выигран", "Бой не выйграны", "Walka nieudana", "Battle not won"),
                        name, won, RoadText("На дорогу", "На дарогу", "Na drogę", "Back to road"), () => EndWorldBattle(won));
                });
        }

        private void EndWorldBattle(bool won)
        {
            if (_switching || string.IsNullOrEmpty(_routeEncounter)) return;
            if (won) _routeProgress.Complete(_routeEncounter);
            _routeEncounter = null;
            StartCoroutine(Switch(() =>
            {
                Sound.PlayMusic(false);
                SetRouteView(true);
                if (won) _routeMap.CelebrateRoute();
                RenderRouteHud();
            }));
        }

        private void LeaveRoute()
        {
            if (!_routeMap || _routeBusy || _switching || _routeEncounter != null) return;
            StartCoroutine(UnloadRoute());
        }

        private IEnumerator UnloadRoute()
        {
            _routeBusy = true;
            _routeProgress.Save();
            ClearStage();
            SetRouteView(false);
            _routeMap = null;
            yield return SceneManager.UnloadSceneAsync(_routeScene);
            _routeBusy = false;
            OpenStorySelection(ShowMenu);
        }
    }
}
