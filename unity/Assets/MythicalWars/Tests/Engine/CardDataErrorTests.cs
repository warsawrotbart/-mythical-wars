using System;
using System.Linq;
using MythicalWars.Engine.Cards;
using NUnit.Framework;

namespace MythicalWars.Engine.Tests
{
    public sealed class CardDataErrorTests
    {
        private const string Card =
            "{\"cardId\":\"KNZ-001\",\"name\":\"N\",\"cardType\":\"creature\",\"classId\":\"Воин\",\"rarityId\":\"common\",\"costType\":\"mana\"," +
            "\"costValue\":1,\"attack\":2,\"health\":3,\"durability\":null,\"timeAffinityId\":\"Дзень і Ноч\",\"creatureTypeId\":\"Чалавек\"," +
            "\"subtype\":\"\",\"ability\":\"A\",\"keywords\":\"K\",\"schoolId\":\"—\",\"spellForm\":\"\",\"maxCopies\":2,\"status\":\"S\",\"origin\":\"sheet\"}";

        private const string Token =
            "{\"cardId\":\"TKN-001\",\"name\":\"T\",\"cardType\":\"creature\",\"attack\":1,\"health\":1,\"timeAffinityId\":\"Ноч\"," +
            "\"creatureTypeId\":\"Дух\",\"subtype\":\"Цень\",\"ability\":\"\",\"costType\":\"mana\",\"costValue\":0,\"origin\":\"token\",\"maxCopies\":0}";

        private const string Hero = "{\"classId\":\"Воин\",\"id\":\"ragvalod\",\"name\":\"H\",\"health\":30,\"armor\":10}";
        private const string Deck = "{\"deckId\":\"sample\",\"name\":\"D\",\"classId\":\"Воин\",\"source\":\"X\",\"counts\":{\"KNZ-001\":2}}";

        private const string Quest =
            "{\"questId\":\"Q010\",\"hour\":23,\"timerMs\":0,\"opponentProfile\":\"P\",\"heroProfiles\":[\"campaign\",\"demo-unlocked\"]," +
            "\"playerDeckId\":\"sample\",\"enemyDeckId\":\"sample\",\"enemyHeroName\":\"M\",\"enemyClass\":\"Воин\",\"enemyHealth\":30,\"enemyArmor\":0}";

        [Test]
        public void TheSampleItselfIsValid()
        {
            var data = CardData.Parse(Json());
            Assert.That(data.Cards.Single().TimeAffinity, Is.EqualTo(TimeAffinity.DayAndNight));
            Assert.That(data.Tokens.Single().Subtype, Is.EqualTo(CardSubtype.Shadow));
            Assert.That(data.Decks.Single().Cards.Single().Count, Is.EqualTo(2));
        }

        [TestCase("")]
        [TestCase("[]")]
        [TestCase("{")]
        [TestCase("not json")]
        public void NotAnObject(string json)
        {
            Assert.Throws<CardDataException>(() => CardData.Parse(json));
        }

        [Test]
        public void TextAfterTheRoot()
        {
            Assert.Throws<CardDataException>(() => CardData.Parse(Json() + "{}"));
        }

        [TestCase("\"format\":\"mythical-wars-card-data\"", "\"format\":\"other\"", "root", "format", "other")]
        [TestCase("\"version\":2", "\"version\":3", "root", "version", "3")]
        [TestCase("\"version\":2", "\"version\":1", "root", "version", "unsupported", "1")]
        [TestCase("\"version\":2", "\"version\":\"2\"", "root", "version", "2")]
        [TestCase("\"version\":2", "\"version\":2,\"extra\":5", "root", "extra", "5")]
        [TestCase("\"version\":2,", "", "root", "version", "missing")]
        [TestCase(",\"quests\":[]", "", "root", "quests", "missing")]
        [TestCase("\"tokens\":[", "\"tokens\":{},\"tokens2\":[", "root", "tokens2", "unknown")]
        public void Root(string from, string to, params string[] expected)
        {
            Fails(Json(), from, to, expected);
        }

