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

        [Test]
        public void ForestWolfFaceUsesTheUnityIllustrationAndFrame()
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
                var card = CardView.Create(parent.transform, art, "HLS-004", null);
                var face = card.transform.Find("Layered face");
                Assert.That(face, Is.Not.Null);
                var illustration = face.Find("Illustration").GetComponent<RawImage>();
                Assert.That(illustration.texture, Is.SameAs(art["Illustrations/HLS-004"].texture));
                Assert.That(face.Find("frame").GetComponent<CardFrameImage>(), Is.Not.Null);
                Assert.That(face.Find("Effect"), Is.Not.Null);
            }
            finally
            {
                Object.DestroyImmediate(parent);
                Object.DestroyImmediate(art);
            }
        }
    }
}
