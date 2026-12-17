#if UNITY_EDITOR
using System.Collections;
using UnityEditor;
using System.Linq;
using MythicalWars.Engine.Cards;
using MythicalWars.Engine.Battle;
using UnityEngine;

namespace MythicalWars.Game
{
    public sealed partial class GameBootstrap
    {
        private RectTransform _trapPreview;

        [MenuItem("Mythical Wars/Animation/Settings")]
        private static void SelectTimings() => Selection.activeObject = BattleAnimationSettings.Current;

        [MenuItem("Mythical Wars/Animation/Preview own armor trap")]
        private static void PreviewArmor() => StartPreview("ARC-021", 0);

        [MenuItem("Mythical Wars/Animation/Preview enemy guard trap")]
        private static void PreviewGuard() => StartPreview("ARC-022", 1);

        [MenuItem("Mythical Wars/Animation/Preview creature battle")]
        private static void PreviewCreatureBattle() => PreviewBattle(false);

        [MenuItem("Mythical Wars/Animation/Preview hero attack")]
        private static void PreviewHeroBattle() => PreviewBattle(true);

        private static void PreviewBattle(bool hero)
        {
            var game = PreviewHost();
            if (game != null)
                game.StartCoroutine(game.RunBattlePreview(hero));
        }

        [MenuItem("Mythical Wars/Animation/Preview hero powers")]
        private static void PreviewPowers() => PreviewMagic(false);

        [MenuItem("Mythical Wars/Animation/Preview fathers counsel")]
        private static void PreviewCounsel() => PreviewMagic(true);

        private static void PreviewMagic(bool counsel)
        {
            var game = PreviewHost();
            if (game != null)
                game.StartCoroutine(game.RunBattlePreview(false, counsel));
        }

        [MenuItem("Mythical Wars/Animation/Preview VFX library")]
        private static void Gallery()
        {
            var game = PreviewHost();
            if (game != null)
                game.StartCoroutine(game.RunGallery());
        }

        [MenuItem("Mythical Wars/Animation/Preview living creatures")]
        private static void LivingCreatures()
        {
            var game = PreviewHost();
            if (game != null) game.StartCoroutine(game.RunPortraits());
        }

        private IEnumerator RunPortraits()
        {
            _trapPreview = Ui.Panel("Living creatures", _stage, null, new Color(.035f, .055f, .08f, .98f),
                0, 0, Ui.Width, Ui.Height, true).rectTransform;
            try
            {
                var cards = _data.Cards.Where(c => c.Type == CardType.Creature &&
                    (_art.Find("Illustrations/" + c.CardId) != null || _art.Portrait(c.CardId) != null));
                var ordinary = cards.Where(c => c.Rarity != CardRarity.Legendary).Take(6);
                var examples = ordinary.Append(cards.First(c => c.Rarity == CardRarity.Legendary)).ToArray();
                var labels = new[] { "Готов к атаке", "Заморозка", "Яд", "Заражение", "Яд и заражение", "Лассо", "Легендарный" };
                Ui.Text("Hint", _trapPreview, "Наведите курсор на существо     Esc — закрыть", 30, 260, 240, 1400, 60, Ui.Pale);
                for (int i = 0; i < examples.Length; i++)
                {
                    var model = BattleAnimationSample.Portrait(examples[i], i);
                    var view = MinionView.Create(_trapPreview, _art, model, 0);
                    view.Rect.anchoredPosition = new Vector2(180 + 260 * i, -535);
                    view.Rect.localScale = Vector3.one * 1.35f;
                    view.Show(model);
                    if (i == 0) view.Glow(Ui.Gold);
                    Ui.Text("State", _trapPreview, labels[i], 26, 50 + i * 260, 710, 260, 54, Ui.Gold);
                }
                while (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame != true)
                    yield return null;
            }
            finally
            {
                if (_trapPreview != null) Destroy(_trapPreview.gameObject);
            }
        }

