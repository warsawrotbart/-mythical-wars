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
    // A battle restored from its save must continue exactly as the web engine: every battle of
    // tests/fixtures/unity_battle_traces.json is saved and restored after the start and after its steps (see Sampled),
    // and the restored engine plays the following steps with the recorded hashes.
    public sealed class BattleSaveTests
    {
        // A save and its restore cost ~17-25 ms in the Editor (Debug code): every step of every battle takes ~8 min.
        // The default run restores every step of each sixty-fourth battle and every hundredth and the last step of the
        // others; the explicit run restores every step of every battle.
        private const int EveryStepBattles = 64;
        private const int SampledSteps = 100;

        private CardData _data;
        private JArray _battles;

        [OneTimeSetUp]
        public void Load()
        {
            _data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/MythicalWars/Data/card-data.json").text);
            _battles = JArray.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "../../tests/fixtures/unity_battle_traces.json")));
        }

        [Test]
        [Timeout(900000)]
        public void EveryBattleContinuesFromItsSave()
        {
            Check(Sampled);
        }

        [Test]
        [Explicit("~8 min: every step of every battle")]
        [Timeout(1800000)]
        public void EveryBattleContinuesFromItsSaveAfterEveryStep()
        {
            Check((battle, step, steps) => true);
        }

        private void Check(Func<int, int, int, bool> restores)
        {
            var watch = Stopwatch.StartNew();
            var failures = new List<string>();
            var coverage = new Coverage();
            for (var i = 0; i < _battles.Count; i++)
            {
                var failure = Replay((JObject)_battles[i], i, coverage, restores);
                if (failure != null)
                    failures.Add(failure);
            }
            watch.Stop();
            TestContext.WriteLine($"BattleSaveTests: {coverage.Saves} saves of {_battles.Count} battles in {watch.Elapsed.TotalSeconds:0.0} s, " +
                                           $"largest file {coverage.LargestFile} characters; {coverage}");

            Assert.That(failures, Is.Empty, failures.Count + " of " + _battles.Count + " battles diverge after a restore");
            Assert.That(_battles.Count, Is.EqualTo(274));
            var expected = 0;
            for (var i = 0; i < _battles.Count; i++)
            {
                var steps = ((JArray)_battles[i]["steps"]).Count;
                var battle = i;
                expected += 1 + Enumerable.Range(0, steps).Count(step => restores(battle, step, steps));
            }
            Assert.That(coverage.Saves, Is.EqualTo(expected));
            foreach (var part in coverage.Parts)
                Assert.That(part.Value, Is.GreaterThan(0), "no saved state with " + part.Key);
        }

        private string Replay(JObject battle, int index, Coverage coverage, Func<int, int, int, bool> restores)
        {
            var playerDeck = BattleTraceTests.Deck(_data, battle["decks"][0]);
            var enemyDeck = BattleTraceTests.Deck(_data, battle["decks"][1]);
            var questId = (string)battle["quest"];
            var engine = BattleEngine.Create(_data, playerDeck, enemyDeck, BattleTraceTests.Options(_data, battle));
            if (BattleTraceTests.Hash(engine) != (string)battle["start"])
                return $"battle {index}: start differs\n{BattleDescription.Of(engine)}";
            var failure = Restore(ref engine, playerDeck, enemyDeck, questId, (string)battle["start"], coverage);
            if (failure != null)
                return $"battle {index} after the start: {failure}";
            var number = 0;
            var steps = ((JArray)battle["steps"]).Count;
            foreach (var step in battle["steps"])
            {
                var args = (JArray)step[2];
                var (ok, reason) = BattleTraceTests.Run(engine, (string)step[0], (int)step[1], args);
                var where = $"battle {index} step {number} {step[0]} {args.ToString(Newtonsoft.Json.Formatting.None)}";
                if (ok != ((int)step[3] == 1) || (reason ?? "") != (string)step[4])
                    return $"{where}: {ok} «{reason}», web {step[3]} «{step[4]}»";
                if (BattleTraceTests.Hash(engine) != (string)step[5])
                    return $"{where}: state differs\n{BattleDescription.Of(engine)}";
                if (restores(index, number, steps))
                {
                    failure = Restore(ref engine, playerDeck, enemyDeck, questId, (string)step[5], coverage);
                    if (failure != null)
                        return $"{where}: {failure}";
                }
                number++;
            }
            return null;
        }

        private static bool Sampled(int battle, int step, int steps)
        {
            return battle % EveryStepBattles == 0 || step % SampledSteps == SampledSteps - 1 || step == steps - 1;
        }

        // Save, parse, save again: the same text; the restored engine replaces the original.
        private string Restore(ref BattleEngine engine, DeckDefinition playerDeck, DeckDefinition enemyDeck, string questId, string hash,
            Coverage coverage)
        {
            coverage.Count(engine.State);
            var json = new BattleSave(engine, playerDeck, enemyDeck, questId).ToJson();
            coverage.LargestFile = Math.Max(coverage.LargestFile, json.Length);
            BattleSave restored;
            try
            {
                restored = BattleSave.Parse(_data, json);
            }
            catch (SaveDataException e)
            {
                return "the save is not read back: " + e.Message;
            }
            var again = restored.ToJson();
            if (again != json)
                return $"the restored save differs\n{json}\n{again}";
            if (BattleTraceTests.Hash(restored.Engine) != hash)
                return $"the restored state differs\n{BattleDescription.Of(restored.Engine)}";
            engine = restored.Engine;
            return null;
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
        private sealed class Coverage
        {
            public readonly Dictionary<string, int> Parts = new Dictionary<string, int>
            {
                ["mulligan phase"] = 0,
                ["ended phase"] = 0,
                ["NEU-001 offers"] = 0,
                ["rituals"] = 0,
                ["scheduled tasks"] = 0,
                ["weapon"] = 0,
                ["timed effects"] = 0,
                ["burning cards"] = 0,
                ["corpses"] = 0,
                ["graveyard"] = 0,
                ["discarded cards"] = 0
            };

            public int Saves;
            public int LargestFile;

            public void Count(BattleState s)
            {
                Saves++;
                Add("mulligan phase", s.Phase == BattlePhase.Mulligan);
                Add("ended phase", s.Phase == BattlePhase.Ended);
                Add("NEU-001 offers", s.DiscoveryOffers.Count > 0);
                Add("rituals", s.Rituals.Count > 0);
                Add("scheduled tasks", s.Scheduled.Count > 0);
                Add("weapon", s.Players.Any(p => p.Weapon != null));
                Add("timed effects", s.Players.Any(p => p.Board.Any(m => m.Timed.Count > 0)));
                Add("burning cards", s.Players.Any(p => p.Hand.Any(h => h.BurnTurnsLeft != null)));
                Add("corpses", s.Players.Any(p => p.Corpses > 0 || p.CorpseLedger.Count > 0));
                Add("graveyard", s.Players.Any(p => p.Graveyard.Count > 0));
                Add("discarded cards", s.Players.Any(p => p.Discarded.Count > 0));
            }

            public override string ToString()
            {
                return string.Join(", ", Parts.Select(part => part.Key + " " + part.Value));
            }

            private void Add(string part, bool present)
            {
                if (present)
                    Parts[part]++;
            }
        }
    }
}
