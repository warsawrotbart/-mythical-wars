using System.Linq;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Engine.Tests
{
    public sealed class FieldHealerTests
    {
        private static BattleEngine Start(int health, bool includeHerbalist = false)
        {
            var data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/MythicalWars/Data/card-data.json").text);
            var deck = new DeckDefinition("field-healer-test", "Test", "Воин", CardClass.Warrior, "",
                includeHerbalist ? new[] { new DeckEntry("NEU-048", 16), new DeckEntry("NEU-006", 1) } : new[] { new DeckEntry("NEU-048", 16) });
            var game = BattleEngine.Create(data, deck, deck,
                new BattleOptions { Seed = 1, FirstPlayer = 0, Hour = 12 });
            game.ConfirmMulligan();
            game.State.Players[0].Health = health;
            game.State.Players[0].Mana = 10;
            game.State.Players[0].HandList.Clear();
            game.State.Players[0].HandList.Add(new HandCard("test-healer", "NEU-048"));
            return game;
        }

        private static Minion Wounded(string uid, int hp, int max) =>
            new Minion { Uid = uid, CardId = "NEU-048", Name = uid, Health = hp, MaxHealth = max, Attack = 4 };

        [Test]
        public void HerbalistRaisesHealthForAllLivingBoardPeasantsAndOnlyAtOwnerTurnEnd()
        {
            var game = Start(30, includeHerbalist: true);
            game.RecordsSteps = true;
            var owner = game.State.Players[0];
            var opponent = game.State.Players[1];
            owner.HandList.Add(new HandCard("test-herbalist", "NEU-006"));
            Assert.That(game.PlayCard(0, "test-herbalist").Ok, Is.True);
            var herbalist = owner.BoardList.Single();
            Assert.That(herbalist.Subtype, Is.EqualTo(CardSubtype.Peasant));
            var selfHealth = herbalist.Health;
            var selfMax = herbalist.MaxHealth;
            var ally = Wounded("ally-peasant", 2, 5);
            ally.Subtype = CardSubtype.Peasant;
            owner.BoardList.Add(ally);
            var enemy = Wounded("enemy-peasant", 4, 4);
            enemy.Subtype = CardSubtype.Peasant;
            opponent.BoardList.Add(enemy);
            var other = Wounded("not-peasant", 1, 5);
            opponent.BoardList.Add(other);
            game.TakeSteps();
            Assert.That(game.EndTurn(0).Ok, Is.True);
            var steps = game.TakeSteps();
            Assert.That(steps.Count(step => step.Kind == BattleStepKind.Buff), Is.EqualTo(3));
            Assert.That(steps.Any(step => step.Kind == BattleStepKind.Heal), Is.False);
            Assert.That(new[] { herbalist.Health, herbalist.MaxHealth, ally.Health, ally.MaxHealth, enemy.Health, enemy.MaxHealth, other.Health, other.MaxHealth },
                Is.EqualTo(new[] { selfHealth + 1, selfMax + 1, 3, 6, 5, 5, 1, 5 }));
            Assert.That(game.EndTurn(1).Ok, Is.True);
            Assert.That(game.TakeSteps().Any(step => step.Kind == BattleStepKind.Buff), Is.False);
            Assert.That(new[] { ally.Health, ally.MaxHealth, enemy.Health, enemy.MaxHealth }, Is.EqualTo(new[] { 3, 6, 5, 5 }));
        }

        [TestCase(8, true)]
        [TestCase(28, false)]
        [TestCase(30, false)]
        public void BotWeighsHealingItsHeroOrUsefulCreatureAndNeverHealsEnemy(int health, bool heroFirst)
        {
            var game = Start(health);
            var ally = Wounded("ally", 2, 8);
            var enemy = Wounded("enemy", 1, 10);
            game.State.Players[0].BoardList.Add(ally);
            game.State.Players[1].BoardList.Add(enemy);
            game.State.Players[1].Health = 1;
            var move = game.BotTurn(0).First();
            Assert.That(move.Kind, Is.EqualTo(BotActionKind.Play));
            Assert.That(game.State.Players[0].Health, Is.EqualTo(heroFirst ? health + 6 : health));
            Assert.That(ally.Health, Is.EqualTo(heroFirst ? 2 : 8));
            Assert.That(enemy.Health, Is.EqualTo(1));
            Assert.That(game.State.Players[1].Health, Is.EqualTo(1));
        }

        [Test]
        public void WithoutWoundedAlliesBotDoesNotHealOpponent()
        {
            var game = Start(30);
            var enemy = Wounded("enemy", 1, 10);
            game.State.Players[1].BoardList.Add(enemy);
            var move = game.BotTurn(0).First();
            Assert.That(move.Kind, Is.EqualTo(BotActionKind.Play));
            Assert.That(enemy.Health, Is.EqualTo(1));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ShortenedTextDoesNotChangeThePlayersTargets(bool hero)
        {
            var game = Start(15);
            var enemy = Wounded("enemy", 2, 10);
            game.State.Players[1].BoardList.Add(enemy);
            game.State.Players[1].Health = 10;
            var target = hero ? Target.Hero(1) : Target.Minion(1, enemy.Uid);
            Assert.That(game.Status(0, "test-healer").TargetMode, Is.EqualTo(TargetMode.Any));
            Assert.That(game.PlayCard(0, "test-healer", target).Ok, Is.True);
            Assert.That(game.State.Players[1].Health, Is.EqualTo(hero ? 16 : 10));
            Assert.That(enemy.Health, Is.EqualTo(hero ? 2 : 8));
        }
    }
}
