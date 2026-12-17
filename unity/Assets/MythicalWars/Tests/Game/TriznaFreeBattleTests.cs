using System.Linq;
using System.Collections;
using UnityEngine.TestTools;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game.Tests
{
    public sealed class TriznaFreeBattleTests
    {
        private const string Root = "Assets/MythicalWars/";

        [UnityTest]
        public IEnumerator TriznaCanBeSelectedForEitherSideAndHasItsOwnNecromancerPortrait()
        {
            yield return new EnterPlayMode();
            var art = AssetDatabase.LoadAssetAtPath<BattleArt>(Root + "Art/BattleArt.asset");
            var font = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/AlegreyaSans-Bold.ttf");
            BattleHudPreview.ConfigureFonts(
                AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/CormorantSC-Bold.ttf"), font, font);
            var data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Data/card-data.json").text);
            var trizna = data.Decks.Single(d => d.DeckId == GameBootstrap.TriznaDeckId);
            Assert.That(DeckRules.Check(trizna, data).Ok, Is.True);
            Assert.That(trizna.Cards.Sum(entry => entry.Count), Is.EqualTo(30));
            var chernobog = data.Decks.Single(d => d.DeckId == "D_FINAL_CHERNOBOG");
            var bossArt = DeckScreen.Presentation(art, chernobog.DeckId).Portrait;
            var necroArt = DeckScreen.Presentation(art, trizna.DeckId).Portrait;
            Assert.That(necroArt, Is.Not.Null);
            Assert.That(necroArt, Is.Not.SameAs(bossArt));
            Assert.That(necroArt.texture, Is.SameAs(art.CardIllustration("NCR-014").texture));
            var canvas = new GameObject("Trizna menu test", typeof(RectTransform), typeof(Canvas));
            try
            {
                var stage = Ui.Rect("Deck selection", canvas.transform, 0, 0, Ui.Width, Ui.Height);
                DeckDefinition selectedPlayer = null, selectedEnemy = null;
                DeckScreen.Show(stage, art, data, (player, enemy) =>
                {
                    selectedPlayer = player;
                    selectedEnemy = enemy;
                }, () => {});
                var tile = stage.Find(GameBootstrap.TriznaDeckId);
                Assert.That(tile, Is.Not.Null);
                Assert.That(tile.GetComponent<Button>().interactable, Is.True);
                Assert.That(tile.Find("Portrait mask/Portrait").GetComponent<Image>().sprite, Is.SameAs(necroArt));
                tile.GetComponent<PointerRelay>().Clicked.Invoke();
                stage.Find("Side 1").GetComponent<Button>().onClick.Invoke();
                tile.GetComponent<PointerRelay>().Clicked.Invoke();
                stage.Find("Start").GetComponent<Button>().onClick.Invoke();
                Assert.That(selectedPlayer, Is.SameAs(trizna));
                Assert.That(selectedEnemy, Is.SameAs(trizna));
                var heroName = GameBootstrap.SelectionHeroName(selectedPlayer);
                Assert.That(GameBootstrap.SelectionHeroName(chernobog), Is.EqualTo(chernobog.HeroName));
                var game = BattleEngine.Create(data, selectedPlayer, selectedEnemy,
                    new BattleOptions { HeroNames = new[] { heroName, heroName },
                        HeroProfiles = new[] { GameBootstrap.SelectionProfile(trizna), GameBootstrap.SelectionProfile(trizna) },
                        Seed = 1, FirstPlayer = 0, Hour = 12 });
                Assert.That(game.State.Players.All(p => p.HeroName == HeroArt.TriznaHeroName));
                Assert.That(HeroArt.BattlePortrait(art, heroName, CardClass.Necromancer, false), Is.SameAs(necroArt));
                Assert.That(HeroArt.BattlePortrait(art, chernobog.HeroName, CardClass.Necromancer, true), Is.SameAs(bossArt));
            }
            finally
            {
                Object.Destroy(canvas);
            }
            yield return new ExitPlayMode();
        }
    }
}