        [TestCase("\"cardType\":\"creature\"", "\"cardType\":\"hero\"", "cardType", "hero")]
        [TestCase("\"classId\":\"Воин\"", "\"classId\":\"Несуществующий класс\"", "classId", "Несуществующий класс")]
        [TestCase("\"classId\":\"Воин\"", "\"classId\":\"Воин \"", "classId", "Воин ")]
        [TestCase("\"rarityId\":\"common\"", "\"rarityId\":\"Common\"", "rarityId", "Common")]
        [TestCase("\"costType\":\"mana\"", "\"costType\":\"blood\"", "costType", "blood")]
        [TestCase("Дзень і Ноч", "Дзень i Ноч", "timeAffinityId", "Дзень i Ноч")]
        [TestCase("\"creatureTypeId\":\"Чалавек\"", "\"creatureTypeId\":\"Чалавекі\"", "creatureTypeId", "Чалавекі")]
        [TestCase("\"creatureTypeId\":\"Чалавек\"", "\"creatureTypeId\":null", "creatureTypeId", "null")]
        [TestCase("\"subtype\":\"\"", "\"subtype\":\"Волат\"", "subtype", "Волат")]
        [TestCase("\"schoolId\":\"—\"", "\"schoolId\":\"-\"", "schoolId", "-")]
        [TestCase("\"spellForm\":\"\"", "\"spellForm\":\"Рытуал\"", "spellForm", "Рытуал")]
        [TestCase("\"name\":\"N\"", "\"name\":5", "name", "5")]
        [TestCase("\"name\":\"N\"", "\"name\":null", "name", "null")]
        [TestCase("\"ability\":\"A\"", "\"ability\":[\"A\"]", "ability", "A")]
        [TestCase("\"costValue\":1", "\"costValue\":\"1\"", "costValue", "1")]
        [TestCase("\"attack\":2", "\"attack\":2.0", "attack", "2.0")]
        [TestCase("\"attack\":2", "\"attack\":2.5", "attack", "2.5")]
        [TestCase("\"health\":3", "\"health\":-3", "health", "-3")]
        [TestCase("\"health\":3", "\"health\":2147483648", "health", "2147483648")]
        [TestCase("\"health\":3", "\"health\":99999999999999999999", "health", "99999999999999999999")]
        [TestCase("\"health\":3", "\"health\":true", "health", "true")]
        [TestCase("\"maxCopies\":2", "\"maxCopies\":null", "maxCopies", "null")]
        [TestCase("\"status\":\"S\",", "", "status", "missing")]
        [TestCase("\"status\":\"S\"", "\"status\":\"S\",\"requiresCardId\":\"X\"", "requiresCardId", "X")]
        [TestCase("\"name\":\"N\"", "\"name\":\"N\",\"name\":\"M\"", "name", "exists")]
        public void CardFields(string from, string to, params string[] expected)
        {
            Fails(Json(), from, to, expected.Prepend("KNZ-001").ToArray());
        }

        [TestCase("costValue")]
        [TestCase("attack")]
        [TestCase("health")]
        [TestCase("durability")]
        public void NullIsAllowed(string field)
        {
            var card = System.Text.RegularExpressions.Regex.Replace(Card, $"\"{field}\":(\\d+|null)", $"\"{field}\":null");
            var value = CardData.Parse(Json(card)).Cards.Single().Fields.Single(entry => entry.Name == field);
            Assert.That(value.Text, Is.Null);
            Assert.That(value.Number, Is.Null);
        }

        [TestCase("\"attack\":1,", "", "attack", "missing")]
        [TestCase("\"subtype\":\"Цень\"", "\"subtype\":\"Здань\"", "subtype", "Здань")]
        [TestCase("\"origin\":\"token\"", "\"origin\":\"token\",\"schoolId\":\"Магія\"", "schoolId", "Магія")]
        [TestCase("\"origin\":\"token\"", "\"origin\":\"token\",\"extra\":1", "extra", "unknown")]
        public void TokenFields(string from, string to, params string[] expected)
        {
            Fails(Json(), from, to, expected.Prepend("TKN-001").ToArray());
        }

