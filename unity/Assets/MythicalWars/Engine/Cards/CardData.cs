using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MythicalWars.Engine.Cards
{
    // Reads card-data.json written by tools/export_unity_card_data.cjs.
    public sealed class CardData
    {
        private const string FormatName = "mythical-wars-card-data";
        private const int FormatVersion = 2;

        private static readonly string[] RootFields = { "format", "version", "cards", "tokens", "heroes", "decks", "quests" };

        private static readonly string[] CardFields =
        {
            "cardId", "name", "cardType", "classId", "rarityId", "costType", "costValue", "attack", "health", "durability",
            "timeAffinityId", "creatureTypeId", "subtype", "ability", "keywords", "schoolId", "spellForm", "maxCopies",
            "status", "origin"
        };

        private static readonly string[] TokenFields =
        {
            "cardId", "name", "cardType", "attack", "health", "timeAffinityId", "creatureTypeId", "subtype", "ability",
            "costType", "costValue", "origin", "maxCopies"
        };

        private static readonly string[] NullableNumbers = { "costValue", "attack", "health", "durability" };
        private static readonly string[] HeroFields = { "classId", "id", "name", "health", "armor" };
        private static readonly string[] DeckFields = { "deckId", "name", "classId", "source", "counts" };
        private static readonly string[] DeckAllowedFields = { "deckId", "name", "classId", "heroName", "questId", "source", "counts" };

        private static readonly string[] QuestFields =
        {
            "questId", "hour", "timerMs", "opponentProfile", "heroProfiles", "playerDeckId", "enemyDeckId", "enemyHeroName",
            "enemyClass", "enemyHealth", "enemyArmor"
        };

        private const int HoursPerDay = 24;

        private CardData(IReadOnlyList<CardDefinition> cards, IReadOnlyList<CardDefinition> tokens,
            IReadOnlyList<HeroDefinition> heroes, IReadOnlyList<DeckDefinition> decks,
            IReadOnlyList<QuestDefinition> quests, IReadOnlyDictionary<string, CardDefinition> cardsById)
        {
            Cards = cards;
            Tokens = tokens;
            Heroes = heroes;
            Decks = decks;
            Quests = quests;
            CardsById = cardsById;
        }

        public IReadOnlyList<CardDefinition> Cards { get; }
        public IReadOnlyList<CardDefinition> Tokens { get; }
        public IReadOnlyList<HeroDefinition> Heroes { get; }
        public IReadOnlyList<DeckDefinition> Decks { get; }
        public IReadOnlyList<QuestDefinition> Quests { get; }
        public IReadOnlyDictionary<string, CardDefinition> CardsById { get; }

        public static CardData Read(TextReader reader)
        {
            return Parse(reader.ReadToEnd());
        }

        public static CardData Parse(string json)
        {
            var root = Load(json);
            CheckFields(root, "root", RootFields, RootFields);
            if (Text(root, "root", "format") != FormatName)
                throw Error("root", "format", $"unknown value {Show(root["format"])}");
            if (Number(root, "root", "version") != FormatVersion)
                throw Error("root", "version", $"unsupported value {Show(root["version"])}");

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var cards = ReadSection(root, "cards", (item, where) => ReadCard(item, where, CardFields, ids));
            var tokens = ReadSection(root, "tokens", (item, where) => ReadCard(item, where, TokenFields, ids));
            var cardsById = new Dictionary<string, CardDefinition>(StringComparer.Ordinal);
            foreach (var card in cards)
                cardsById.Add(card.CardId, card);

            var heroIds = new HashSet<string>(StringComparer.Ordinal);
            var heroes = ReadSection(root, "heroes", (item, where) => ReadHero(item, where, heroIds));
            var deckIds = new HashSet<string>(StringComparer.Ordinal);
            var decks = ReadSection(root, "decks", (item, where) => ReadDeck(item, where, cardsById, deckIds));
            var decksById = new Dictionary<string, DeckDefinition>(StringComparer.Ordinal);
            foreach (var deck in decks)
                decksById.Add(deck.DeckId, deck);
            var questIds = new HashSet<string>(StringComparer.Ordinal);
            var quests = ReadSection(root, "quests", (item, where) => ReadQuest(item, where, decksById, questIds));
            return new CardData(cards, tokens, heroes, decks, quests, new ReadOnlyDictionary<string, CardDefinition>(cardsById));
        }

        private static CardDefinition ReadCard(JObject item, string where, string[] required, HashSet<string> ids)
        {
            CheckFields(item, where, required, CardFields);
            CheckUnique(ids, where, "cardId", Id(item, where, "cardId"));
            var fields = new List<CardField>();
            foreach (var property in item.Properties())
            {
                var name = property.Name;
                var nullable = Array.IndexOf(NullableNumbers, name) >= 0;
                if (nullable && property.Value.Type == JTokenType.Null)
                    fields.Add(new CardField(name, null, null));
                else if (nullable || name == "maxCopies")
                    fields.Add(new CardField(name, null, Number(item, where, name)));
                else
                    fields.Add(new CardField(name, Text(item, where, name), null));
            }
            return new CardDefinition(fields.AsReadOnly());
        }

        private static HeroDefinition ReadHero(JObject item, string where, HashSet<string> heroIds)
        {
            CheckFields(item, where, HeroFields, HeroFields);
            var classId = Text(item, where, "classId");
            var heroId = Id(item, where, "id");
            CheckUnique(heroIds, where, "id", heroId);
            return new HeroDefinition(classId, Class(where, classId), heroId, Text(item, where, "name"),
                Number(item, where, "health"), Number(item, where, "armor"));
        }

        private static DeckDefinition ReadDeck(JObject item, string where,
            IReadOnlyDictionary<string, CardDefinition> cards, HashSet<string> deckIds)
        {
            CheckFields(item, where, DeckFields, DeckAllowedFields);
            var deckId = Id(item, where, "deckId");
            CheckUnique(deckIds, where, "deckId", deckId);
            if (!(item["counts"] is JObject counts))
                throw Error(where, "counts", $"object expected, found {Show(item["counts"])}");
            var entries = new List<DeckEntry>();
            foreach (var property in counts.Properties())
            {
                if (!cards.ContainsKey(property.Name))
                    throw Error(where, "counts", $"unknown card \"{property.Name}\"");
                var count = Number(counts, where, property.Name);
                if (count < 1)
                    throw Error(where, property.Name, $"positive count expected, found {count}");
                entries.Add(new DeckEntry(property.Name, count));
            }
            var classId = Text(item, where, "classId");
            return new DeckDefinition(deckId, Text(item, where, "name"), classId, Class(where, classId),
                Text(item, where, "source"), entries.AsReadOnly(), OptionalText(item, where, "heroName"),
                OptionalText(item, where, "questId"));
        }

        private static QuestDefinition ReadQuest(JObject item, string where,
            IReadOnlyDictionary<string, DeckDefinition> decks, HashSet<string> questIds)
        {
            CheckFields(item, where, QuestFields, QuestFields);
            var questId = Id(item, where, "questId");
            CheckUnique(questIds, where, "questId", questId);
            var hour = Number(item, where, "hour");
            if (hour >= HoursPerDay)
                throw Error(where, "hour", $"integer from 0 to {HoursPerDay - 1} expected, found {hour}");
            if (!(item["heroProfiles"] is JArray profiles) || profiles.Count != 2 ||
                !profiles.All(profile => profile is JValue { Type: JTokenType.String } text && (string)text.Value != ""))
                throw Error(where, "heroProfiles", $"two non-empty strings expected, found {Show(item["heroProfiles"])}");
            var enemyClassId = Text(item, where, "enemyClass");
            return new QuestDefinition(questId, hour, Number(item, where, "timerMs"), Text(item, where, "opponentProfile"),
                Array.AsReadOnly(profiles.Select(profile => (string)profile).ToArray()),
                Deck(item, where, "playerDeckId", decks), Deck(item, where, "enemyDeckId", decks),
                Text(item, where, "enemyHeroName"), enemyClassId, Class(where, enemyClassId, "enemyClass"),
                Number(item, where, "enemyHealth"), Number(item, where, "enemyArmor"));
        }

        private static DeckDefinition Deck(JObject item, string where, string name,
            IReadOnlyDictionary<string, DeckDefinition> decks)
        {
            var deckId = Text(item, where, name);
            return decks.TryGetValue(deckId, out var deck) ? deck : throw Error(where, name, $"unknown deck \"{deckId}\"");
        }

        private static IReadOnlyList<T> ReadSection<T>(JObject root, string section, Func<JObject, string, T> read)
        {
            if (!(root[section] is JArray array))
                throw Error("root", section, $"array expected, found {Show(root[section])}");
            var result = new List<T>();
            foreach (var element in array)
            {
                var place = $"{section}[{result.Count}]";
                if (!(element is JObject item))
                    throw Error("root", place, $"object expected, found {Show(element)}");
                result.Add(read(item, Label(item, place)));
            }
            return result.AsReadOnly();
        }

        private static void CheckFields(JObject item, string where, string[] required, string[] allowed)
        {
            foreach (var property in item.Properties())
                if (Array.IndexOf(allowed, property.Name) < 0)
                    throw Error(where, property.Name, $"unknown field, value {Show(property.Value)}");
            foreach (var name in required)
                if (item[name] == null)
                    throw Error(where, name, "field is missing");
        }

        private static void CheckUnique(HashSet<string> seen, string where, string field, string value)
        {
            if (!seen.Add(value))
                throw Error(where, field, $"duplicate value \"{value}\"");
        }

        private static CardClass Class(string where, string classId, string field = "classId")
        {
            if (CardVocabulary.Classes.TryGetValue(classId, out var value))
                return value;
            throw Error(where, field, $"unknown value \"{classId}\"");
        }

        private static string Text(JObject item, string where, string name)
        {
            if (item[name] is JValue { Type: JTokenType.String } value)
                return (string)value.Value;
            throw Error(where, name, $"string expected, found {Show(item[name])}");
        }

        private static string OptionalText(JObject item, string where, string name)
        {
            return item[name] == null ? null : Text(item, where, name);
        }

        private static string Id(JObject item, string where, string name)
        {
            var id = Text(item, where, name);
            return id.Length > 0 ? id : throw Error(where, name, "empty ID");
        }

        private static int Number(JObject item, string where, string name)
        {
            if (item[name] is JValue { Value: long number } && number >= 0 && number <= int.MaxValue)
                return (int)number;
            throw Error(where, name, $"integer from 0 to {int.MaxValue} expected, found {Show(item[name])}");
        }

        private static JObject Load(string json)
        {
            try
            {
                return Load(json, DuplicatePropertyNameHandling.Error);
            }
            catch (JsonReaderException e)
            {
                throw new CardDataException($"{Locate(json, e.Path)}: {e.Message}", e);
            }
        }

        private static JObject Load(string json, DuplicatePropertyNameHandling duplicates)
        {
            using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
            var root = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = duplicates });
            while (reader.Read())
            {
                // Reading to the end: text after the root object is an error of the reader.
            }
            return root;
        }

        // A repeated key stops the load before its object is complete, so the ID comes from a tolerant second load.
        private static string Locate(string json, string path)
        {
            var end = (path ?? "").IndexOf(']');
            if (end < 0)
                return "root";
            var place = path.Substring(0, end + 1);
            try
            {
                return Load(json, DuplicatePropertyNameHandling.Ignore).SelectToken(place) is JObject item
                    ? Label(item, place)
                    : place;
            }
            catch (JsonException)
            {
                return place;
            }
        }

        // Quests are named quests[<questId>]: their IDs are short and may repeat deck or card IDs.
        private static string Label(JObject item, string place)
        {
            var quest = place.StartsWith("quests", StringComparison.Ordinal);
            var idField = place.StartsWith("decks", StringComparison.Ordinal) ? "deckId"
                : place.StartsWith("heroes", StringComparison.Ordinal) ? "classId"
                : quest ? "questId"
                : "cardId";
            if (!(item[idField] is JValue { Type: JTokenType.String } id) || (string)id.Value == "")
                return place;
            return quest ? $"quests[{(string)id.Value}]" : (string)id.Value;
        }

        private static string Show(JToken token)
        {
            return token.ToString(Formatting.None);
        }

        private static CardDataException Error(string where, string field, string problem)
        {
            return new CardDataException($"{where}: {field}: {problem}");
        }
    }
}
