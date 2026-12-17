using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MythicalWars.Engine.Cards;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Engine.Tests
{
    public sealed class CardDataTests
    {
        private const string AssetPath = "Assets/MythicalWars/Data/card-data.json";

        private string _text;
        private CardData _data;

        [OneTimeSetUp]
        public void Load()
        {
            _text = AssetDatabase.LoadAssetAtPath<TextAsset>(AssetPath).text;
            _data = CardData.Parse(_text);
        }

        [Test]
        public void EverySectionIsRead()
        {
            Assert.That(_data.Cards.Count, Is.EqualTo(239));
            Assert.That(_data.CardsById.Count, Is.EqualTo(239));
            Assert.That(_data.Tokens.Select(token => token.CardId), Is.EqualTo(new[]
            {
                "TKN-015", "TKN-016", "TKN-014", "TKN-001", "TKN-002", "TKN-003", "TKN-004", "TKN-006", "TKN-005", "TKN-007", "TKN-008", "TKN-009", "TKN-010", "TKN-011", "TKN-013", "TKN-012", "TKN-017", "TKN-018", "TKN-019", "TKN-020", "TKN-021", "TKN-022",
                "TKN-025", "TKN-026", "TKN-027", "TKN-028", "TKN-029", "TKN-030", "TKN-031", "TKN-023", "TKN-024"
            }));
            Assert.That(_data.Heroes.Select(hero => hero.Id), Is.EqualTo(new[] { "ragvalod", "velimir", "chernobog", "HERO-DRAGON", "yaromir", "shish" }));
            Assert.That(_data.Decks.Select(deck => deck.DeckId), Is.EqualTo(new[]
            {
                "sample-necro", "D_TUTORIAL_WARRIOR", "D_TUTORIAL_CHERNOBOG", "D_START_MILITIA", "D_TRAINING_WARRIOR", "D_FORGE", "D_MILL", "D_PEASANTS", "D_VARGIN", "D_HILL_WARLOCK", "D_FINAL_CHERNOBOG", "D_WARRIOR_BOGATYR_TEST", "D_WARRIOR_MARCH", "D_VELIMIR_TWILIGHT", "D_DRAGON", "D_YAROMIR_START", "D_YAROMIR_TEST", "D_BANDITS_START"
            }));
        }

        [Test]
        public void FieldsKeepEverySourceLine()
        {
            Assert.That(_data.Cards.Select(Source), Is.EqualTo(SourceLines("cards")));
            Assert.That(_data.Tokens.Select(Source), Is.EqualTo(SourceLines("tokens")));
        }

        [Test]
        public void HeroesAndDecksKeepEverySourceLine()
        {
            Assert.That(_data.Heroes.Select(Source), Is.EqualTo(SourceLines("heroes")));
            Assert.That(_data.Decks.Select(Source), Is.EqualTo(SourceLines("decks")));
            Assert.That(_data.Quests.Select(Source), Is.EqualTo(SourceLines("quests")));
        }

        [Test]
        public void Q010IsRead()
        {
            var quest = _data.Quests.Single();
            Assert.That(quest.QuestId, Is.EqualTo("Q010"));
            Assert.That(quest.Hour, Is.EqualTo(8));
            Assert.That(quest.TimerMs, Is.EqualTo(0));
            Assert.That(quest.OpponentProfile, Is.EqualTo("PROFILE-TRAINING-DEMO"));
            Assert.That(quest.HeroProfiles, Is.EqualTo(new[] { "campaign", "campaign" }));
            Assert.That(quest.PlayerDeck, Is.SameAs(_data.Decks.Single(deck => deck.DeckId == "D_START_MILITIA")));
            Assert.That(quest.EnemyDeck, Is.SameAs(_data.Decks.Single(deck => deck.DeckId == "D_TRAINING_WARRIOR")));
            Assert.That(quest.EnemyHeroName, Is.EqualTo("Іван-Дараган"));
            Assert.That(quest.EnemyClassId, Is.EqualTo("Воин"));
            Assert.That(quest.EnemyClass, Is.EqualTo(CardClass.Warrior));
            Assert.That(quest.EnemyHealth, Is.EqualTo(30));
            Assert.That(quest.EnemyArmor, Is.EqualTo(0));
        }

        [Test]
        public void QuestAndYaromirDeckMetadataIsRead()
        {
            Assert.That(_data.Decks.Select(deck => deck.HeroName), Is.EqualTo(new[]
            {
                null, "Рагвалод", "Чернобог", "Пакацігарошак", "Іван-Дараган", "Кузьма-Каваль", "Менеск", "Іван-Прастачок", "Варгін", "Велімір", "Чернобог", null, null, null, "Азёрны Цмок", "Яромир", "Яромир", "Шиш"
            }));
            Assert.That(_data.Decks.Select(deck => deck.QuestId), Is.EqualTo(new[] { null, "Q000", "Q000", "Q005", "Q010", "Q020", "Q050", "Q030", "Q070", "Q080", "Q130", null, null, null, "Q120", null, null, "Q015" }));
        }

        [Test]
        public void PropertiesMatchTheirFields()
        {
            foreach (var card in _data.Cards.Concat(_data.Tokens))
            {
                var fields = card.Fields.ToDictionary(field => field.Name);
                Assert.That(card.CardId, Is.EqualTo(Text(fields, "cardId")));
                Assert.That(card.Name, Is.EqualTo(Text(fields, "name")), card.CardId);
                Assert.That(card.Ability, Is.EqualTo(Text(fields, "ability")), card.CardId);
                Assert.That(card.Keywords, Is.EqualTo(Text(fields, "keywords")), card.CardId);
                Assert.That(card.Status, Is.EqualTo(Text(fields, "status")), card.CardId);
                Assert.That(card.Origin, Is.EqualTo(Text(fields, "origin")), card.CardId);
                Assert.That(card.CostValue, Is.EqualTo(Number(fields, "costValue")), card.CardId);
                Assert.That(card.Attack, Is.EqualTo(Number(fields, "attack")), card.CardId);
                Assert.That(card.Health, Is.EqualTo(Number(fields, "health")), card.CardId);
                Assert.That(card.Durability, Is.EqualTo(Number(fields, "durability")), card.CardId);
                Assert.That((int?)card.MaxCopies, Is.EqualTo(Number(fields, "maxCopies")), card.CardId);
                Assert.That(Source(CardVocabulary.Types, card.Type), Is.EqualTo(Text(fields, "cardType")), card.CardId);
                Assert.That(Source(CardVocabulary.Classes, card.Class), Is.EqualTo(Text(fields, "classId")), card.CardId);
                Assert.That(Source(CardVocabulary.Rarities, card.Rarity), Is.EqualTo(Text(fields, "rarityId")), card.CardId);
                Assert.That(Source(CardVocabulary.CostTypes, card.CostType), Is.EqualTo(Text(fields, "costType")), card.CardId);
                Assert.That(Source(CardVocabulary.TimeAffinities, card.TimeAffinity), Is.EqualTo(Text(fields, "timeAffinityId")), card.CardId);
                Assert.That(Source(CardVocabulary.CreatureTypes, card.CreatureType), Is.EqualTo(Text(fields, "creatureTypeId")), card.CardId);
                Assert.That(Source(CardVocabulary.Subtypes, card.Subtype), Is.EqualTo(Text(fields, "subtype")), card.CardId);
                Assert.That(Source(CardVocabulary.Schools, card.School), Is.EqualTo(Text(fields, "schoolId")), card.CardId);
                Assert.That(Source(CardVocabulary.Forms, card.Form), Is.EqualTo(Text(fields, "spellForm")), card.CardId);
            }
        }

        [Test]
        public void VocabularyIsOneToOneAndUsedByTheData()
        {
            CheckTable(CardVocabulary.Types, "cardType");
            CheckTable(CardVocabulary.Classes, "classId");
            CheckTable(CardVocabulary.Rarities, "rarityId");
            CheckTable(CardVocabulary.CostTypes, "costType");
            CheckTable(CardVocabulary.TimeAffinities, "timeAffinityId");
            CheckTable(CardVocabulary.CreatureTypes, "creatureTypeId");
            CheckTable(CardVocabulary.Subtypes, "subtype", "Дружыннік");
            CheckTable(CardVocabulary.Schools, "schoolId");
            CheckTable(CardVocabulary.Forms, "spellForm");
        }

        [Test]
        public void KnownCardsHaveTheirValues()
        {
            var spell = _data.CardsById["KNZ-001"];
            Assert.That(spell.Name, Is.EqualTo("У СТРОЙ!"));
            Assert.That(spell.Type, Is.EqualTo(CardType.Spell));
            Assert.That(spell.Class, Is.EqualTo(CardClass.Warrior));
            Assert.That(spell.School, Is.EqualTo(SpellSchool.Order));
            Assert.That(spell.CostValue, Is.EqualTo(0));
            Assert.That(spell.Attack, Is.Null);
            Assert.That(spell.MaxCopies, Is.EqualTo(2));

            Assert.That(_data.CardsById["NEU-001"].TimeAffinity, Is.EqualTo(TimeAffinity.DayAndNight));
            Assert.That(_data.CardsById["NCR-028"].CostType, Is.EqualTo(CostType.Mana));
            Assert.That(_data.CardsById["NCR-028"].CostValue, Is.EqualTo(2));
            Assert.That(_data.CardsById["ZAV-001"].CostValue, Is.Null);
            Assert.That(_data.CardsById["ZAV-001"].MaxCopies, Is.EqualTo(0));
            Assert.That(_data.CardsById["CHR-013"].CreatureType, Is.EqualTo(CreatureType.Myartsvyak));
            Assert.That(_data.CardsById["CHR-027"].CreatureType, Is.EqualTo(CreatureType.Nyachystsik));

            var token = _data.Tokens.Single(entry => entry.CardId == "TKN-001");
            Assert.That(token.Subtype, Is.EqualTo(CardSubtype.Druzhina));
            Assert.That(token.Class, Is.Null);
            Assert.That(token.Rarity, Is.Null);
            Assert.That(token.School, Is.Null);
            Assert.That(token.Keywords, Is.Null);
            Assert.That(token.Fields.Count, Is.EqualTo(13));

            var hero = _data.Heroes[0];
            Assert.That(hero.Class, Is.EqualTo(CardClass.Warrior));
            Assert.That(hero.Name, Is.EqualTo("Рагвалод"));
            Assert.That(hero.Health, Is.EqualTo(30));
            Assert.That(hero.Armor, Is.EqualTo(10));
        }

        [Test]
        public void EveryDeckHasThirtyCards()
        {
            foreach (var deck in _data.Decks)
                Assert.That(deck.Cards.Sum(entry => entry.Count), Is.EqualTo(30), deck.DeckId);
            var warrior = _data.Decks.Single(deck => deck.DeckId == "D_TUTORIAL_WARRIOR");
            Assert.That(warrior.Class, Is.EqualTo(CardClass.Warrior));
            Assert.That(warrior.Cards.Single(entry => entry.CardId == "KNZ-002").Count, Is.EqualTo(2));
            var necromancer = _data.Decks.Single(deck => deck.DeckId == "sample-necro");
            Assert.That(necromancer.Class, Is.EqualTo(CardClass.Necromancer));
            Assert.That(necromancer.Cards.Count, Is.EqualTo(30));
        }

        [Test]
        public void ReadIsTheSameAsParseAndLeavesTheReaderOpen()
        {
            using var reader = new StringReader(_text);
            var data = CardData.Read(reader);
            Assert.That(reader.Read(), Is.EqualTo(-1));
            Assert.That(data.Cards.Select(Source), Is.EqualTo(_data.Cards.Select(Source)));
            Assert.That(data.Tokens.Select(Source), Is.EqualTo(_data.Tokens.Select(Source)));
            Assert.That(data.Heroes.Select(Source), Is.EqualTo(_data.Heroes.Select(Source)));
            Assert.That(data.Decks.Select(Source), Is.EqualTo(_data.Decks.Select(Source)));
            Assert.That(data.Quests.Select(Source), Is.EqualTo(_data.Quests.Select(Source)));
        }

        // Raw lines of the file, not a parsed tree: the reader must not be checked by its own library.
        private string[] SourceLines(string section)
        {
            return _text.Replace("\r\n", "\n").Split('\n')
                .SkipWhile(line => line != $"\"{section}\":[")
                .Skip(1)
                .TakeWhile(line => line.StartsWith("{", StringComparison.Ordinal))
                .Select(line => line.TrimEnd(','))
                .ToArray();
        }

        private static string Source(CardDefinition card)
        {
            return Object(card.Fields.Select(field => (field.Name,
                field.Text != null ? Quote(field.Text) : field.Number?.ToString() ?? "null")));
        }

        private static string Source(HeroDefinition hero)
        {
            return Object(new[]
            {
                ("classId", Quote(hero.ClassId)), ("id", Quote(hero.Id)), ("name", Quote(hero.Name)),
                ("health", hero.Health.ToString()), ("armor", hero.Armor.ToString())
            });
        }

        private static string Source(DeckDefinition deck)
        {
            var members = new List<(string, string)> { ("deckId", Quote(deck.DeckId)), ("name", Quote(deck.Name)), ("classId", Quote(deck.ClassId)) };
            if (deck.HeroName != null)
                members.Add(("heroName", Quote(deck.HeroName)));
            if (deck.QuestId != null)
                members.Add(("questId", Quote(deck.QuestId)));
            members.Add(("source", Quote(deck.Source)));
            members.Add(("counts", Object(deck.Cards.Select(entry => (entry.CardId, entry.Count.ToString())))));
            return Object(members);
        }

        private static string Source(QuestDefinition quest)
        {
            return Object(new[]
            {
                ("questId", Quote(quest.QuestId)), ("hour", quest.Hour.ToString()), ("timerMs", quest.TimerMs.ToString()),
                ("opponentProfile", Quote(quest.OpponentProfile)),
                ("heroProfiles", "[" + string.Join(",", quest.HeroProfiles.Select(Quote)) + "]"),
                ("playerDeckId", Quote(quest.PlayerDeck.DeckId)), ("enemyDeckId", Quote(quest.EnemyDeck.DeckId)),
                ("enemyHeroName", Quote(quest.EnemyHeroName)), ("enemyClass", Quote(quest.EnemyClassId)),
                ("enemyHealth", quest.EnemyHealth.ToString()), ("enemyArmor", quest.EnemyArmor.ToString())
            });
        }

        private static string Object(IEnumerable<(string Name, string Json)> members)
        {
            return "{" + string.Join(",", members.Select(member => Quote(member.Name) + ":" + member.Json)) + "}";
        }

        // Escapes like JSON.stringify for the characters that card texts can hold.
        private static string Quote(string text)
        {
            var result = new StringBuilder("\"");
            foreach (var symbol in text)
            {
                if (symbol == '"' || symbol == '\\')
                    result.Append('\\').Append(symbol);
                else if (symbol == '\n')
                    result.Append("\\n");
                else
                    result.Append(symbol);
            }
            return result.Append('"').ToString();
        }

        private static string Text(IReadOnlyDictionary<string, CardField> fields, string name)
        {
            return fields.TryGetValue(name, out var field) ? field.Text : null;
        }

        private static int? Number(IReadOnlyDictionary<string, CardField> fields, string name)
        {
            return fields.TryGetValue(name, out var field) ? field.Number : null;
        }

        private static string Source<T>(IReadOnlyDictionary<string, T> table, T? target) where T : struct
        {
            return target == null ? null : table.Single(entry => entry.Value.Equals(target.Value)).Key;
        }

        private void CheckTable<T>(IReadOnlyDictionary<string, T> table, string fieldName, params string[] unused) where T : struct, Enum
        {
            Assert.That(table.Values, Is.Unique, fieldName);
            Assert.That(table.Values, Is.EquivalentTo(Enum.GetValues(typeof(T))), fieldName);
            var used = _data.Cards.Concat(_data.Tokens)
                .SelectMany(card => card.Fields)
                .Where(field => field.Name == fieldName)
                .Select(field => field.Text)
                .Distinct();
            Assert.That(table.Keys.Except(unused), Is.EquivalentTo(used), fieldName);
        }
    }
}
