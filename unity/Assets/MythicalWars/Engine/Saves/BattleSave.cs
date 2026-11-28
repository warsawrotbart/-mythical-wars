using System;
using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using Newtonsoft.Json.Linq;

namespace MythicalWars.Engine.Saves
{
    // An unfinished battle: the engine with its whole state, the two decks and the quest, enough to continue it
    // and to start the same battle again.
    public sealed class BattleSave
    {
        private const string Format = "mythical-wars-unity-battle";
        private const int FormatVersion = 1;
        private const int MaxCount = 30;

        private static readonly string[] Fields = { "format", "version", "questId", "decks", "state" };
        private static readonly string[] DeckFields = { "deckId", "name", "classId", "source", "heroName", "questId", "counts" };

        public BattleSave(BattleEngine engine, DeckDefinition playerDeck, DeckDefinition enemyDeck, string questId = null)
        {
            Engine = engine ?? throw new ArgumentNullException(nameof(engine));
            PlayerDeck = playerDeck ?? throw new ArgumentNullException(nameof(playerDeck));
            EnemyDeck = enemyDeck ?? throw new ArgumentNullException(nameof(enemyDeck));
            QuestId = questId;
        }

        public BattleEngine Engine { get; }
        public DeckDefinition PlayerDeck { get; }
        public DeckDefinition EnemyDeck { get; }
        public string QuestId { get; }

        // The whole file; the same state always gives the same string.
        public string ToJson()
        {
            return SaveJson.Write(ToJObject());
        }

        // The whole file as a tree that shares nothing with the engine: it may be written on another thread.
        internal JObject ToJObject()
        {
            return new JObject
            {
                ["format"] = Format,
                ["version"] = FormatVersion,
                ["questId"] = SaveJson.Value(QuestId),
                ["decks"] = new JArray(WriteDeck(PlayerDeck), WriteDeck(EnemyDeck)),
                ["state"] = Engine.WriteState()
            };
        }

        public static BattleSave Parse(CardData data, string json)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            var root = SaveJson.Load(json);
            SaveJson.CheckFields(root, "", Fields);
            SaveJson.CheckHeader(root, Format, FormatVersion);
            var questId = SaveJson.NullableText(root, "", "questId");
            if (questId != null && data.Quests.All(quest => quest.QuestId != questId))
                throw SaveJson.Error("questId", $"unknown quest \"{questId}\"");
            var decks = SaveJson.List(root, "", "decks");
            if (decks.Count != 2)
                throw SaveJson.Error("decks", $"2 decks expected, found {decks.Count}");
            var playerDeck = ReadDeck(data, decks[0], SaveJson.Index("decks", 0));
            var enemyDeck = ReadDeck(data, decks[1], SaveJson.Index("decks", 1));
            var engine = BattleEngine.ReadState(data, SaveJson.Object(root, "", "state"));
            return new BattleSave(engine, playerDeck, enemyDeck, questId);
        }

        private static JObject WriteDeck(DeckDefinition deck)
        {
            var counts = new JObject();
            foreach (var entry in deck.Cards)
                counts[entry.CardId] = entry.Count;
            return new JObject
            {
                ["deckId"] = SaveJson.Value(deck.DeckId),
                ["name"] = SaveJson.Value(deck.Name),
                ["classId"] = deck.ClassId,
                ["source"] = SaveJson.Value(deck.Source),
                ["heroName"] = SaveJson.Value(deck.HeroName),
                ["questId"] = SaveJson.Value(deck.QuestId),
                ["counts"] = counts
            };
        }

        // Cards of a deck must exist in the card data: the deck starts the battle again.
        private static DeckDefinition ReadDeck(CardData data, JToken token, string path)
        {
            var item = SaveJson.ObjectItem(token, path);
            SaveJson.CheckFields(item, path, DeckFields);
            var deckId = SaveJson.NullableText(item, path, "deckId");
            var name = SaveJson.NullableText(item, path, "name");
            var classId = SaveJson.Id(item, path, "classId");
            if (!CardVocabulary.Classes.TryGetValue(classId, out var deckClass))
                throw SaveJson.Error(SaveJson.Field(path, "classId"), $"unknown class \"{classId}\"");
            var source = SaveJson.NullableText(item, path, "source");
            var heroName = SaveJson.NullableText(item, path, "heroName");
            var questId = SaveJson.NullableText(item, path, "questId");
            var countsPath = SaveJson.Field(path, "counts");
            var counts = SaveJson.Object(item, path, "counts");
            var entries = new List<DeckEntry>();
            foreach (var property in counts.Properties())
            {
                if (!data.CardsById.ContainsKey(property.Name))
                    throw SaveJson.Error(SaveJson.Field(countsPath, property.Name), $"unknown card \"{property.Name}\"");
                entries.Add(new DeckEntry(property.Name, SaveJson.Number(counts, countsPath, property.Name, 1, MaxCount)));
            }
            return new DeckDefinition(deckId, name, classId, deckClass, source, entries.AsReadOnly(), heroName, questId);
        }
    }
}
