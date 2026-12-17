using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Game.Tests
{
    public sealed class BattleNumberStyleTests
    {
        private const string Root = "Assets/MythicalWars/";

        [Test]
        public void BattleNumbersUseAThinOutlineWithoutChangingCardNumbers()
        {
            var title = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/CormorantSC-Bold.ttf");
            var font = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/AlegreyaSans-Bold.ttf");
            var art = AssetDatabase.LoadAssetAtPath<BattleArt>(Root + "Art/BattleArt.asset");
            BattleHudPreview.ConfigureFonts(title, font, font);
            var canvas = new GameObject("Battle HUD text test", typeof(RectTransform), typeof(Canvas));
            try
            {
                var stage = Ui.Rect("Stage", canvas.transform, 0, 0, Ui.Width, Ui.Height);
                BattleHudPreview.Build(stage, art, night: true);
                var cardNumber = Ui.Number("Card number sample", stage, "15", 32, 0, 0, 60, 40);
                var oldMaterial = cardNumber.fontSharedMaterial;
                var text = stage.GetComponentsInChildren<TextMeshProUGUI>(true);
                var battleFields = new[] { "Health", "ArmorValue", "Attack value", "AttackValue",
                    "DurabilityValue", "PowerCostValue", "ManaText", "Count", "Cards remaining", "Value" };
                foreach (var name in battleFields)
                {
                    var numbers = text.Where(label => label.name == name && label.GetComponentInParent<CardView>() == null).ToArray();
                    Assert.That(numbers, Is.Not.Empty, name);
                    foreach (var label in numbers)
                    {
                        var style = label.fontSharedMaterial;
                        Assert.That(style, Is.Not.SameAs(oldMaterial), name);
                        Assert.That(style.GetFloat(ShaderUtilities.ID_OutlineWidth), Is.EqualTo(.075f).Within(.0001f), name);
                        Assert.That(style.GetFloat(ShaderUtilities.ID_FaceDilate), Is.LessThan(oldMaterial.GetFloat(ShaderUtilities.ID_FaceDilate)), name);
                        Assert.That(style.GetFloat(ShaderUtilities.ID_UnderlayDilate), Is.LessThan(oldMaterial.GetFloat(ShaderUtilities.ID_UnderlayDilate)), name);
                    }
                }
                Assert.That(oldMaterial.GetFloat(ShaderUtilities.ID_OutlineWidth), Is.EqualTo(.17f).Within(.0001f));
            }
            finally
            {
                Object.DestroyImmediate(canvas);
            }
        }
    }
}