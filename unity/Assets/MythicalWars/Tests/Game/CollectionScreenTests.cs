using System.Collections;
using System.IO;
using System.Linq;
using MythicalWars.Engine.Cards;
using MythicalWars.Engine.Saves;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MythicalWars.Game.Tests
{
    public sealed class CollectionScreenTests
    {
        private const string Root = "Assets/MythicalWars/";

        [UnityTest]
        public IEnumerator HeroGalleryScrollsAndCardZoomUsesFilteredOrder()
        {
            yield return new EnterPlayMode();
            var title = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/CormorantSC-Bold.ttf");
            var text = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/AlegreyaSans-Bold.ttf");
            Ui.UseFonts(title, text, text);
            var art = AssetDatabase.LoadAssetAtPath<BattleArt>(Root + "Art/BattleArt.asset");
            var data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Data/card-data.json").text);
            var root = new GameObject("Collection test", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            var eventSystem = new GameObject("Collection input", typeof(EventSystem));
            try
            {
                var stage = Ui.Rect("Stage", root.transform, 0, 0, Ui.Width, Ui.Height);
                var store = new SaveStore(Path.Combine(Path.GetTempPath(), System.Guid.NewGuid().ToString("N")));
                CollectionScreen.Show(stage, art, data, store, () => { });
                var heroesTab = CardLocalization.Text("Герои", "Героі", "Bohaterowie", "Heroes");
                stage.Find(heroesTab).GetComponent<Button>().onClick.Invoke();

                var gallery = stage.Find("Heroes page/Hero gallery");
                var scroll = gallery.GetComponent<ScrollRect>();
                var tiles = scroll.content.Cast<Transform>().ToArray();
                Assert.That(gallery.GetComponent<RectMask2D>(), Is.Not.Null);
                Assert.That(tiles.Count(t => t.Find("Hero name").GetComponent<TextMeshProUGUI>().text == CardLocalization.YaromirName), Is.EqualTo(1));
                Assert.That(data.Decks.Count(d => d.DeckId == "D_YAROMIR_START" || d.DeckId == "D_YAROMIR_TEST"), Is.EqualTo(2));
                Assert.That(tiles.Any(t => t.Find("Ability icon 0") != null && t.Find("Ability icon 1") != null), Is.True);
                Assert.That(tiles.Select(t => ((RectTransform)t).anchoredPosition.x).Distinct().Count(), Is.EqualTo(3));

                Canvas.ForceUpdateCanvases();
                var start = scroll.content.anchoredPosition.y;
                ExecuteEvents.ExecuteHierarchy(tiles[0].gameObject, new PointerEventData(eventSystem.GetComponent<EventSystem>())
                    { scrollDelta = new Vector2(0, -20) }, ExecuteEvents.scrollHandler);
                yield return null;
                Assert.That(scroll.content.anchoredPosition.y, Is.GreaterThan(start));
                Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(0f).Within(.02f));
                var lastTile = (RectTransform)tiles.Last();
                Assert.That(lastTile.anchoredPosition.y + scroll.content.anchoredPosition.y - lastTile.rect.height / 2,
                    Is.GreaterThanOrEqualTo(-scroll.viewport.rect.height));

                var yaromir = tiles.Single(t => t.Find("Hero name").GetComponent<TextMeshProUGUI>().text == CardLocalization.YaromirName);
                yaromir.GetComponent<Button>().onClick.Invoke();
                yield return null;
                var details = stage.Find("Heroes page/Hero details");
                Assert.That(details.Find("Hero name").GetComponent<TextMeshProUGUI>().text, Is.EqualTo(CardLocalization.YaromirName));
                Assert.That(details.Find("Power panel/Power name").GetComponent<TextMeshProUGUI>().text, Does.Contain(" · 1 "));
                Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(0f).Within(.02f));
                var cardsTab = CardLocalization.Text("Карты", "Карты", "Karty", "Cards");
                stage.Find(cardsTab).GetComponent<Button>().onClick.Invoke();
                var cardsPage = stage.Find("Cards page");
                const string query = "knz-00";
                cardsPage.Find("Search").GetComponent<TMP_InputField>().text = query;
                var filtered = data.Cards.OrderBy(card => card, DeckRules.Order)
                    .Where(card => (CardLocalization.Title(card) + " " + card.CardId + " " + (card.Keywords ?? "")).ToLowerInvariant().Contains(query)).ToArray();
                Assert.That(filtered.Length, Is.GreaterThan(2));
                cardsPage.Find("Grid").GetComponentsInChildren<PointerRelay>()[0].Clicked.Invoke();
                var zoom = stage.Find("Zoom");
                var window = zoom.Find("Window");
                var previous = window.Find("Previous card").GetComponent<Button>();
                var next = window.Find("Next card").GetComponent<Button>();
                string VisibleId() => window.Cast<Transform>().Single(t => t.name == "Card preview" && t.gameObject.activeSelf)
                    .Find("Id").GetComponent<TextMeshProUGUI>().text;
                void Click(Button button) => button.OnPointerClick(new PointerEventData(eventSystem.GetComponent<EventSystem>())
                    { button = PointerEventData.InputButton.Left });

                Assert.That(previous.interactable, Is.False);
                Assert.That(VisibleId(), Is.EqualTo(filtered[0].CardId));
                Click(previous);
                Assert.That(VisibleId(), Is.EqualTo(filtered[0].CardId));
                Click(next);
                Assert.That(stage.Find("Zoom"), Is.SameAs(zoom));
                Assert.That(VisibleId(), Is.EqualTo(filtered[1].CardId));
                Click(previous);
                Assert.That(VisibleId(), Is.EqualTo(filtered[0].CardId));
                for (var i = 1; i < filtered.Length; i++)
                    Click(next);
                Assert.That(next.interactable, Is.False);
                Assert.That(VisibleId(), Is.EqualTo(filtered.Last().CardId));
                Click(next);
                Assert.That(VisibleId(), Is.EqualTo(filtered.Last().CardId));
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(eventSystem);
            }
            yield return new ExitPlayMode();
        }
    }
}