using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using MythicalWars.Engine.Saves;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Engine.Tests
{
    public sealed class BattleSaveTests
    {
        private CardData _data;

        [OneTimeSetUp]
        public void Load()
        {
            _data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/MythicalWars/Data/card-data.json").text);
        }

        [TestCase(8)]
        [TestCase(22)]
        public void BattleContinuesTheSameAfterSaveAndReload(int hour)
        {
            for (var index = 0; index < _data.Decks.Count; index++)
            {
                var player = _data.Decks[index];
                var opponent = _data.Decks[(_data.Decks.Count - 1) - index];
                var original = BattleEngine.Create(_data, player, opponent,
                    new BattleOptions { Seed = (uint)(index + 1), FirstPlayer = index % 2, Hour = hour });
                original.ConfirmMulligan();
                var restored = BattleSave.Parse(_data, new BattleSave(original, player, opponent).ToJson()).Engine;
                for (var turn = 0; turn < 30 && original.State.Phase == BattlePhase.Battle; turn++)
                {
                    var first = original.RunBotTurn(original.State.Turn);
                    var second = restored.RunBotTurn(restored.State.Turn);
                    Assert.That(second.Ok, Is.EqualTo(first.Ok), $"Deck {player.DeckId}, turn {turn}");
                    Assert.That(second.Reason, Is.EqualTo(first.Reason), $"Deck {player.DeckId}, turn {turn}");
                    var expected = new BattleSave(original, player, opponent).ToJson();
                    Assert.That(new BattleSave(restored, player, opponent).ToJson(), Is.EqualTo(expected),
                        $"Deck {player.DeckId}, turn {turn}");
                    restored = BattleSave.Parse(_data, expected).Engine;
                }
            }
        }

        [Test]
        public void TheSaveKeepsTheDecksAndTheQuest()
        {
            var quest = _data.Quests.First();
            var engine = BattleEngine.Create(_data, quest.PlayerDeck, quest.EnemyDeck, BattleOptions.ForQuest(quest));
            var save = BattleSave.Parse(_data, new BattleSave(engine, quest.PlayerDeck, quest.EnemyDeck, quest.QuestId).ToJson());

            Assert.That(save.QuestId, Is.EqualTo(quest.QuestId));
            foreach (var (restored, original) in new[] { (save.PlayerDeck, quest.PlayerDeck), (save.EnemyDeck, quest.EnemyDeck) })
            {
                Assert.That(restored.DeckId, Is.EqualTo(original.DeckId));
                Assert.That(restored.Name, Is.EqualTo(original.Name));
                Assert.That(restored.ClassId, Is.EqualTo(original.ClassId));
                Assert.That(restored.Class, Is.EqualTo(original.Class));
                Assert.That(restored.Source, Is.EqualTo(original.Source));
                Assert.That(restored.HeroName, Is.EqualTo(original.HeroName));
                Assert.That(restored.QuestId, Is.EqualTo(original.QuestId));
                Assert.That(restored.Cards.Select(entry => $"{entry.CardId}x{entry.Count}"),
                    Is.EqualTo(original.Cards.Select(entry => $"{entry.CardId}x{entry.Count}")));
            }
            Assert.That(save.Engine.State.Phase, Is.EqualTo(BattlePhase.Mulligan));
            Assert.That(save.Engine.RecordsSteps, Is.False);
        }

        [TestCase("set", "format", "\"mythical-wars-battle\"", "format: ")]
        [TestCase("set", "version", "2", "version: ")]
        [TestCase("remove", "state.turns", null, "state.turns: field is missing")]
        [TestCase("add", "state.players[0]", null, "state.players[0].x: unknown field")]
        [TestCase("set", "state.cards[0]", "\"XXX-999\"", "state.cards[0]: unknown card")]
        [TestCase("set", "state.players[0].hand[0].cardId", "outside", "state.players[0].hand[0].cardId: card ")]
        [TestCase("set", "state.phase", "\"x\"", "state.phase: ")]
        [TestCase("set", "state.turn", "2", "state.turn: ")]
        [TestCase("set", "state.randomState", "4294967296", "state.randomState: ")]
        [TestCase("set", "state.time", "24", "state.time: ")]
        [TestCase("remove", "state.players[1]", null, "state.players: 2 players expected")]
        [TestCase("set", "questId", "\"Q999\"", "questId: unknown quest")]
        [TestCase("set", "decks[0].counts", "{\"XXX-999\":1}", "decks[0].counts.XXX-999: unknown card")]
        [TestCase("set", "state.players[0].board", "[1]", "state.players[0].board[0]: object expected")]
        [TestCase("set", "state.players[0].weapon", "{\"cardId\":\"KNZ-001\"}", "state.players[0].weapon.")]
        [TestCase("set", "state.winner", "\"nobody\"", "state.winner: ")]
        public void ABrokenSaveIsRejectedWithThePathOfTheField(string change, string path, string value, string message)
        {
            var engine = BattleEngine.Create(_data, _data.Decks[0], _data.Decks[1], new BattleOptions { Seed = 7, FirstPlayer = 0, Hour = 12 });
            engine.ConfirmMulligan();
            var root = JObject.Parse(new BattleSave(engine, _data.Decks[0], _data.Decks[1]).ToJson());
            var token = root.SelectToken(path, true);
            if (change == "remove")
            {
                if (token.Parent is JProperty property)
                    property.Remove();
                else
                    token.Remove();
            }
            else if (change == "add")
                ((JObject)token)["x"] = 1;
            else if (value == "outside")
                token.Replace(_data.CardsById.Keys.First(id => !engine.State.Cards.ContainsKey(id)));
            else
                token.Replace(JToken.Parse(value));

            var error = Assert.Throws<SaveDataException>(() => BattleSave.Parse(_data, root.ToString(Newtonsoft.Json.Formatting.None)));
            Assert.That(error.Message, Does.StartWith(message));
        }

        // A repeated uid in the hands and on the boards breaks the table; a serial below a uid would give it again.
        [TestCase("state.players[0].hand[1].uid", "state.players[0].hand[0].uid", "state.players[0].hand[1].uid: repeated uid")]
        [TestCase("state.players[1].hand[0].uid", "state.players[0].hand[0].uid", "state.players[1].hand[0].uid: repeated uid")]
        [TestCase("state.players[0].board[0].uid", "state.players[1].hand[0].uid", "state.players[1].hand[0].uid: repeated uid")]
        [TestCase("state.serial", "1", "state.serial: at least")]
        [TestCase("state.players[0].graveyard[0].uid", "\"u99999\"", "state.serial: at least 99999 expected (uid at state.players[0].graveyard[0].uid)")]
        public void BadUidsAreRejected(string path, string value, string message)
        {
            var engine = BattleEngine.Create(_data, _data.Decks[0], _data.Decks[1], new BattleOptions { Seed = 7, FirstPlayer = 0, Hour = 12 });
            engine.ConfirmMulligan();
            // The bot plays both sides until the player has a creature and both hands two cards.
            for (var turn = 0; turn < 30 && !(engine.State.Turn == 0 && engine.State.Players[0].Board.Count > 0 &&
                                               engine.State.Players.All(player => player.Hand.Count >= 2)); turn++)
                foreach (var unused in engine.BotTurn(engine.State.Turn))
                {
                }
            Assert.That(engine.State.Phase, Is.EqualTo(BattlePhase.Battle));
            Assert.That(engine.State.Players[0].Board, Is.Not.Empty);
            var root = JObject.Parse(new BattleSave(engine, _data.Decks[0], _data.Decks[1]).ToJson());
            if (path.Contains("graveyard"))
                ((JArray)root.SelectToken("state.players[0].graveyard"))
                    .Add(JObject.Parse("{\"uid\":null,\"cardId\":\"" + engine.State.Players[0].Board[0].CardId +
                                       "\",\"name\":null,\"token\":false,\"turn\":0,\"hour\":12,\"attack\":1,\"health\":0,\"deathId\":null}"));
            var replacement = value.StartsWith("state.") ? root.SelectToken(value, true).DeepClone() : JToken.Parse(value);
            root.SelectToken(path, true).Replace(replacement);

            var error = Assert.Throws<SaveDataException>(() => BattleSave.Parse(_data, root.ToString(Newtonsoft.Json.Formatting.None)));
            Assert.That(error.Message, Does.StartWith(message));
        }

        [TestCase("")]
        [TestCase("not json")]
        [TestCase("[]")]
        [TestCase("{\"format\":\"mythical-wars-unity-battle\",\"version\":1}")]
        public void ATextThatIsNoSaveIsRejected(string json)
        {
            Assert.Throws<SaveDataException>(() => BattleSave.Parse(_data, json));
        }

        // How many saved states had each part that the restore must keep.
    }
}
