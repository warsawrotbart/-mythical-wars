using System.Linq;
using System.Reflection;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using MythicalWars.Engine.Saves;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Engine.Tests
{
    public sealed class ResurrectionIntegrationTests
    {
        [Test]
        public void ResurrectionSkipsCorpseCostDeathsAndDoesNotRecycleAfterLoad()
        {
            var data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/MythicalWars/Data/card-data.json").text);
            var deck = data.Decks.Single(d => d.DeckId == "D_VARGIN");
            var e = BattleEngine.Create(data, deck, deck,
                new BattleOptions { FirstPlayer = 0, Seed = 41, Hour = 12 });
            Assert.That(e.ConfirmMulligan().Ok);
            var owner = e.State.Players[0];
            var enemy = e.State.Players[1];
            var blocker = new Minion { Uid = "test-blocker", CardId = "NEU-036", Attack = 90, Health = 99, MaxHealth = 99 };
            enemy.BoardList.Add(blocker);
            foreach (var paid in new[] { false, true })
            {
                var minion = new Minion
                {
                    Uid = paid ? "corpse-funded" : "ordinary",
                    CardId = "NEU-036", Attack = 1, Health = 1, MaxHealth = 1,
                    Ready = true, SummonedWithCorpses = paid
                };
                owner.BoardList.Add(minion);
                Assert.That(e.Attack(0, minion.Uid, Target.Minion(1, blocker.Uid)).Ok);
            }
            Assert.That(owner.Graveyard.Select(g => g.SummonedWithCorpses), Is.EqualTo(new[] { false, true }));
            var revive = typeof(BattleEngine).GetMethod("ResurrectRandom", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(revive.Invoke(e, new object[] { 0, 6, "test" }), Is.False);
            Assert.That(revive.Invoke(e, new object[] { 0, 5, "test" }), Is.True);
            Assert.That(owner.Graveyard.Single().Uid, Is.EqualTo("corpse-funded"));
            Assert.That(owner.Board.Single().WasResurrected, Is.True);

            var restored = BattleSave.Parse(data, new BattleSave(e, deck, deck).ToJson()).Engine;
            var restoredOwner = restored.State.Players[0];
            var restoredMinion = restoredOwner.Board.Single();
            Assert.That(restoredMinion.WasResurrected, Is.True);
            Assert.That(restoredOwner.Graveyard.Single().SummonedWithCorpses, Is.True);
            restoredMinion.Ready = true;
            Assert.That(restored.Attack(0, restoredMinion.Uid, Target.Minion(1, blocker.Uid)).Ok);
            Assert.That(restoredOwner.Board, Is.Empty);
            Assert.That(restoredOwner.Graveyard.Single().Uid, Is.EqualTo("corpse-funded"));
            Assert.That(revive.Invoke(restored, new object[] { 0, 0, "test" }), Is.False);
        }
    }
}
