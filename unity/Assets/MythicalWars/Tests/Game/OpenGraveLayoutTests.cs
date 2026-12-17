using System.Linq;
using MythicalWars.Engine.Cards;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Game.Tests
{
    public sealed class OpenGraveLayoutTests
    {
        private const string Root = "Assets/MythicalWars/";
        [Test]
        public void OpenGraveDescriptionKeepsItsDurationOnANewLineInAllLanguages()
        {
            const string preference = "mythical-wars.card-language";
            var saved = PlayerPrefs.HasKey(preference) ? PlayerPrefs.GetString(preference) : null;
            var art = Object.Instantiate(AssetDatabase.LoadAssetAtPath<BattleArt>(Root + "Art/BattleArt.asset"));
            art.BindCards(CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Data/card-data.json").text));
            var font = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/AlegreyaSans-Bold.ttf");
            BattleHudPreview.ConfigureFonts(
                AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/CormorantSC-Bold.ttf"), font, font);
            Shader FindShader(string name) =>
                AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.FindAssets(name + " t:Shader")
                    .Select(AssetDatabase.GUIDToAssetPath).Single(path => path.EndsWith("/" + name + ".shader")));
            Fx.Use(FindShader("UiGlow"), FindShader("UiDissolve"));
            var root = new GameObject("Open Grave layout", typeof(RectTransform), typeof(Canvas));
            try
            {
                var stage = Ui.Rect("Card stage", root.transform, 0, 0, Ui.Width, Ui.Height);
                var tests = new[] { ("BY", "Дзейнічае 3 хады."), ("RU", "Действует 3 хода."),
                    ("PL", "Działa przez 3 tury."), ("EN", "Lasts 3 turns.") };
                foreach (var (language, duration) in tests)
                {
                    PlayerPrefs.SetString(preference, language);
                    Assert.That(CardLocalization.TryReadFace("NCR-027", out var face), Is.True);
                    Assert.That(face.Effect.Split('\n').Length, Is.EqualTo(2));
                    Assert.That(face.Effect, Does.EndWith("\n" + duration));
                    foreach (var width in new[] { 175f, 600f })
                    {
                        var view = CardView.Create(stage, art, "NCR-027", null, width);
                        var effect = view.GetComponentsInChildren<TextMeshProUGUI>().Single(label => label.name == "Effect" && label.enabled);
                        Canvas.ForceUpdateCanvases();
                        effect.ForceMeshUpdate(true, true);
                        Assert.That(effect.fontSizeMax, Is.EqualTo(58f * width / 1024f).Within(.01f));
                        Assert.That(effect.text, Does.EndWith("\n" + duration));
                        Assert.That(effect.isTextTruncated, Is.False, language + " / " + width);
                        Object.DestroyImmediate(view.gameObject);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(art);
                if (saved == null) PlayerPrefs.DeleteKey(preference);
                else PlayerPrefs.SetString(preference, saved);
            }
        }
    }
}