        [Test]
        public void TokenMayHoldTheOtherCardFields()
        {
            var token = CardData.Parse(Json(token: Token.Replace("\"maxCopies\":0", "\"maxCopies\":0,\"schoolId\":\"\",\"durability\":null"))).Tokens.Single();
            Assert.That(token.School, Is.EqualTo(SpellSchool.None));
            Assert.That(token.Durability, Is.Null);
            Assert.That(token.Fields.Count, Is.EqualTo(15));
        }

        [Test]
        public void RepeatedIds()
        {
            Fails(Json(card: Card + "," + Card), "", "", "KNZ-001", "cardId", "duplicate");
            Fails(Json(token: Token + "," + Token), "", "", "TKN-001", "cardId", "duplicate");
            Fails(Json(token: Token.Replace("TKN-001", "KNZ-001")), "", "", "KNZ-001", "cardId", "duplicate");
            Fails(Json(hero: Hero + "," + Hero), "", "", "Воин", "classId", "duplicate");
            Fails(Json(deck: Deck + "," + Deck), "", "", "sample", "deckId", "duplicate");
        }

        [TestCase("\"armor\":10", "\"armor\":-1", "Воин", "armor", "-1")]
        [TestCase("\"armor\":10", "\"armor\":null", "Воин", "armor", "null")]
        [TestCase("\"id\":\"ragvalod\",", "", "Воин", "id", "missing")]
        [TestCase("\"classId\":\"Воин\",\"id\"", "\"classId\":\"Волат\",\"id\"", "Волат", "classId", "Волат")]
        public void HeroFields(string from, string to, params string[] expected)
        {
            Fails(Json(), from, to, expected);
        }

        [TestCase("\"KNZ-001\":2", "\"KNZ-999\":2", "counts", "KNZ-999")]
        [TestCase("\"KNZ-001\":2", "\"TKN-001\":2", "counts", "TKN-001")]
        [TestCase("\"KNZ-001\":2", "\"KNZ-001\":0", "KNZ-001", "0")]
        [TestCase("\"KNZ-001\":2", "\"KNZ-001\":\"2\"", "KNZ-001", "2")]
        [TestCase("\"KNZ-001\":2", "\"KNZ-001\":1,\"KNZ-001\":1", "KNZ-001", "exists")]
        [TestCase("{\"KNZ-001\":2}", "[]", "counts", "object")]
        [TestCase("\"source\":\"X\",", "", "source", "missing")]
        [TestCase("\"classId\":\"Воин\",\"source\"", "\"classId\":\"Волат\",\"source\"", "classId", "Волат")]
        public void DeckFields(string from, string to, params string[] expected)
        {
            Fails(Json(), from, to, expected.Prepend("sample").ToArray());
        }

        [Test]
        public void QuestAndQuestDeckFieldsAreRead()
        {
            var deck = Deck.Replace("\"source\"", "\"heroName\":\"M\",\"questId\":\"Q010\",\"source\"");
            var data = CardData.Parse(Json(deck: deck, quest: Quest));
            Assert.That(data.Decks.Single().HeroName, Is.EqualTo("M"));
            Assert.That(data.Decks.Single().QuestId, Is.EqualTo("Q010"));
            var quest = data.Quests.Single();
            Assert.That(quest.PlayerDeck, Is.SameAs(data.Decks.Single()));
            Assert.That(quest.HeroProfiles, Is.EqualTo(new[] { "campaign", "demo-unlocked" }));
            Assert.That(quest.Hour, Is.EqualTo(23));
            Assert.That(CardData.Parse(Json()).Decks.Single().HeroName, Is.Null);
        }

