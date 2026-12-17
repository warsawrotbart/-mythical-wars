using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game.Tests
{
    public sealed class RitualAndCorpseHudTests
    {
        private const string Root = "Assets/MythicalWars/";
        [Test]
        public void CardsAndRitualMarkersUseTheirOwnResourceAndClassStyles()
        {
            var title = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/CormorantSC-Bold.ttf");
            var font = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/AlegreyaSans-Bold.ttf");
            Ui.UseFonts(title, font, font);
            Fx.Use(AssetDatabase.LoadAssetAtPath<Shader>(Root + "Game/Shaders/UiGlow.shader"),
                AssetDatabase.LoadAssetAtPath<Shader>(Root + "Game/Shaders/UiDissolve.shader"));
            var data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Data/card-data.json").text);
            var art = Object.Instantiate(AssetDatabase.LoadAssetAtPath<BattleArt>(Root + "Art/BattleArt.asset"));
            art.BindCards(data);
            var board = new GameObject("Battle HUD verification", typeof(RectTransform), typeof(Canvas));
            try
            {
                foreach (var width in new[] { CardView.Width, 600f })
                {
                    var card = CardView.Create(board.transform, art, "NCR-006", null, width);
                    var face = card.transform.Find("Layered face");
                    Assert.That(face, Is.Not.Null);
                    var skull = face.Find("Corpse cost icon").GetComponent<Image>();
                    Assert.That(skull.enabled, Is.True);
                    Assert.That(skull.sprite, Is.SameAs(art["Board/deathrattle"]));
                    Assert.That(face.Find("Cost").GetComponent<TextMeshProUGUI>().text, Is.EqualTo("3"));
                    Assert.That(face.Find("mana-silver").GetComponent<Image>().enabled, Is.False);
                    var snapshot = new CardSnapshot();
                    typeof(CardSnapshot).GetProperty(nameof(snapshot.CardId)).SetValue(snapshot, "NCR-006");
                    typeof(CardSnapshot).GetProperty(nameof(snapshot.Cost)).SetValue(snapshot, 2);
                    typeof(CardSnapshot).GetProperty(nameof(snapshot.BaseCost)).SetValue(snapshot, 3);
                    card.Show(snapshot);
                    Assert.That(face.Find("Cost").GetComponent<TextMeshProUGUI>().text, Is.EqualTo("2"));
                    Assert.That(skull.enabled, Is.True);
                    var mixed = CardView.Create(board.transform, art, "NCR-025", null, width).transform.Find("Layered face");
                    Assert.That(mixed, Is.Not.Null);
                    Assert.That(mixed.Find("mana-silver").GetComponent<Image>().enabled, Is.True);
                    Assert.That(mixed.Find("Corpse cost icon").GetComponent<Image>().enabled, Is.True);
                    Assert.That(mixed.Find("Cost").GetComponent<TextMeshProUGUI>().text, Is.EqualTo("3"));
                    Assert.That(mixed.Find("Additional corpse cost").GetComponent<TextMeshProUGUI>().text, Is.EqualTo("3"));
                }
                var normal = CardView.Create(board.transform, art, "KNZ-002", null);
                Assert.That(normal.transform.Find("Layered face/Corpse cost icon").GetComponent<Image>().enabled, Is.False);
                Assert.That(normal.transform.Find("Layered face/mana-silver").GetComponent<Image>().enabled, Is.True);
                for (var owner = 0; owner <= 1; owner++)
                {
                    var hero = HeroView.Create(board.transform, art, owner, 0, 0);
                    var side = new SideSnapshot();
                    typeof(SideSnapshot).GetProperty(nameof(side.PublicRituals)).SetValue(side, new[] { "NCR-006" });
                    typeof(SideSnapshot).GetProperty(nameof(side.TrapCount)).SetValue(side, 1);
                    hero.Show(side, 4, null, null);
                    var ritual = hero.Body.Find("Public ritual");
                    var trap = hero.Body.Find("Hidden trap");
                    Assert.That(ritual.gameObject.activeSelf && trap.gameObject.activeSelf, Is.True);
                    Assert.That(ritual.Find("Exclamation mark").GetComponent<TextMeshProUGUI>().text, Is.EqualTo("!"));
                    Assert.That(trap.Find("Question mark").GetComponent<TextMeshProUGUI>().text, Is.EqualTo("?"));
                    Assert.That(ritual.Find("Rim").GetComponent<Image>().color, Is.EqualTo(HeroView.RitualRimColor(CardClass.Necromancer)));
                    Assert.That(Vector2.Distance(((RectTransform)ritual).anchoredPosition, ((RectTransform)trap).anchoredPosition),
                        Is.GreaterThan(34f));
                    Assert.That(((RectTransform)trap).anchoredPosition, Is.EqualTo(new Vector2(287, -26)));
                    typeof(SideSnapshot).GetProperty(nameof(side.TrapCount)).SetValue(side, 0);
                    hero.Show(side, 4, null, null);
                    Assert.That(((RectTransform)ritual).anchoredPosition, Is.EqualTo(new Vector2(288, -26)));
                    Assert.That(trap.gameObject.activeSelf, Is.False);
                    Assert.That(hero.RitualId(0), Is.EqualTo("NCR-006"));
                }
            }
            finally
            {
                Object.DestroyImmediate(board);
                Object.DestroyImmediate(art);
            }
        }
    }
}