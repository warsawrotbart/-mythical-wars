using System.Collections.Generic;
using System.IO;
using System.Linq;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Engine.Tests
{
    // Every battle of tests/fixtures/unity_battle_traces.json must end each step in the same state as the web engine.
    public sealed class BattleTraceTests
    {
        private CardData _data;
        private JArray _battles;

        [OneTimeSetUp]
        public void Load()
        {
            _data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/MythicalWars/Data/card-data.json").text);
            _battles = JArray.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "../../tests/fixtures/unity_battle_traces.json")));
        }

        // Recording steps for the screen must not change a battle.
        [TestCase(false)]
        [TestCase(true)]
        public void EveryStepRepeatsTheWebEngine(bool recordsSteps)
        {
            var failures = new List<string>();
            var steps = 0;
            for (var i = 0; i < _battles.Count; i++)
            {
                var failure = Replay((JObject)_battles[i], i, recordsSteps, ref steps);
                if (failure != null)
                    failures.Add(failure);
            }
            Assert.That(failures, Is.Empty, failures.Count + " of " + _battles.Count + " battles diverge");
            Assert.That(_battles.Count, Is.EqualTo(274));
            Assert.That(steps, Is.EqualTo(_battles.Sum(battle => ((JArray)battle["steps"]).Count)));
        }

        private string Replay(JObject battle, int index, bool recordsSteps, ref int steps)
        {
            var engine = BattleEngine.Create(_data, Deck(_data, battle["decks"][0]), Deck(_data, battle["decks"][1]), Options(_data, battle));
            if (Hash(engine) != (string)battle["start"])
                return $"battle {index}: start differs\n{BattleDescription.Of(engine)}";
            engine.RecordsSteps = recordsSteps;
            var number = 0;
            foreach (var step in battle["steps"])
            {
                engine.TakeSteps();
                var type = (string)step[0];
                var args = (JArray)step[2];
                var (ok, reason) = Run(engine, type, (int)step[1], args);
                if (ok != ((int)step[3] == 1) || (reason ?? "") != (string)step[4])
                    return $"battle {index} step {number} {step[0]} {args.ToString(Newtonsoft.Json.Formatting.None)}: {ok} «{reason}», web {step[3]} «{step[4]}»";
                if (Hash(engine) != (string)step[5])
                    return $"battle {index} step {number} {step[0]} {args.ToString(Newtonsoft.Json.Formatting.None)}: state differs\n{BattleDescription.Of(engine)}";
                number++;
                steps++;
            }
            return null;
        }

        // Shared with BattleSaveTests: one recorded step of the web engine on the port.
        internal static (bool Ok, string Reason) Run(BattleEngine engine, string type, int owner, JArray args)
        {
            switch (type)
            {
                case "mulligan":
                    return Result(engine.ConfirmMulligan(args[0].Select(uid => (string)uid)));
                case "bot":
                    return Result(engine.RunBotTurn(owner));
                case "status":
                    var status = engine.Status(owner, (string)args[0]);
                    return (status.Ok, status.Reason);
                case "play":
                    return Result(engine.PlayCard(owner, (string)args[0], Target(args[1]), Choices(args[2]), (int?)args[3]));
                case "attack":
                    return Result(engine.Attack(owner, (string)args[0], Target(args[1])));
                case "power":
                    return Result(engine.UseHeroPower(owner, Target(args[0])));
                default:
                    return Result(engine.EndTurn(owner));
            }
        }

        private static (bool, string) Result(ActionResult result)
        {
            return (result.Ok, result.Reason);
        }

        private static Target Target(JToken token)
        {
            if (token.Type == JTokenType.Null)
                return null;
            return (string)token["kind"] == "hero"
                ? Engine.Battle.Target.Hero((int)token["owner"])
                : Engine.Battle.Target.Minion((int)token["owner"], (string)token["uid"]);
        }

        private static IReadOnlyDictionary<string, IReadOnlyList<string>> Choices(JToken token)
        {
            return token.Type == JTokenType.Null
                ? null
                : ((JObject)token).Properties().ToDictionary(step => step.Name, step => (IReadOnlyList<string>)step.Value.Select(id => (string)id).ToList());
        }

        // A quest battle is started by the quest options of the port; only its seed and first player come from the record.
        internal static BattleOptions Options(CardData data, JToken battle)
        {
            var token = battle["options"];
            if (battle["quest"] != null)
            {
                var options = BattleOptions.ForQuest(data.Quests.Single(quest => quest.QuestId == (string)battle["quest"]));
                options.Seed = (uint)(long)token["seed"];
                options.FirstPlayer = (int)token["firstPlayer"];
                return options;
            }
            return new BattleOptions
            {
                Seed = (uint)(long)token["seed"],
                FirstPlayer = (int)token["firstPlayer"],
                Hour = (int)token["hour"],
                TimeMode = (string)token["timeMode"] == "off" ? TimeMode.Off : (string)token["timeMode"] == "ceil" ? TimeMode.Ceil : TimeMode.Floor,
                HeroProfiles = token["heroProfiles"].Select(profile => (string)profile).ToArray()
            };
        }

        internal static DeckDefinition Deck(CardData data, JToken token)
        {
            if (token.Type == JTokenType.String)
                return data.Decks.First(deck => deck.DeckId == (string)token);
            var classId = (string)token["classId"];
            var cards = ((JObject)token["counts"]).Properties().Select(entry => new DeckEntry(entry.Name, (int)entry.Value)).ToList();
            return new DeckDefinition((string)token["deckId"], (string)token["name"], classId, CardVocabulary.Classes[classId], "", cards);
        }

        internal static string Hash(BattleEngine engine)
        {
            return BattleDescription.Checksum(BattleDescription.Of(engine));
        }
    }
}
