using System.Linq;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Engine.Tests
{
    // Q010 start as deckgame.js builds it; the expected opponent comes from the quest data.
    public sealed class QuestTests
    {
        private const string ClosedPower = "Сила закрыта для текущего профиля кампании.";

        private CardData _data;
        private QuestDefinition _quest;

        [OneTimeSetUp]
        public void Load()
        {
            _data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/MythicalWars/Data/card-data.json").text);
            _quest = _data.Quests.Single(quest => quest.QuestId == "Q010");
        }

        [TestCase(1u, 0)]
        [TestCase(2u, 1)]
        public void Q010StartsWithTheQuestConditions(uint seed, int firstPlayer)
        {
            var options = BattleOptions.ForQuest(_quest);
            options.Seed = seed;
            options.FirstPlayer = firstPlayer;
            var engine = BattleEngine.Create(_data, _quest.PlayerDeck, _quest.EnemyDeck, options);
            var state = engine.State;
            var player = state.Players[0];
            var enemy = state.Players[1];

            Assert.That(state.Time, Is.EqualTo(8));
            Assert.That(state.TimeMode, Is.EqualTo(TimeMode.Floor));
            Assert.That(state.Players.Select(side => side.HeroProfile), Is.EqualTo(new[] { "campaign", "campaign" }));
            Assert.That(enemy.HeroName, Is.EqualTo(_quest.EnemyHeroName));
            Assert.That(enemy.ClassId, Is.EqualTo(_quest.EnemyClassId));
            Assert.That(enemy.Class, Is.EqualTo(_quest.EnemyClass));
            Assert.That(enemy.Health, Is.EqualTo(_quest.EnemyHealth));
            Assert.That(enemy.Armor, Is.EqualTo(_quest.EnemyArmor));
            Assert.That(player.HeroName, Is.EqualTo(_quest.PlayerDeck.ClassId));
            Assert.That(player.Armor, Is.EqualTo(0));
            Assert.That(engine.HeroPower(0).Reason, Is.EqualTo(ClosedPower));
            Assert.That(engine.HeroPower(1).Reason, Is.EqualTo(ClosedPower));
        }

        [Test]
        public void OptionsAreFreshAndRandomWhereTheWebLeavesThemOut()
        {
            var first = BattleOptions.ForQuest(_quest);
            var second = BattleOptions.ForQuest(_quest);

            Assert.That(first, Is.Not.SameAs(second));
            Assert.That(first.HeroProfiles, Is.Not.SameAs(second.HeroProfiles));
            Assert.That(first.HeroNames, Is.Not.SameAs(second.HeroNames));
            first.HeroProfiles[0] = "demo-unlocked";
            first.HeroNames[0] = "X";
            Assert.That(second.HeroProfiles, Is.EqualTo(new[] { "campaign", "campaign" }));
            Assert.That(second.HeroNames, Is.EqualTo(new[] { null, "Міраслаў, настаўнік дружыны" }));
            Assert.That(_quest.HeroProfiles, Is.EqualTo(new[] { "campaign", "campaign" }));
            Assert.That(second.Seed, Is.Null);
            Assert.That(second.FirstPlayer, Is.Null);
            Assert.That(second.Hour, Is.EqualTo(8));
        }
    }
}
