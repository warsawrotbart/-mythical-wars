using System.Linq;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Engine.Tests
{
    public sealed class NecromancerRevisionTests
    {
        private CardData _data;
        [OneTimeSetUp]
        public void Load() =>
            _data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/MythicalWars/Data/card-data.json").text);

        private BattleEngine Start(params string[] ids)
        {
            var set = ids.Concat(new[] { "NCR-014", "NCR-007", "NEU-030" }).Distinct()
                .Select(id => new DeckEntry(id, 8)).ToArray();
            var deck = new DeckDefinition("necro-test", "Test", "Некромант", CardClass.Necromancer, "", set);
            var engine = BattleEngine.Create(_data, deck, deck,
                new BattleOptions { Seed = 1, FirstPlayer = 0, Hour = 12 });
            engine.ConfirmMulligan();
            engine.State.Players[0].Mana = 10;
            engine.State.Players[0].HandList.Clear();
            engine.State.Players[0].HandList.AddRange(ids.Select(id => new HandCard("test-" + id, id)));
            return engine;
        }

        private static Minion Unit(string uid, int attack, int hp) =>
            new Minion { Uid = uid, CardId = "NEU-030", Name = uid, Attack = attack, Health = hp, MaxHealth = hp, Ready = true };

        [Test]
        public void FeastOfTheDeadCountsThreeFriendlyDeathsAndHealsTenWithoutDrawing()
        {
            var e = Start("NCR-026");
            var me = e.State.Players[0];
            var enemy = e.State.Players[1];
            me.Health = 15;
            var killer = Unit("killer", 10, 30);
            enemy.BoardList.Add(killer);
            var opponents = new[] { Unit("first", 1, 1), Unit("second", 1, 1), Unit("third", 1, 1) };
            me.BoardList.AddRange(opponents);
            Assert.That(e.PlayCard(0, "test-NCR-026").Ok, Is.True);
            Assert.That(e.Snapshot().Sides[0].PublicRituals, Contains.Item("NCR-026"));
            var deck = e.Snapshot().Sides[0].Deck;
            for (int i = 0; i < opponents.Length; i++)
            {
                Assert.That(e.Attack(0, opponents[i].Uid, Target.Minion(1, killer.Uid)).Ok, Is.True);
                Assert.That(me.Health, Is.EqualTo(i == 2 ? 25 : 15));
                Assert.That(e.Snapshot().Sides[0].PublicRituals.Contains("NCR-026"), Is.EqualTo(i < 2));
            }
            Assert.That(e.Snapshot().Sides[0].Deck, Is.EqualTo(deck));
        }

        [Test]
        public void HungerPaysTwoCorpsesForAnyEnemyMinionAndDoesNotSpendMana()
        {
            var e = Start("NCR-024");
            var me = e.State.Players[0];
            var own = Unit("ally", 8, 8);
            var far = Unit("big", 8, 8);
            me.BoardList.Add(own);
            e.State.Players[1].BoardList.Add(far);
            me.Corpses = 1;
            Assert.That(e.PlayCard(0, "test-NCR-024", Target.Minion(1, far.Uid)).Ok, Is.False);
            me.Corpses = 2;
            Assert.That(e.PlayCard(0, "test-NCR-024", Target.Minion(0, own.Uid)).Ok, Is.False);
            Assert.That(e.PlayCard(0, "test-NCR-024", Target.Minion(1, far.Uid)).Ok, Is.True);
            Assert.That(me.Corpses, Is.Zero);
            Assert.That(me.Mana, Is.EqualTo(10));
            Assert.That(e.FindMinion(1, far.Uid), Is.Null);
        }

        [Test]
        public void EndTurnStaffCursesBothBoardsAndSpendsOneDurabilityThenCurseTicksOnBothTurns()
        {
            var e = Start("NCR-030");
            var me = e.State.Players[0];
            var own = Unit("ally", 1, 8);
            var foe = Unit("foe", 1, 8);
            own.CardId = "NCR-011";
            me.BoardList.Add(own);
            e.State.Players[1].BoardList.Add(foe);
            Assert.That(e.PlayCard(0, "test-NCR-030").Ok, Is.True);
            var initial = me.Weapon.Durability;
            var deck = e.Snapshot().Sides[0].Deck;
            Assert.That(e.EndTurn(0).Ok, Is.True);
            Assert.That(own.Cursed && foe.Cursed, Is.True);
            Assert.That(new[] { own.Health, foe.Health }, Is.EqualTo(new[] { 7, 7 }));
            Assert.That(me.Weapon.Durability, Is.EqualTo(initial - 1));
            Assert.That(e.EndTurn(1).Ok, Is.True);
            Assert.That(new[] { own.Health, foe.Health }, Is.EqualTo(new[] { 6, 6 }));
            Assert.That(me.Weapon.Durability, Is.EqualTo(initial - 1));
            Assert.That(e.Snapshot().Sides[0].Deck, Is.EqualTo(deck - 1));
        }

        [Test]
        public void OpenGraveTakesSevenManaAndWaitsForOwnerTurnEnd()
        {
            var e = Start("NCR-027");
            var me = e.State.Players[0];
            me.GraveyardList.Add(new GraveEntry { Uid = "original", CardId = "NCR-014", DeathId = "g1" });
            Assert.That(e.PlayCard(0, "test-NCR-027").Ok, Is.True);
            Assert.That(me.Mana, Is.EqualTo(3));
            Assert.That(me.Board, Is.Empty);
            Assert.That(e.Snapshot().Sides[0].PublicRituals, Contains.Item("NCR-027"));
            Assert.That(e.EndTurn(0).Ok, Is.True);
            Assert.That(me.Board.Single().CardId, Is.EqualTo("NCR-014"));
            Assert.That(me.Graveyard, Is.Empty);
        }

        [Test]
        public void OpenGraveExpiresAfterThreeOwnerTurnEndsEvenWhenOneAttemptFailsAndIsSaved()
        {
            var e = Start("NCR-027");
            Assert.That(e.PlayCard(0, "test-NCR-027").Ok, Is.True);
            Assert.That(e.EndTurn(0).Ok, Is.True); // Empty grave; still spends the first tick.
            Assert.That(e.State.Players[0].Board, Is.Empty);
            Assert.That(e.Snapshot().Sides[0].PublicRituals, Contains.Item("NCR-027"));
            var loaded = BattleEngine.ReadState(_data, e.WriteState(includeHistory: true));
            var me = loaded.State.Players[0];
            for (var i = 0; i < 3; i++)
                me.GraveyardList.Add(new GraveEntry { Uid = "original" + i, CardId = "NCR-014", DeathId = "g" + (i + 1) });

            Assert.That(loaded.EndTurn(1).Ok, Is.True);
            Assert.That(me.Board, Is.Empty, "Opponent turn does not spend or trigger the ritual.");
            Assert.That(loaded.EndTurn(0).Ok, Is.True);
            Assert.That(me.Board.Count, Is.EqualTo(1));
            Assert.That(loaded.Snapshot().Sides[0].PublicRituals, Contains.Item("NCR-027"));
            Assert.That(loaded.EndTurn(1).Ok, Is.True);
            Assert.That(loaded.EndTurn(0).Ok, Is.True);
            Assert.That(me.Board.Count, Is.EqualTo(2));
            Assert.That(loaded.Snapshot().Sides[0].PublicRituals, Does.Not.Contain("NCR-027"));
            Assert.That(loaded.EndTurn(1).Ok, Is.True);
            Assert.That(loaded.EndTurn(0).Ok, Is.True);
            Assert.That(me.Board.Count, Is.EqualTo(2));
            Assert.That(me.Graveyard.Count, Is.EqualTo(1));
        }

        [Test]
        public void StrigaHealsForItsBattlecryDamageAndHasLifestealInCombat()
        {
            var e = Start("NCR-010");
            var me = e.State.Players[0];
            var foe = Unit("foe", 1, 8);
            me.Health = 20;
            e.State.Players[1].BoardList.Add(foe);
            Assert.That(e.PlayCard(0, "test-NCR-010", Target.Minion(1, foe.Uid)).Ok, Is.True);
            Assert.That(foe.Health, Is.EqualTo(6));
            Assert.That(me.Health, Is.EqualTo(22));
            Assert.That(e.Snapshot().Sides[0].Board.Single().Lifesteal, Is.True);
        }
        [Test]
        public void BoneWarriorHasRushAndRevivesOnlyEligibleManaThreePlus()
        {
            var e = Start("NCR-009");
            var me = e.State.Players[0];
            me.Corpses = 4;
            me.GraveyardList.Add(new GraveEntry { Uid = "paid", CardId = "NEU-030", SummonedWithCorpses = true });
            me.GraveyardList.Add(new GraveEntry { Uid = "valid", CardId = "NEU-030" });
            Assert.That(e.PlayCard(0, "test-NCR-009").Ok, Is.True);
            Assert.That(me.Corpses, Is.Zero);
            var bone = me.Board.Single(unit => unit.CardId == "NCR-009");
            Assert.That(new[] { bone.Attack, bone.Health }, Is.EqualTo(new[] { 5, 2 }));
            Assert.That(bone.Ready, Is.True);
            Assert.That(e.Attack(0, bone.Uid, Target.Hero(1)).Ok, Is.False);
            Assert.That(me.Board.Single(unit => unit.CardId == "NEU-030").WasResurrected, Is.True);
            Assert.That(me.Graveyard.Single().Uid, Is.EqualTo("paid"));
        }

        [Test]
        public void VolkhvCursesBothSidesExceptItselfAndReapersSickleCleaves()
        {
            var e = Start("NCR-011", "NCR-029");
            var me = e.State.Players[0];
            var own = Unit("own", 1, 8);
            own.CardId = "NCR-011";
            var foes = new[] { Unit("left", 0, 8), Unit("center", 0, 8), Unit("right", 0, 8) };
            me.BoardList.Add(own);
            e.State.Players[1].BoardList.AddRange(foes);
            Assert.That(e.PlayCard(0, "test-NCR-011").Ok, Is.True);
            var caster = me.Board.Single(unit => unit != own);
            Assert.That(caster.Cursed, Is.False);
            Assert.That(own.Cursed && foes.All(unit => unit.Cursed));
            Assert.That(e.PlayCard(0, "test-NCR-029").Ok, Is.True);
            Assert.That(new[] { me.Weapon.Attack, me.Weapon.Durability }, Is.EqualTo(new[] { 3, 2 }));
            Assert.That(e.Attack(0, null, Target.Minion(1, foes[1].Uid)).Ok, Is.True);
            Assert.That(foes.Select(unit => unit.Health), Is.EqualTo(new[] { 5, 5, 5 }));
            Assert.That(me.Weapon.Durability, Is.EqualTo(1));
            Assert.That(e.EndTurn(0).Ok, Is.True);
            Assert.That(caster.Health, Is.EqualTo(caster.MaxHealth));
            Assert.That(own.Health, Is.EqualTo(7));
            Assert.That(foes.Select(unit => unit.Health), Is.EqualTo(new[] { 4, 4, 4 }));
        }

        [Test]
        public void MixedCostRitualChargesBothResourcesAndNothingWhenUnavailable()
        {
            var e = Start("NCR-025");
            var me = e.State.Players[0];
            me.Corpses = 2;
            Assert.That(e.PlayCard(0, "test-NCR-025").Ok, Is.False);
            Assert.That(new[] { me.Mana, me.Corpses }, Is.EqualTo(new[] { 10, 2 }));
            me.Corpses = 3;
            Assert.That(e.PlayCard(0, "test-NCR-025").Ok, Is.True);
            Assert.That(new[] { me.Mana, me.Corpses }, Is.EqualTo(new[] { 7, 0 }));
        }

        [Test]
        public void ExistingTargetedResurrectionAlsoConsumesItsGraveEntry()
        {
            var e = Start("CHR-021", "CHR-007");
            var me = e.State.Players[0];
            me.GraveyardList.Add(new GraveEntry { Uid = "original", CardId = "CHR-007" });
            Assert.That(e.PlayCard(0, "test-CHR-021", choices:
                new System.Collections.Generic.Dictionary<string, System.Collections.Generic.IReadOnlyList<string>>
                { ["spirits"] = new[] { "grave:original" } }).Ok, Is.True);
            Assert.That(me.Board.Single().WasResurrected, Is.True);
            Assert.That(me.Graveyard, Is.Empty);
        }

    }
}