        [TestCase("\"enemyArmor\":0", "\"enemyArmor\":0,\"rewardSource\":\"R\"", "rewardSource", "unknown")]
        [TestCase(",\"enemyArmor\":0", "", "enemyArmor", "missing")]
        [TestCase("\"hour\":23", "\"hour\":24", "hour", "24")]
        [TestCase("\"hour\":23", "\"hour\":-1", "hour", "-1")]
        [TestCase("\"timerMs\":0", "\"timerMs\":\"0\"", "timerMs", "0")]
        [TestCase("[\"campaign\",\"demo-unlocked\"]", "[\"campaign\"]", "heroProfiles", "two")]
        [TestCase("[\"campaign\",\"demo-unlocked\"]", "[\"campaign\",\"\"]", "heroProfiles", "two")]
        [TestCase("[\"campaign\",\"demo-unlocked\"]", "[\"campaign\",\"a\",\"b\"]", "heroProfiles", "two")]
        [TestCase("[\"campaign\",\"demo-unlocked\"]", "[\"campaign\",5]", "heroProfiles", "5")]
        [TestCase("\"playerDeckId\":\"sample\"", "\"playerDeckId\":\"other\"", "playerDeckId", "unknown deck", "other")]
        [TestCase("\"enemyDeckId\":\"sample\"", "\"enemyDeckId\":\"other\"", "enemyDeckId", "unknown deck", "other")]
        [TestCase("\"enemyClass\":\"Воин\"", "\"enemyClass\":\"Волат\"", "enemyClass", "Волат")]
        [TestCase("\"enemyHeroName\":\"M\"", "\"enemyHeroName\":null", "enemyHeroName", "null")]
        public void QuestFields(string from, string to, params string[] expected)
        {
            Fails(Json(quest: Quest), from, to, expected.Prepend("quests[Q010]").ToArray());
        }

        [Test]
        public void QuestErrors()
        {
            Fails(Json(quest: Quest + "," + Quest), "", "", "quests[Q010]", "questId", "duplicate");
            Fails(Json(quest: Quest), "\"questId\":\"Q010\"", "\"questId\":\"\"", "quests[0]", "questId", "empty");
            Fails(Json(deck: Deck.Replace("\"source\"", "\"heroName\":5,\"source\"")), "", "", "sample", "heroName", "5");
            Fails(Json(deck: Deck.Replace("\"source\"", "\"questId\":null,\"source\"")), "", "", "sample", "questId", "null");
        }

        [Test]
        public void SectionsMustBeArraysOfObjects()
        {
            Fails(Json(), "\"heroes\":[" + Hero + "]", "\"heroes\":" + Hero, "root", "heroes", "array");
            Fails(Json(), "\"heroes\":[", "\"heroes\":[5,", "heroes[0]", "object", "5");
        }

        [Test]
        public void ObjectsWithoutIdAreNamedByPlace()
        {
            Fails(Json(), "\"cardId\":\"KNZ-001\"", "\"cardId\":\"\"", "cards[0]", "cardId", "empty");
            Fails(Json(), "\"deckId\":\"sample\"", "\"deckId\":\"\"", "decks[0]", "deckId", "empty");
            Fails(Json(), "\"health\":3", "\"health\":}", "cards[0]");
            Fails(Json(), "\"version\":2", "\"version\":2,\"x]y\":[{\"a\":1,\"a\":2}]", "x]y");
            Fails(Json(), "\"version\":2", "\"version\":2,\"version\":2", "root", "version");
            Fails(Json(), "\"cardId\":\"TKN-001\",", "", "tokens[0]", "cardId", "missing");
        }

        [Test]
        public void TextThatLooksLikeADateStaysText()
        {
            const string date = "2026-11-18T07:23:05.676Z";
            Assert.That(CardData.Parse(Json(Card.Replace("\"A\"", $"\"{date}\""))).Cards.Single().Ability, Is.EqualTo(date));
        }

        private static string Json(string card = Card, string token = Token, string hero = Hero, string deck = Deck, string quest = "")
        {
            return "{\"format\":\"mythical-wars-card-data\",\"version\":2,\"cards\":[" + card + "],\"tokens\":[" + token +
                "],\"heroes\":[" + hero + "],\"decks\":[" + deck + "],\"quests\":[" + quest + "]}";
        }

        private static void Fails(string json, string from, string to, params string[] expected)
        {
            if (from.Length > 0)
            {
                var start = json.IndexOf(from, StringComparison.Ordinal);
                Assert.That(start, Is.GreaterThanOrEqualTo(0), from);
                json = json.Remove(start, from.Length).Insert(start, to);
            }
            var message = Assert.Throws<CardDataException>(() => CardData.Parse(json)).Message;
            foreach (var part in expected)
                Assert.That(message, Does.Contain(part));
        }
    }
}
