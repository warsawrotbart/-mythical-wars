using System.Linq;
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
        public void IceImpactLoadsFourDebrisSpritesFromTheImportedAtlas()
        {
            var atlas = UnityEngine.Resources.Load<UnityEngine.Texture2D>("IceHitDebris");
            Assert.That(atlas, Is.Not.Null);
            Assert.That(atlas.width, Is.EqualTo(512));
            Assert.That(atlas.height, Is.EqualTo(512));
            var shards = EffectSprites.IceDebris;
            Assert.That(shards.Length, Is.EqualTo(4));
            for (var i = 0; i < shards.Length; i++)
            {
                Assert.That(shards[i].texture, Is.SameAs(atlas));
                Assert.That(shards[i].rect, Is.EqualTo(new UnityEngine.Rect(i % 2 * 256, i / 2 * 256, 256, 256)));
            }
        }

        [Test]
        public void EquippedWeaponSlotReusesCardIllustrationAndOriginalCrop()
        {
            var title = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/CormorantSC-Bold.ttf");
            var text = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/AlegreyaSans-Bold.ttf");
            Ui.UseFonts(title, text, text);
            var art = AssetDatabase.LoadAssetAtPath<BattleArt>(Root + "Art/BattleArt.asset");
            var data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Data/card-data.json").text);
            var staff = art.Find("Illustrations/CHR-019");
            Assert.That(staff, Is.Not.Null);
            var classic = data.Cards.FirstOrDefault(card => card.Type == CardType.Weapon
                && art.Find("Illustrations/" + card.CardId) == null && art.Face(card.CardId) != null);
            Assert.That(classic, Is.Not.Null, "A legacy weapon face should exercise the card crop fallback.");
            var canvas = new GameObject("Equipment HUD", typeof(RectTransform));
            try
            {
                var hero = HeroView.Create(canvas.transform, art, 0, 0, 0);
                var group = hero.Body.Find("Weapon");
                var mask = group.Find("Weapon mask");
                var image = mask.Find("Art").GetComponent<RawImage>();
                Assert.That(image, Is.Not.Null);
                Assert.That(image.raycastTarget, Is.False);
                Assert.That(mask.GetComponent<Mask>().showMaskGraphic, Is.False);
                Assert.That(group.Find("Frame"), Is.Not.Null);
                var side = new MythicalWars.Engine.Battle.SideSnapshot();
                var sideType = side.GetType();
                var weaponId = sideType.GetProperty(nameof(side.WeaponCardId));
                sideType.GetProperty(nameof(side.WeaponAttack)).SetValue(side, 3);
                sideType.GetProperty(nameof(side.WeaponDurability)).SetValue(side, 2);
                weaponId.SetValue(side, "CHR-019");
                hero.Show(side, 3, null, null);
                Assert.That(group.gameObject.activeSelf, Is.True);
                Assert.That(image.enabled, Is.True);
                Assert.That(image.texture, Is.SameAs(staff.texture));
                Assert.That(image.uvRect, Is.EqualTo(new Rect(0, 0, 1, 1)));
                Assert.That(group.Find("AttackValue").GetComponent<TMPro.TextMeshProUGUI>().text, Is.EqualTo("3"));
                Assert.That(group.Find("DurabilityValue").GetComponent<TMPro.TextMeshProUGUI>().text, Is.EqualTo("2"));

                weaponId.SetValue(side, classic.CardId);
                sideType.GetProperty(nameof(side.HeroAttacked)).SetValue(side, true);
                hero.Show(side, 3, null, null);
                Assert.That(image.texture, Is.SameAs(art.Face(classic.CardId).texture));
                Assert.That(image.uvRect, Is.EqualTo(new Rect(.17f, .56f, .66f, .42f)));
                Assert.That(image.color, Is.EqualTo(new Color(.5f, .5f, .5f)));

                weaponId.SetValue(side, null);
                hero.Show(side, 3, null, null);
                Assert.That(group.gameObject.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(canvas);
            }
        }

        [TestCase("CHR-042", 1024, 1536)]
        [TestCase("CHR-043", 1024, 1536)]
        [TestCase("CHR-001", 1254, 1254)]
        [TestCase("CHR-040", 1254, 1254)]
        [TestCase("CHR-045", 1254, 1254)]
        [TestCase("CHR-044", 1254, 1254)]
        [TestCase("CHR-041", 1254, 1254)]
        [TestCase("CHR-039", 1254, 1254)]
        [TestCase("CHR-037", 1254, 1254)]
        [TestCase("CHR-034", 1254, 1254)]
        [TestCase("CHR-032", 1254, 1254)]
        [TestCase("CHR-031", 1254, 1254)]
        [TestCase("CHR-029", 1254, 1254)]
        [TestCase("CHR-024", 1254, 1254)]
        [TestCase("CHR-022", 1254, 1254)]
        [TestCase("CHR-005", 1254, 1254)]
        public void HillWarlockArtKeepsOriginalPixelsInHandAndZoom(string id, int width, int height)
        {
            var title = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/CormorantSC-Bold.ttf");
            var text = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/AlegreyaSans-Bold.ttf");
            Ui.UseFonts(title, text, text);
            Fx.Use(AssetDatabase.LoadAssetAtPath<Shader>(Root + "Game/Shaders/UiGlow.shader"),
                AssetDatabase.LoadAssetAtPath<Shader>(Root + "Game/Shaders/UiDissolve.shader"));
            var data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Data/card-data.json").text);
            var art = Object.Instantiate(AssetDatabase.LoadAssetAtPath<BattleArt>(Root + "Art/BattleArt.asset"));
            var parent = new GameObject("Hand and zoom", typeof(RectTransform));
            try
            {
                art.BindCards(data);
                var sprite = art.CardIllustration(id);
                Assert.That(sprite, Is.Not.Null);
                var path = Root + "Art/CardIllustrations/" + id + ".png";
                Assert.That(AssetDatabase.GetAssetPath(sprite), Is.EqualTo(path));
                Assert.That(sprite.texture.width, Is.EqualTo(width));
                Assert.That(sprite.texture.height, Is.EqualTo(height));
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
                Assert.That(art.Find("Illustrations/" + id), Is.Null, "Card art must not replace the board portrait.");
                foreach (var faceWidth in new[] { CardView.Width, 600f })
                {
                    var card = CardView.Create(parent.transform, art, id, null, faceWidth);
                    var illustration = card.transform.Find("Layered face/Illustration").GetComponent<RawImage>();
                    Assert.That(illustration.texture, Is.SameAs(sprite.texture));
                    Assert.That(illustration.uvRect.width, Is.GreaterThan(0));
                    Assert.That(illustration.uvRect.height, Is.GreaterThan(0));
                }
            }
            finally
            {
                Object.DestroyImmediate(parent);
                Object.DestroyImmediate(art);
            }
        }

        [TestCase("HLS-004")]
        [TestCase("KNZ-001")]
        [TestCase("CHR-019")]
        [TestCase("KNZ-060")]
        [TestCase("TKN-025")]
        [TestCase("TKN-026")]
        [TestCase("TKN-027")]
        [TestCase("TKN-028")]
        [TestCase("TKN-029")]
        [TestCase("TKN-030")]
        [TestCase("TKN-031")]
        public void CardFaceUsesLocalArtAndShowsOnlyRulesText(string cardId)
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
                var expectedArt = art.CardIllustration(cardId) ?? art["CardTemplates/" + cardId];
                Assert.That(illustration.texture, Is.SameAs(expectedArt.texture));
                Assert.That(face.Find("frame").GetComponent<CardFrameImage>(), Is.Not.Null);
                Assert.That(face.Find("Effect"), Is.Not.Null);
                Assert.That(face.Find("Flavor"), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(parent);
                Object.DestroyImmediate(art);
            }
        }
    }
}
