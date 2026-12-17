using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game.Tests
{
    public sealed class HeroHudLayoutTests
    {
        private const string Root = "Assets/MythicalWars/";

        private static Rect Bounds(Transform element, RectTransform stage)
        {
            var corners = new Vector3[4];
            ((RectTransform)element).GetWorldCorners(corners);
            var low = stage.InverseTransformPoint(corners[0]);
            var high = stage.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }

        private static void Set(SideSnapshot side, string property, object value) =>
            typeof(SideSnapshot).GetProperty(property).SetValue(side, value);

        [Test]
        public void BothBattleHeroesKeepHealthArmorAbilityAndWeaponSeparate()
        {
            var title = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/CormorantSC-Bold.ttf");
            var font = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/AlegreyaSans-Bold.ttf");
            Ui.UseFonts(title, font, font);
            var art = AssetDatabase.LoadAssetAtPath<BattleArt>(Root + "Art/BattleArt.asset");
            var canvas = new GameObject("Battle HUD verification", typeof(RectTransform), typeof(Canvas));
            try
            {
                var stage = Ui.Rect("Stage", canvas.transform, 0, 0, Ui.Width, Ui.Height);
                var board = Ui.Rect("Board", stage, 0, 0, Ui.Width, Ui.Height);
                var table = new BattleTable(board, board, art);
                for (var owner = 0; owner <= 1; owner++)
                {
                    var hero = table.Hero(owner);
                    var side = new SideSnapshot();
                    Set(side, nameof(side.Class), owner == 0 ? CardClass.Warrior : CardClass.Warlock);
                    Set(side, nameof(side.HeroName), owner == 0 ? CardLocalization.YaromirName : "");
                    Set(side, nameof(side.Health), 30);
                    Set(side, nameof(side.Armor), 12);
                    Set(side, nameof(side.TemporaryHeroAttack), 2);
                    Set(side, nameof(side.PermanentHeroAttack), 1);
                    Set(side, nameof(side.WeaponCardId), "CHR-019");
                    Set(side, nameof(side.WeaponAttack), 3);
                    Set(side, nameof(side.WeaponDurability), 2);
                    Set(side, nameof(side.PowerCost), 2);
                    Set(side, nameof(side.PowerId), owner == 0 ? HeroPowerId.YaromirShield : HeroPowerId.WarlockDrain);
                    hero.Show(side, 4, null, null);
                    Canvas.ForceUpdateCanvases();

                    var healthSlot = hero.Body.Find("Health badge");
                    var armorSlot = hero.Body.Find("Armor");
                    var attackSlot = hero.Body.Find("Hero attack");
                    var weapon = hero.Body.Find("Weapon");
                    var portrait = Bounds(hero.Body.Find("Frame"), stage);
                    var health = Bounds(healthSlot, stage);
                    var armor = Bounds(armorSlot, stage);
                    var attack = Bounds(attackSlot, stage);
                    var weaponFrame = Bounds(weapon.Find("Frame"), stage);
                    var power = Bounds(hero.Rect.Find("PowerFrame"), stage);
                    var durability = Bounds(weapon.Find("Durability"), stage);
                    Assert.That(healthSlot.Find("Health").GetComponent<TextMeshProUGUI>().text, Is.EqualTo("30"));
                    Assert.That(armorSlot.Find("ArmorValue").GetComponent<TextMeshProUGUI>().text, Is.EqualTo("12"));
                    Assert.That(attackSlot.Find("Attack value").GetComponent<TextMeshProUGUI>().text, Is.EqualTo("3"));
                    Assert.That(weapon.gameObject.activeSelf && armorSlot.gameObject.activeSelf && attackSlot.gameObject.activeSelf, Is.True);
                    Assert.That(health.width, Is.EqualTo(health.height).Within(.01f));
                    Assert.That(armor.center.x, Is.EqualTo(health.center.x).Within(.01f));
                    Assert.That(armor.yMin - health.yMax, Is.GreaterThanOrEqualTo(5f));
                    Assert.That(health.center.x, Is.GreaterThan(portrait.center.x));
                    Assert.That(attack.center.x, Is.LessThan(portrait.center.x));
                    Assert.That(attack.center.y, Is.EqualTo(health.center.y).Within(.01f));
                    Assert.That(power.xMin - portrait.xMax, Is.InRange(0f, 4f));
                    Assert.That(portrait.xMin - weaponFrame.xMax, Is.InRange(-2f, 4f));
                    Assert.That(power.center.y, Is.EqualTo(weaponFrame.center.y).Within(.01f));
                    var elements = new[] { health, armor, attack, weaponFrame, power, durability };
                    for (var i = 0; i < elements.Length; i++)
                    {
                        Assert.That(elements[i].xMin >= -Ui.Width / 2 && elements[i].xMax <= Ui.Width / 2, Is.True);
                        Assert.That(elements[i].yMin >= -Ui.Height / 2 && elements[i].yMax <= Ui.Height / 2, Is.True);
                        for (var j = i + 1; j < elements.Length; j++)
                        {
                            if (i == 3 && j == 5) continue; // durability belongs to its own weapon frame
                            Assert.That(elements[i].Overlaps(elements[j]), Is.False, $"Seat {owner}, HUD elements {i} and {j}");
                        }
                    }
                    var originForPower = stage.InverseTransformPoint(hero.Rect.Find("PowerFrame").position);
                    var originForWeapon = stage.InverseTransformPoint(weapon.Find("Frame").position);
                    Assert.That(hero.PowerAt.x, Is.EqualTo(originForPower.x + Ui.Width / 2).Within(.01f));
                    Assert.That(hero.PowerAt.y, Is.EqualTo(originForPower.y - Ui.Height / 2).Within(.01f));
                    Assert.That(hero.WeaponAt.x, Is.EqualTo(originForWeapon.x + Ui.Width / 2).Within(.01f));
                    Assert.That(hero.WeaponAt.y, Is.EqualTo(originForWeapon.y - Ui.Height / 2).Within(.01f));
                    Set(side, nameof(side.Armor), 0);
                    Set(side, nameof(side.TemporaryHeroAttack), 0);
                    Set(side, nameof(side.PermanentHeroAttack), 0);
                    Set(side, nameof(side.WeaponCardId), null);
                    hero.Show(side, 4, null, null);
                    Assert.That(weapon.gameObject.activeSelf || armorSlot.gameObject.activeSelf || attackSlot.gameObject.activeSelf, Is.False);
                }
            }
            finally
            {
                Object.DestroyImmediate(canvas);
            }
        }
    }
}