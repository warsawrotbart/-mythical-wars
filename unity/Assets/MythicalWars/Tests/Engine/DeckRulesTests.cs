using System.Collections.Generic;
using System.IO;
using System.Linq;
using MythicalWars.Engine.Cards;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Engine.Tests
{
    // DeckRules must repeat deck-model.js word for word: tests/fixtures/unity_deck_rules.json is written by the web.
    public sealed class DeckRulesTests
    {
        private static readonly string[] Extra = { "Нейтральная", "" };

        private CardData _data;
        private JObject _cases;

        [OneTimeSetUp]
        public void Load()
        {
            _data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/MythicalWars/Data/card-data.json").text);
            _cases = JObject.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "../../tests/fixtures/unity_deck_rules.json")));
        }

        [Test]
        public void FixtureFormat()
        {
            Assert.That((string)_cases["format"], Is.EqualTo("mythical-wars-deck-rules-cases"));
            Assert.That((int)_cases["version"], Is.EqualTo(1));
        }

        [Test]
        public void ClassesAreTheWebOnes()
        {
            Assert.That(DeckRules.Classes, Is.EqualTo(_cases["classes"].Select(cls => (string)cls).ToArray()));
            Assert.That(DeckRules.DeckSize, Is.EqualTo(30));
        }

        [Test]
        public void CopyLimitAndClassOfEveryCard()
        {
            var cards = (JArray)_cases["cards"];
            Assert.That(cards.Count, Is.EqualTo(167));
            Assert.That(cards.Select(card => (string)card["cardId"]), Is.EqualTo(_data.Cards.Select(card => card.CardId)));
            var classes = DeckRules.Classes.Concat(Extra).ToArray();
            var failures = new List<string>();
            foreach (var item in cards)
            {
                var card = _data.CardsById[(string)item["cardId"]];
                var limit = DeckRules.CopyLimit(card);
                if (limit != (int)item["copyLimit"])
                    failures.Add($"{card.CardId}: copy limit {limit}, web {item["copyLimit"]}");
                var allowed = classes.Where(cls => DeckRules.AllowedForClass(card, cls)).ToArray();
                var expected = item["allowed"].Select(cls => (string)cls).ToArray();
                if (!allowed.SequenceEqual(expected))
                    failures.Add($"{card.CardId}: allowed [{string.Join(", ", allowed)}], web [{string.Join(", ", expected)}]");
            }
            Assert.That(failures, Is.Empty);
        }

        [Test]
        public void CollectionOrder()
        {
            var expected = _cases["order"].Select(id => (string)id).ToArray();
            Assert.That(expected.Length, Is.EqualTo(167));
            Assert.That(_data.Cards.OrderBy(card => card, DeckRules.Order).Select(card => card.CardId), Is.EqualTo(expected));
            // The order must not depend on where the sort starts.
            Assert.That(_data.Cards.Reverse().OrderBy(card => card, DeckRules.Order).Select(card => card.CardId), Is.EqualTo(expected));
        }

        [Test]
        public void EveryCheck()
        {
            var checks = (JArray)_cases["checks"];
            Assert.That(checks.Count, Is.EqualTo(94));
            var failures = new List<string>();
            foreach (var item in checks)
            {
                var check = DeckRules.Check((string)item["classId"], Counts(item), _data);
                var name = (string)item["name"];
                if (check.Ok != (bool)item["ok"])
                    failures.Add($"{name}: ok {check.Ok}, web {item["ok"]}");
                if (check.Total != (int)item["total"])
                    failures.Add($"{name}: total {check.Total}, web {item["total"]}");
                Compare(failures, name, "errors", check.Errors, item["errors"]);
                Compare(failures, name, "warnings", check.Warnings, item["warnings"]);
            }
            Assert.That(failures, Is.Empty);
        }

        [Test]
        public void DataDecksCheckAsInTheWeb()
        {
            Assert.That(_data.Decks.Count, Is.EqualTo(5));
            foreach (var deck in _data.Decks)
            {
                var item = _cases["checks"].Single(check => (string)check["name"] == deck.DeckId);
                var check = DeckRules.Check(deck, _data);
                Assert.That(check.Ok, Is.EqualTo((bool)item["ok"]), deck.DeckId);
                Assert.That(check.Total, Is.EqualTo((int)item["total"]), deck.DeckId);
                Assert.That(check.Errors, Is.EqualTo(item["errors"].Select(text => (string)text).ToArray()), deck.DeckId);
                Assert.That(check.Warnings, Is.EqualTo(item["warnings"].Select(text => (string)text).ToArray()), deck.DeckId);
            }
        }

        [Test]
        public void EveryAdd()
        {
            var adds = (JArray)_cases["adds"];
            Assert.That(adds.Count, Is.EqualTo(522));
            var failures = new List<string>();
            foreach (var item in adds)
            {
                var reason = DeckRules.AddRefusal((string)item["classId"], Counts(item), (string)item["cardId"], _data);
                if (reason != (string)item["reason"])
                    failures.Add($"{item["name"]}: «{reason}», web «{item["reason"]}»");
            }
            Assert.That(failures, Is.Empty);
        }

        [Test]
        public void TotalSkipsNegativeCounts()
        {
            Assert.That(DeckRules.Total(new[] { new DeckEntry("A", 2), new DeckEntry("B", -1), new DeckEntry("C", 0) }), Is.EqualTo(2));
            Assert.That(DeckRules.Total(new DeckEntry[0]), Is.EqualTo(0));
        }

        [Test]
        public void WithAddedAppendsANewEntry()
        {
            var cards = DeckRules.WithAdded(new[] { new DeckEntry("A", 1), new DeckEntry("B", 2) }, "C");
            Assert.That(Show(cards), Is.EqualTo(new[] { "A×1", "B×2", "C×1" }));
        }

        [Test]
        public void WithAddedCountsInPlace()
        {
            var source = new[] { new DeckEntry("A", 1), new DeckEntry("B", 1), new DeckEntry("C", 1) };
            var cards = DeckRules.WithAdded(source, "B");
            Assert.That(Show(cards), Is.EqualTo(new[] { "A×1", "B×2", "C×1" }));
            Assert.That(Show(source), Is.EqualTo(new[] { "A×1", "B×1", "C×1" }), "the source list stays as it was");
        }

        [Test]
        public void WithRemovedCountsInPlace()
        {
            var cards = DeckRules.WithRemoved(new[] { new DeckEntry("A", 1), new DeckEntry("B", 2), new DeckEntry("C", 1) }, "B");
            Assert.That(Show(cards), Is.EqualTo(new[] { "A×1", "B×1", "C×1" }));
        }

        [Test]
        public void WithRemovedDropsTheEntryAtZero()
        {
            var source = new[] { new DeckEntry("A", 1), new DeckEntry("B", 1), new DeckEntry("C", 1) };
            var cards = DeckRules.WithRemoved(source, "B");
            Assert.That(Show(cards), Is.EqualTo(new[] { "A×1", "C×1" }));
            Assert.That(Show(source), Is.EqualTo(new[] { "A×1", "B×1", "C×1" }), "the source list stays as it was");
        }

        [Test]
        public void WithRemovedOfAMissingCardChangesNothing()
        {
            var cards = DeckRules.WithRemoved(new[] { new DeckEntry("A", 1) }, "B");
            Assert.That(Show(cards), Is.EqualTo(new[] { "A×1" }));
        }

        // The current data has no card without stats or cost, so these reasons come from synthetic cards.
        [Test]
        public void CreatureWithoutStats()
        {
            var data = Synthetic(Card.Replace("\"attack\":2", "\"attack\":null"));
            // Text of deck-model.js:65.
            Assert.That(DeckRules.Check("Воин", Single, data).Errors,
                Is.EqualTo(new[] { "В колоде должно быть ровно 30 карт. Сейчас: 1.", "N: не заполнены атака или здоровье." }));
            data = Synthetic(Card.Replace("\"health\":3", "\"health\":null"));
            Assert.That(DeckRules.Check("Воин", Single, data).Errors.Last(), Is.EqualTo("N: не заполнены атака или здоровье."));
        }

        [Test]
        public void WeaponWithoutStats()
        {
            var weapon = Card.Replace("\"cardType\":\"creature\"", "\"cardType\":\"weapon\"").Replace("\"health\":3", "\"health\":null");
            Assert.That(DeckRules.Check("Воин", Single, Synthetic(weapon.Replace("\"durability\":null", "\"durability\":2"))).Errors,
                Is.EqualTo(new[] { "В колоде должно быть ровно 30 карт. Сейчас: 1." }));
            // Text of deck-model.js:67.
            Assert.That(DeckRules.Check("Воин", Single, Synthetic(weapon)).Errors,
                Is.EqualTo(new[] { "В колоде должно быть ровно 30 карт. Сейчас: 1.", "N: не заполнены атака или прочность." }));
            Assert.That(DeckRules.Check("Воин", Single, Synthetic(weapon.Replace("\"attack\":2", "\"attack\":null")
                .Replace("\"durability\":null", "\"durability\":2"))).Errors.Last(), Is.EqualTo("N: не заполнены атака или прочность."));
        }

        [Test]
        public void CardWithoutCost()
        {
            var data = Synthetic(Card.Replace("\"costValue\":1", "\"costValue\":null"));
            // Text of deck-model.js:69.
            Assert.That(DeckRules.Check("Воин", Single, data).Errors,
                Is.EqualTo(new[] { "В колоде должно быть ровно 30 карт. Сейчас: 1.", "N: отсутствует стоимость." }));
        }

        private static readonly DeckEntry[] Single = { new DeckEntry("KNZ-001", 1) };

        private const string Card =
            "{\"cardId\":\"KNZ-001\",\"name\":\"N\",\"cardType\":\"creature\",\"classId\":\"Воин\",\"rarityId\":\"common\",\"costType\":\"mana\"," +
            "\"costValue\":1,\"attack\":2,\"health\":3,\"durability\":null,\"timeAffinityId\":\"Дзень і Ноч\",\"creatureTypeId\":\"Чалавек\"," +
            "\"subtype\":\"\",\"ability\":\"A\",\"keywords\":\"K\",\"schoolId\":\"—\",\"spellForm\":\"\",\"maxCopies\":2,\"status\":\"S\",\"origin\":\"sheet\"}";

        // Same minimal data as CardDataErrorTests, with one collectible card.
        private static CardData Synthetic(string card)
        {
            return CardData.Parse("{\"format\":\"mythical-wars-card-data\",\"version\":2,\"cards\":[" + card +
                "],\"tokens\":[],\"heroes\":[{\"classId\":\"Воин\",\"id\":\"ragvalod\",\"name\":\"H\",\"health\":30,\"armor\":10}]," +
                "\"decks\":[],\"quests\":[]}");
        }

        // Counts in the key order of the file.
        private static IReadOnlyList<DeckEntry> Counts(JToken item)
        {
            return ((JObject)item["counts"]).Properties().Select(count => new DeckEntry(count.Name, (int)count.Value)).ToArray();
        }

        private static void Compare(List<string> failures, string name, string what, IReadOnlyList<string> actual, JToken expected)
        {
            var web = expected.Select(text => (string)text).ToArray();
            if (!actual.SequenceEqual(web))
                failures.Add($"{name}: {what}\n  port [{string.Join(" | ", actual)}]\n  web  [{string.Join(" | ", web)}]");
        }

        private static string[] Show(IReadOnlyList<DeckEntry> cards)
        {
            return cards.Select(entry => entry.CardId + "×" + entry.Count).ToArray();
        }
    }
}
