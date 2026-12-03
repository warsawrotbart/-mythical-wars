using MythicalWars.Engine.Cards;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game.Tests
{
    public sealed class CardArtTests
    {
        private const string Root = "Assets/MythicalWars/";

        [TestCase("HLS-004")]
        [TestCase("KNZ-001")]
        public void CardFaceUsesLocalAssetsAndSeparatesDescriptionFromFlavor(string cardId)
        {
            var title = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/CormorantSC-Bold.ttf");
            var text = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/AlegreyaSans-Bold.ttf");
            Ui.UseFonts(title, text, text);
            Fx.Use(AssetDatabase.LoadAssetAtPath<Shader>(Root + "Game/Shaders/UiGlow.shader"),
                AssetDatabase.LoadAssetAtPath<Shader>(Root + "Game/Shaders/UiDissolve.shader"));
            var data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Data/card-data.json").text);
            var art = Object.Instantiate(AssetDatabase.LoadAssetAtPath<BattleArt>(Root + "Art/BattleArt.asset"));
            var parent = new GameObject("Card art test", typeof(RectTransform));
            try
            {
                art.BindCards(data);
                var card = CardView.Create(parent.transform, art, cardId, null);
                var face = card.transform.Find("Layered face");
                Assert.That(face, Is.Not.Null);
                var illustration = face.Find("Illustration").GetComponent<RawImage>();
                var expectedArt = art.Find("Illustrations/" + cardId) ?? art["CardTemplates/" + cardId];
                Assert.That(illustration.texture, Is.SameAs(expectedArt.texture));
                Assert.That(face.Find("frame").GetComponent<CardFrameImage>(), Is.Not.Null);
                var effect = (RectTransform)face.Find("Effect");
                var divider = face.Find("divider").GetComponent<Image>();
                if (cardId == "KNZ-001")
                {
                    Assert.That(divider.enabled, Is.True);
                    var flavor = (RectTransform)face.Find("Flavor");
                    Assert.That(Bottom(effect), Is.GreaterThan(Top(divider.rectTransform)));
                    Assert.That(Bottom(divider.rectTransform), Is.GreaterThan(Top(flavor)));
                }
            }
            finally
            {
                Object.DestroyImmediate(parent);
                Object.DestroyImmediate(art);
            }
        }
        private static float Top(RectTransform rect) => rect.anchoredPosition.y + rect.rect.height / 2;

        private static float Bottom(RectTransform rect) => rect.anchoredPosition.y - rect.rect.height / 2;
    }
}
