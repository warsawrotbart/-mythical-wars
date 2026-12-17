using System.Collections;
using System.Linq;
using System.Reflection;
using MythicalWars.Engine.Battle;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.TestTools;

namespace MythicalWars.Game.Tests
{
    public sealed class ShishRoadTests
    {
        [UnityTest]
        public IEnumerator RoadStartsShishAndReturnsToSameSpot()
        {
            EditorSceneManager.OpenScene("Assets/MythicalWars/Scenes/Boot.unity");
            yield return new EnterPlayMode();
            var app = Object.FindFirstObjectByType<GameBootstrap>();
            Assert.That(app, Is.Not.Null);
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var stage0 = (RectTransform)typeof(GameBootstrap).GetField("_stage", flags).GetValue(app);
            var story = stage0.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "Story" || b.transform.parent.name == "Story");
            if (story != null) story.onClick.Invoke();
            else typeof(GameBootstrap).GetMethod("ShowStory", flags).Invoke(app, null);
            Assert.That(stage0.Find("Story"), Is.Not.Null, "The real main menu opens story selection");
            typeof(GameBootstrap).GetMethod("ClearStage", flags).Invoke(app, null);
            app.StartCoroutine((IEnumerator)typeof(GameBootstrap).GetMethod("LoadRoute", flags)
                .Invoke(app, new object[] { false, false, false }));
            var loadDeadline = Time.realtimeSinceStartup + 25f;
            while (Time.realtimeSinceStartup < loadDeadline && stage0.Find("CampaignRouteHUD") == null)
                yield return null;
            var road = Object.FindFirstObjectByType<HamletPrototype>();
            Assert.That(road, Is.Not.Null, "New editable world is loaded from the story entry");
            Assert.That(road.gameObject.scene.name, Is.EqualTo("Belchitsy_Prototype"));
            Assert.That(stage0.Find("CampaignRouteHUD"), Is.Not.Null);
            var progress = (HamletRouteProgress)typeof(GameBootstrap).GetField("_routeProgress", flags).GetValue(app);
            var net = Object.FindFirstObjectByType<HamletRoadNetwork>();
            Assert.That(net.bridgeDecks.Length, Is.EqualTo(2), "Village and city exit are the only crossings");
            Transform Point(string id) => net.routePoints.Single(t => t.name.StartsWith(id + " · "));
            void WalkTo(Vector3 point)
            {
                Assert.That(road.Go(point), Is.True, "Unreachable point " + point);
                for(int i=0; i<1100 && road.Moving; i++) road.Tick(.35f);
                Assert.That(Vector3.Distance(road.Position, point), Is.LessThan(.25f));
            }
            Assert.That(road.Go(Point("Q015").position), Is.False, "Cannot skip the early events");
            Assert.IsFalse(net.routePoints.Any(t => t.name.StartsWith("MERCHANT · ")), "No merchant stop before the bridge");
            WalkTo(Point("BEAST").position); progress.Complete("BEAST");
            WalkTo(Point("CAMP").position); progress.Complete("CAMP");
            var bandits = Point("Q015").position;
            WalkTo(bandits);
            yield return null;
            typeof(GameBootstrap).GetMethod("BeginWorldBattle", flags).Invoke(app, new object[] { "Q015" });
            BattleScreen battle = null;
            var timeout = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < timeout && battle == null)
            {
                yield return null;
                battle = Object.FindFirstObjectByType<BattleScreen>();
            }
            Assert.That(battle, Is.Not.Null);
            var e = (BattleEngine)typeof(BattleScreen).GetField("_engine", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(battle);
            Assert.That(e.State.Players[1].HeroProfile, Is.EqualTo(BattleEngine.ShishProfile));
            Assert.That(e.State.Players[1].HeroName, Is.EqualTo("Шиш"));
            var bootstrap = Object.FindFirstObjectByType<GameBootstrap>();
            var art = (BattleArt)typeof(GameBootstrap).GetField("_art", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(bootstrap);
            var cardView = typeof(GameBootstrap).Assembly.GetType("MythicalWars.Game.CardView");
            var makeCard = cardView.GetMethod("Create", BindingFlags.Static | BindingFlags.Public);
            var stage = (RectTransform)typeof(GameBootstrap).GetField("_stage", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(bootstrap);
            var fieldInfo = typeof(BattleScreen).GetField("_field", BindingFlags.Instance | BindingFlags.NonPublic);
            var field = fieldInfo.GetValue(battle);
            var showDeck = field.GetType().GetMethod("ShowDeck", BindingFlags.Instance | BindingFlags.NonPublic);
            for (var owner = 0; owner <= 1; owner++)
            {
                var pile = (RectTransform)stage.Find("Deck pile " + owner);
                var stack = (RectTransform)pile.Find("Deck card stack");
                Assert.That(stack, Is.Not.Null, "The deck stack has its own layout handle.");
                var front = (RectTransform)stack.Find("Front card");
                var plaque = (RectTransform)pile.Find("Deck count plaque");
                var label = plaque.Find("Cards remaining").GetComponent<TMPro.TextMeshProUGUI>();
                var counterFrame = plaque.GetComponent<UnityEngine.UI.Image>();
                Assert.That(counterFrame.sprite, Is.SameAs(art["Board/end_turn"]));
                Assert.That(counterFrame.raycastTarget, Is.False);
                Assert.That(plaque.sizeDelta.x, Is.EqualTo(plaque.sizeDelta.y));
                Assert.That(label.rectTransform.anchoredPosition.x, Is.EqualTo(plaque.sizeDelta.x / 2f));
                var edge = stack.Find("Deck edge 4").GetComponent<UnityEngine.UI.Image>();
                var plaqueCentre = pile.InverseTransformPoint(plaque.position);
                var frontCentre = pile.InverseTransformPoint(front.position);
                Assert.That(plaqueCentre.x, Is.EqualTo(frontCentre.x).Within(.02f));
                var corners = new Vector3[4];
                plaque.GetWorldCorners(corners);
                var plaqueTop = pile.InverseTransformPoint(corners[1]).y;
                front.GetWorldCorners(corners);
                var cardBottom = pile.InverseTransformPoint(corners[0]).y;
                Assert.That(plaqueTop, Is.LessThan(cardBottom));
                Assert.That(-pile.anchoredPosition.y + pile.sizeDelta.y / 2f, Is.LessThanOrEqualTo(1080));
                showDeck.Invoke(field, new object[] { owner, 30 });
                Assert.That(label.text, Is.EqualTo("30"));
                Assert.That(front.GetComponent<UnityEngine.UI.Image>().enabled && edge.enabled);
                showDeck.Invoke(field, new object[] { owner, 1 });
                Assert.That(label.text, Is.EqualTo("1"));
                Assert.That(front.GetComponent<UnityEngine.UI.Image>().enabled && !edge.enabled);
                showDeck.Invoke(field, new object[] { owner, 0 });
                Assert.That(label.text, Is.EqualTo("0"));
                Assert.That(front.GetComponent<UnityEngine.UI.Image>().enabled, Is.False);
                showDeck.Invoke(field, new object[] { owner, e.Snapshot().Sides[owner].Deck });
            }
            var resourceHint = stage.Find("Resource hint");
            var hintTitle = resourceHint.Find("Title").GetComponent<TMPro.TextMeshProUGUI>();
            var hintBody = resourceHint.Find("Explanation").GetComponent<TMPro.TextMeshProUGUI>();
            Assert.That(resourceHint.gameObject.activeSelf, Is.False);
            foreach (var graphic in resourceHint.GetComponentsInChildren<Graphic>(true))
                Assert.That(graphic.raycastTarget, Is.False);
            var showSide = field.GetType().GetMethod("ShowSide", BindingFlags.Instance | BindingFlags.NonPublic);
            var pointer = new PointerEventData(EventSystem.current);
            for (var owner = 0; owner <= 1; owner++)
            {
                var graveyard = stage.Find("Graveyard " + owner);
                var corpses = stage.Find("Corpses " + owner);
                Assert.That(graveyard.Find("Icon").GetComponent<Image>().sprite, Is.Not.Null);
                Assert.That(corpses.Find("Icon").GetComponent<Image>().sprite, Is.SameAs(art["Board/deathrattle"]));
                Assert.That(graveyard.GetComponent<Image>().raycastTarget, Is.True);
                Assert.That(corpses.GetComponent<Image>().raycastTarget, Is.True);
                var gravesLabel = graveyard.Find("Count").GetComponent<TMPro.TextMeshProUGUI>();
                var corpsesLabel = corpses.Find("Count").GetComponent<TMPro.TextMeshProUGUI>();
                Assert.That(gravesLabel.text, Is.EqualTo("0"));
                Assert.That(corpsesLabel.text, Is.EqualTo("0"));
                var side = e.Snapshot().Sides[owner];
                typeof(SideSnapshot).GetProperty(nameof(SideSnapshot.Graveyard)).SetValue(side, 12);
                typeof(SideSnapshot).GetProperty(nameof(SideSnapshot.Corpses)).SetValue(side, 2);
                showSide.Invoke(field, new object[] { side, owner });
                Assert.That(gravesLabel.text, Is.EqualTo("12"));
                Assert.That(corpsesLabel.text, Is.EqualTo("2"));
                ExecuteEvents.Execute(graveyard.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
                Assert.That(resourceHint.gameObject.activeSelf, Is.True);
                var graveTitle = hintTitle.text;
                var graveBody = hintBody.text;
                Assert.That(graveTitle, Is.Not.Empty);
                Assert.That(graveBody, Is.Not.Empty);
                ExecuteEvents.Execute(graveyard.gameObject, pointer, ExecuteEvents.pointerExitHandler);
                Assert.That(resourceHint.gameObject.activeSelf, Is.False);
                ExecuteEvents.Execute(corpses.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
                Assert.That(resourceHint.gameObject.activeSelf, Is.True);
                Assert.That(hintTitle.text, Is.Not.Empty.And.Not.EqualTo(graveTitle));
                Assert.That(hintBody.text, Is.Not.Empty.And.Not.EqualTo(graveBody));
                ExecuteEvents.Execute(corpses.gameObject, pointer, ExecuteEvents.pointerExitHandler);
                Assert.That(resourceHint.gameObject.activeSelf, Is.False);
                showSide.Invoke(field, new object[] { e.Snapshot().Sides[owner], owner });
            }
            int checkedFaces = 0;
            foreach (var id in e.State.Cards.Keys)
            {
                if (!id.StartsWith("ROG-") && id != "TKN-023" && id != "TKN-024") continue;
                var sprite = art.Find("Illustrations/" + id);
                Assert.That(sprite, Is.Not.Null, id);
                var view = (Component)makeCard.Invoke(null, new object[] { stage, art, id, "face-" + id, 176f, null });
                var layered = view.transform.Find("Layered face");
                Assert.That(layered, Is.Not.Null, id);
                var picture = layered.Find("Illustration").GetComponent<UnityEngine.UI.RawImage>();
                var frame = layered.Find("frame").GetComponent<UnityEngine.UI.Image>();
                var ribbon = layered.Find("ribbon").GetComponent<UnityEngine.UI.Image>();
                Assert.That(picture.enabled && picture.texture == sprite.texture, Is.True, id);
                Assert.That(frame.enabled && frame.sprite != null, Is.True, id + " must not draw an opaque fallback");
                Assert.That(frame.material.GetFloat("_MatteGray"), Is.EqualTo(4f), id);
                Assert.That((Color32)ribbon.color, Is.EqualTo(new Color32(0x49, 0x35, 0x21, 0xff)), id);
                Object.Destroy(view.gameObject);
                checkedFaces++;
            }
            Assert.That(checkedFaces, Is.EqualTo(18));
            typeof(GameBootstrap).GetMethod("EndWorldBattle", flags).Invoke(bootstrap, new object[] { true });
            timeout = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < timeout && (!progress.Has("Q015") || !road.enabled)) yield return null;
            Assert.That(progress.Has("Q015"), Is.True);
            Assert.That(road.enabled, Is.True);
            Assert.That(Vector3.Distance(road.Position,bandits), Is.LessThan(.1f));
            WalkTo(Point("Q000").position);
            Assert.That(road.Go(Point("Q005").position), Is.False, "No exit to the city's bridge before defense");
            progress.Complete("Q000");
            WalkTo(net.bridgeDecks[1].position - Vector3.up * net.bridgeDecks[1].position.y);
            WalkTo(Point("Q010").position); progress.Complete("Q010");
            Assert.That(road.Go(Point("Q040").position), Is.False, "Both town quests lock the main road");
            WalkTo(Point("Q005").position); progress.Complete("Q005");
            WalkTo(Point("Q040").position); progress.Complete("Q040");
            Assert.That(road.Go(Point("Q080").position), Is.False, "The pink road cannot be entered from the main route");
            WalkTo(Point("Q030").position); progress.Complete("Q030");
            WalkTo(Point("Q050").position); progress.Complete("Q050");
            WalkTo(Point("Q080").position); progress.Complete("Q080");
            var join = net.segments.Single(e=>e.oneWay).end;
            WalkTo(join);
            yield return new ExitPlayMode();
        }
    }
}
