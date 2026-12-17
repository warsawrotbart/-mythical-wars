using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game.Tests
{
    public sealed class BattleHudLayoutTests
    {
        private const string Root = "Assets/MythicalWars/";
        [Test]
        public void LayoutCanHideDecorationButNotTheControlsNeededForBattle()
        {
            var layout = ScriptableObject.CreateInstance<BattleHudLayout>();
            var divider = new GameObject("gold divider", typeof(RectTransform));
            var menu = new GameObject("battle menu", typeof(RectTransform));
            var health = new GameObject("health", typeof(RectTransform));
            try
            {
                var entries = new[] { "board-divider", "battle-menu", "health-0" };
                layout.SetEntries(entries.Select(key => new BattleHudLayout.Entry
                    { Key = key, Hidden = true, Scale = Vector2.one }));
                var objects = new[] { divider, menu, health };
                layout.Apply(entries.Select((key, index) => new BattleHudPreview.Handle
                    { Key = key, Rect = (RectTransform)objects[index].transform }));
                Assert.That(divider.activeSelf, Is.False);
                Assert.That(menu.activeSelf && health.activeSelf, Is.True);
                Assert.That(BattleHudLayout.CanHide("board-divider-medallion"), Is.True);
                Assert.That(BattleHudLayout.CanHide("end-turn"), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(health);
                Object.DestroyImmediate(menu);
                Object.DestroyImmediate(divider);
                Object.DestroyImmediate(layout);
            }
        }

        [Test]
        public void EditableLayoutDrivesBatchedWidgetTransformsAndAnimationOrigins()
        {
            BattleHudPreview.ConfigureFonts(
                AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/CormorantSC-Bold.ttf"),
                AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/AlegreyaSans-Bold.ttf"),
                AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/AlegreyaSans-Bold.ttf"));
            var art = AssetDatabase.LoadAssetAtPath<BattleArt>(Root + "Art/BattleArt.asset");
            var canvas = new GameObject("Test HUD", typeof(RectTransform), typeof(Canvas));
            var layout = ScriptableObject.CreateInstance<BattleHudLayout>();
            try
            {
                var stage = Ui.Rect("Stage", canvas.transform, 0, 0, Ui.Width, Ui.Height);
                var field = new BattleField(stage, art, () => {}, () => {}, () => {}, preview: true);
                var board = Ui.Rect("Board", stage, 0, 0, Ui.Width, Ui.Height);
                var table = new BattleTable(board, board, art);
                var hero = table.Hero(0);
                var initialPower = hero.PowerAt;
                var initialDeck = field.DeckAt(0);
                var handles = BattleHudPreview.Bind(stage, table);
                Canvas.ForceUpdateCanvases();
                Assert.That(handles.Count, Is.GreaterThanOrEqualTo(124));
                Assert.That(handles.All(h => h.Rect != null), Is.True);
                Assert.That(handles.Select(h => h.Key).Distinct().Count(), Is.EqualTo(handles.Count));
                Assert.That(Vector2.Distance(hero.PowerAt, initialPower), Is.LessThan(.01f));
                Assert.That(Vector2.Distance(field.DeckAt(0), initialDeck), Is.LessThan(.01f));
                var power = handles.Single(h => h.Key == "power-0").Rect;
                var deck = handles.Single(h => h.Key == "deck-0").Rect;
                var mana = handles.Single(h => h.Key == "mana-0").Rect;
                RectTransform ByKey(string key) => handles.Single(h => h.Key == key).Rect;
                var weapon = ByKey("weapon-0");
                var attackIcon = ByKey("weapon-attack-icon-0");
                var attackValue = ByKey("weapon-attack-value-0");
                var durabilityIcon = ByKey("weapon-durability-icon-0");
                var durabilityValue = ByKey("weapon-durability-value-0");
                var manaValue = ByKey("mana-value-0");
                Assert.That(attackIcon.parent, Is.SameAs(weapon));
                Assert.That(attackValue.parent, Is.SameAs(weapon));
                var attackIconAt = attackIcon.anchoredPosition;
                var attackValueAt = attackValue.anchoredPosition;
                var durabilityIconAt = durabilityIcon.anchoredPosition;
                var durabilityValueAt = durabilityValue.anchoredPosition;
                var manaValueAt = manaValue.anchoredPosition;
                var previousWeaponPosition = weapon.anchoredPosition;
                var crystal = ByKey("mana-crystal-0-0");
                var adjacentCrystal = ByKey("mana-crystal-0-1");
                var crystalAt = crystal.anchoredPosition;
                var adjacentCrystalAt = adjacentCrystal.anchoredPosition;
                Assert.That(crystal.Find("Mana"), Is.Not.Null);
                Assert.That(crystal.Find("ManaLight"), Is.Not.Null);
                Assert.That(crystal.parent, Is.SameAs(ByKey("mana-crystals-0")));
                var deckStack = ByKey("deck-cards-0");
                var stand = ByKey("deck-base-0");
                var standAt = stand.anchoredPosition;
                Assert.That(deckStack.Find("Front card"), Is.Not.Null);
                Assert.That(ByKey("portrait-art-0").Find("Portrait"), Is.Not.Null);
                Assert.That(ByKey("clock-label").IsChildOf(ByKey("clock-dial")), Is.False);
                var p0 = power.anchoredPosition;
                var d0 = deck.anchoredPosition;
                var m0 = mana.anchoredPosition;
                var shift = new Vector2(30, -10);
                var scale = new Vector2(1.2f, .8f);
                layout.SetEntries(new[]
                {
                    new BattleHudLayout.Entry { Key = "power-0", Offset = shift, Scale = scale },
                    new BattleHudLayout.Entry { Key = "deck-0", Offset = -shift, Scale = Vector2.one },
                    new BattleHudLayout.Entry { Key = "mana-0", Offset = shift, Scale = scale },
                    new BattleHudLayout.Entry { Key = "weapon-0", Offset = -shift, Scale = scale },
                    new BattleHudLayout.Entry { Key = "weapon-attack-icon-0", Offset = shift, Scale = scale },
                    new BattleHudLayout.Entry { Key = "weapon-durability-value-0", Offset = -shift, Scale = scale },
                    new BattleHudLayout.Entry { Key = "mana-value-0", Offset = -shift, Scale = Vector2.one },
                    new BattleHudLayout.Entry { Key = "mana-crystal-0-0", Offset = shift, Scale = scale },
                    new BattleHudLayout.Entry { Key = "deck-cards-0", Offset = -shift, Scale = Vector2.one }
                });
                layout.Apply(handles);
                Canvas.ForceUpdateCanvases();
                Assert.That(power.anchoredPosition, Is.EqualTo(p0 + shift));
                Assert.That(deck.anchoredPosition, Is.EqualTo(d0 - shift));
                Assert.That(mana.anchoredPosition, Is.EqualTo(m0 + shift));
                Assert.That(weapon.anchoredPosition, Is.EqualTo(previousWeaponPosition - shift));
                Assert.That(attackIcon.anchoredPosition, Is.EqualTo(attackIconAt + shift));
                Assert.That((Vector2)attackIcon.localScale, Is.EqualTo(scale));
                Assert.That(attackValue.anchoredPosition, Is.EqualTo(attackValueAt));
                Assert.That(durabilityIcon.anchoredPosition, Is.EqualTo(durabilityIconAt));
                Assert.That(durabilityValue.anchoredPosition, Is.EqualTo(durabilityValueAt - shift));
                Assert.That(manaValue.anchoredPosition, Is.EqualTo(manaValueAt - shift));
                Assert.That((Vector2)power.localScale, Is.EqualTo(scale));
                Assert.That((Vector2)mana.localScale, Is.EqualTo(scale));
                Assert.That(crystal.anchoredPosition, Is.EqualTo(crystalAt + shift));
                Assert.That(adjacentCrystal.anchoredPosition, Is.EqualTo(adjacentCrystalAt));
                Assert.That((Vector2)crystal.localScale, Is.EqualTo(scale));
                Assert.That(stand.anchoredPosition, Is.EqualTo(standAt));
                Assert.That(Vector2.Distance(field.DeckAt(0), initialDeck - 2 * shift), Is.LessThan(.01f));
                Assert.That(hero.PowerPointer.GetComponent<Image>().raycastTarget, Is.True);
                var hit = stage.InverseTransformPoint(hero.PowerPointer.transform.position);
                var hitAt = new Vector2(hit.x - stage.rect.xMin, hit.y - stage.rect.yMax);
                Assert.That(Vector2.Distance(hero.PowerAt, hitAt), Is.LessThan(.01f));
                Assert.That(Vector2.Distance(hero.PowerAt, initialPower), Is.GreaterThan(10f));
            }
            finally
            {
                Object.DestroyImmediate(layout);
                Object.DestroyImmediate(canvas);
            }
        }
    }
}