        private IEnumerator RunGallery()
        {
            _trapPreview = Ui.Panel("VFX preview", _stage, null, new Color(.03f, .05f, .08f, .98f),
                0, 0, Ui.Width, Ui.Height, true).rectTransform;
            try
            {
                var fx = new BattleVfxLibrary(new BattleEffects(_trapPreview, _trapPreview), _art);
                var title = Ui.Text("Effect name", _trapPreview, "", 44, 160, 115, 1600, 80, Ui.Gold);
                var names = new[] { "Удар", "Разрез", "Столкновение", "Огненный шар", "Взрыв",
                    "Ледяной удар", "Заморозка", "Молния", "Яд", "Некротическая энергия", "Исцеление",
                    "Броня", "Усиление атаки", "Усиление здоровья", "Щит", "Проклятие", "Очищение",
                    "Призыв", "Ударная волна", "Ловушка" };
                Ui.Text("Hint", _trapPreview, "Пробел — следующий эффект     Esc — закрыть", 25, 260, 933, 1400, 50, Ui.Pale);
                for (int i = 0; i < names.Length; i++)
                {
                    title.text = $"VFX-{i + 1:000}   {names[i]}";
                    fx.Show((BattleVfx)(i + 1), new Vector2(960, -555));
                    for (float t = 0; t < 1.15f; t += Time.deltaTime)
                    {
                        var keys = UnityEngine.InputSystem.Keyboard.current;
                        if (keys?.escapeKey.wasPressedThisFrame == true) yield break;
                        if (t > .15f && keys?.spaceKey.wasPressedThisFrame == true) break;
                        yield return null;
                    }
                }
            }
            finally
            {
                if (_trapPreview != null) Destroy(_trapPreview.gameObject);
            }
        }

        private IEnumerator RunBattlePreview(bool hero, bool? counsel = null)
        {
            var sample = counsel.HasValue ? BattleAnimationSample.Magic(_data, counsel.Value) : BattleAnimationSample.Create(_data, hero);
            _trapPreview = Ui.Panel("Battle preview", _stage, null, new Color(.035f, .055f, .08f, .98f),
                0, 0, Ui.Width, Ui.Height, true).rectTransform;
            try
            {
                RectTransform Layer(string name) => Ui.Rect(name, _trapPreview, 0, 0, Ui.Width, Ui.Height);
                var board = Layer("Board");
                var table = new BattleTable(board, Layer("Hand"), _art)
                {
                    CardCreated = _ => { }, MinionCreated = _ => { }
                };
                var effects = new BattleEffects(Layer("Effects"), board);
                var playback = new BattlePlayback(table, null, effects, _art, sample.Battle.State.Cards);
                table.Show(sample.Opening, BattleHighlights.None);
                yield return new WaitForSeconds(.45f);
                yield return playback.Play(sample.Steps);
                yield return new WaitForSeconds(.9f);
            }
            finally
            {
                if (_trapPreview != null)
                    Destroy(_trapPreview.gameObject);
            }
        }

        private static GameBootstrap PreviewHost()
        {
            var game = FindFirstObjectByType<GameBootstrap>();
            if (!Application.isPlaying || game == null || game._stage == null || game._battle != null ||
                game._switching || GameSettings.Paused || game._trapPreview != null)
            {
                Debug.LogWarning("Для предпросмотра запустите сцену Boot в Play Mode и откройте главное меню.");
                return null;
            }
            return game;
        }

        private static void StartPreview(string id, int owner)
        {
            var game = PreviewHost();
            if (game != null)
                game.StartCoroutine(game.RunPreview(id, owner));
        }

        private IEnumerator RunPreview(string id, int owner)
        {
            _trapPreview = Ui.Panel("Trap preview", _stage, null, new Color(.02f, .04f, .07f, .94f),
                0, 0, Ui.Width, Ui.Height, true).rectTransform;
            try
            {
                var effects = new BattleEffects(_trapPreview, _trapPreview);
                var playback = new BattlePlayback(null, null, effects, _art, null);
                yield return playback.PreviewTrap(id, owner);
            }
            finally
            {
                if (_trapPreview != null)
                    Destroy(_trapPreview.gameObject);
            }
        }
    }
}
#endif
