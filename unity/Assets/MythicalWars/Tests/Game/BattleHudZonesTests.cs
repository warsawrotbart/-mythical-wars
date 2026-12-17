using System.Linq;
using MythicalWars.Engine.Battle;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Game.Tests
{
    public sealed class BattleHudZonesTests
    {
        private const string Root = "Assets/MythicalWars/";

        private static void Set<T>(T instance, string name, object value) =>
            typeof(T).GetProperty(name).SetValue(instance, value);

        [Test]
        public void EditedHandsAndRowsMoveCopiesAndGameplayAnchors()
        {
            BattleHudPreview.ConfigureFonts(
                AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/CormorantSC-Bold.ttf"),
                AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/AlegreyaSans-Bold.ttf"),
                AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/AlegreyaSans-Bold.ttf"));
            var art = AssetDatabase.LoadAssetAtPath<BattleArt>(Root + "Art/BattleArt.asset");
            var canvas = new GameObject("Test HUD zones", typeof(RectTransform), typeof(Canvas));
            var layout = ScriptableObject.CreateInstance<BattleHudLayout>();
            try
            {
                var stage = Ui.Rect("Stage", canvas.transform, 0, 0, Ui.Width, Ui.Height);
                var board = Ui.Rect("Board", stage, 0, 0, Ui.Width, Ui.Height);
                var hand = Ui.Rect("Hand", stage, 0, 0, Ui.Width, Ui.Height);
                var table = new BattleTable(board, hand, art);
                var hit = Ui.Rect("Row click area", stage, 350, 530, 1220, 200);
                table.PlaceOwnRowHitArea(hit);
                Assert.That(table.HandCenter(0), Is.EqualTo(new Vector2(960, -1084)));
                Assert.That(table.HandCenter(1), Is.EqualTo(new Vector2(960, 20)));
                Assert.That(table.PlayAboveHand, Is.EqualTo(-750f));
                Assert.That(hit.anchoredPosition, Is.EqualTo(new Vector2(960, -630)));
                var sides = new[] { new SideSnapshot(), new SideSnapshot() };
                var minion = new MinionSnapshot();
                Set(minion, nameof(minion.Uid), "own-first");
                var minion2 = new MinionSnapshot();
                Set(minion2, nameof(minion2.Uid), "own-second");
                Set(sides[0], nameof(SideSnapshot.Board), new[] { minion, minion2 });
                var snapshot = new BattleSnapshot();
                Set(snapshot, nameof(snapshot.Sides), sides);
                var originalMinion = table.Place(snapshot, 0, "own-first");
                Assert.That(originalMinion, Is.EqualTo(new Vector2(875, -635.5f)));
                layout.SetEntries(new[]
                {
                    new BattleHudLayout.Entry { Key = "hand-0", Offset = new Vector2(45, 50), Scale = new Vector2(.8f, .8f) },
                    new BattleHudLayout.Entry { Key = "row-0", Offset = new Vector2(95, -60), Scale = new Vector2(.7f, 1.1f) }
                });
                layout.Apply(table.LayoutHandles);
                table.PlaceOwnRowHitArea(hit);
                Assert.That(table.HandCenter(0), Is.EqualTo(new Vector2(1005, -1034)));
                Assert.That(table.HandCenter(1), Is.EqualTo(new Vector2(960, 20)));
                Assert.That(table.HandPoint(0, new Vector2(300, 75)), Is.EqualTo(new Vector2(1245, -974)));
                Assert.That(table.PlayAboveHand, Is.EqualTo(-766.8f).Within(.02f));
                Assert.That(table.InOwnTargetedRow(-690), Is.True);
                Assert.That(table.InOwnTargetedRow(-550), Is.False);
                Assert.That(hit.anchoredPosition.x, Is.EqualTo(1055));
                Assert.That(hit.sizeDelta.x, Is.EqualTo(854).Within(.01f));
                Assert.That(hit.sizeDelta.y, Is.EqualTo(220).Within(.01f));
                Assert.That(table.Place(snapshot, 0, "own-first").x, Is.EqualTo(995.5f).Within(.02f));

                var preview = Ui.Rect("Scene preview", stage, 0, 0, Ui.Width, Ui.Height);
                BattleHudPreview.Build(preview, art, night: true);
                var handles = BattleHudPreview.Handles(preview);
                Assert.That(handles.Count, Is.GreaterThanOrEqualTo(128));
                var visualRow = handles.Single(h => h.Key == "row-0").Rect;
                var visualHand = handles.Single(h => h.Key == "hand-0").Rect;
                Assert.That(visualRow.GetComponentsInChildren<MinionView>().Length, Is.GreaterThan(0));
                Assert.That(visualHand.GetComponentsInChildren<CardView>().Length, Is.GreaterThan(0));
                var sample = visualRow.GetComponentInChildren<MinionView>().Rect;
                var before = preview.InverseTransformPoint(sample.position);
                visualRow.anchoredPosition += new Vector2(100, 40);
                var after = preview.InverseTransformPoint(sample.position);
                Assert.That(Vector2.Distance(after - before, new Vector2(100, 40)), Is.LessThan(.05f));
            }
            finally
            {
                Object.DestroyImmediate(layout);
                Object.DestroyImmediate(canvas);
            }
        }
    }
}