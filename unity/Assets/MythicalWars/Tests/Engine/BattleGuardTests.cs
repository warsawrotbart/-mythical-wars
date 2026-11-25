using System.Linq;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Engine.Tests
{
    // Where the port does not fail as the web engine does: openspec/rules-divergences.md, 6.
    public sealed class BattleGuardTests
    {
        private CardData _data;

        [OneTimeSetUp]
        public void Load()
        {
            _data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/MythicalWars/Data/card-data.json").text);
        }

        [Test]
        public void NightCreatureWithoutATargetIsPaidAndHasNoEffect()
        {
            var engine = Start("CHR-007", 22);
            var player = engine.State.Players[0];
            player.Mana = 10;
            var card = player.Hand.First(hand => hand.CardId == "CHR-007");
            var cost = engine.CurrentCost(0, card);

            Assert.That(engine.PlayCard(0, card.Uid).Ok, Is.True);
            Assert.That(player.Mana, Is.EqualTo(10 - cost));
            Assert.That(player.Board.Count, Is.EqualTo(1));
            Assert.That(player.Hand, Has.No.Member(card));
        }

        [Test]
        public void BotPlaysNightCreatureOnAnEmptyBoard()
        {
            var engine = Start("CHR-007", 22);
            engine.State.Players[0].Mana = 10;

            Assert.That(engine.RunBotTurn(0).Ok, Is.True);
            Assert.That(engine.State.Turn, Is.EqualTo(1));
        }

        [Test]
        public void WeaponThatNeedsATargetIsNotPlayedWithoutIt()
        {
            var engine = Start("CHR-015", 10);
            var player = engine.State.Players[0];
            player.Mana = 10;
            player.BoardList.Add(new Minion { Uid = "m1", CardId = "NEU-045", Name = "", Health = 2, MaxHealth = 2 });
            var card = player.Hand.First(hand => hand.CardId == "CHR-015");

            var result = engine.PlayCard(0, card.Uid);

            Assert.That(result.Ok, Is.False);
            Assert.That(result.RequiresTarget, Is.True);
            Assert.That(player.Mana, Is.EqualTo(10));
            Assert.That(player.Hand, Has.Member(card));
        }

        [TestCase("NEU-023")]
        [TestCase("NEU-048")]
        public void TargetOfNobodyIsRefused(string cardId)
        {
            var engine = Start(cardId, 10);
            var player = engine.State.Players[0];
            player.Mana = 10;
            var card = player.Hand.First(hand => hand.CardId == cardId);

            Assert.That(engine.PlayCard(0, card.Uid, Target.Hero(5)).Ok, Is.False);
            Assert.That(engine.PlayCard(0, card.Uid, Target.Minion(2, "u1")).Ok, Is.False);
            Assert.That(engine.IsHeroPowerTarget(0, Target.Minion(2, "u1")), Is.False);
            Assert.That(player.Mana, Is.EqualTo(10));
        }

        private BattleEngine Start(string cardId, int hour)
        {
            var deck = new DeckDefinition("test", "test", "Чернокнижник", CardClass.Warlock, "", new[] { new DeckEntry(cardId, 30) });
            var engine = BattleEngine.Create(_data, deck, deck, new BattleOptions { Seed = 1, FirstPlayer = 0, Hour = hour });
            engine.ConfirmMulligan();
            return engine;
        }
    }
}
