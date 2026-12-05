using System.Linq;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using MythicalWars.Engine.Saves;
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

        [TestCase(12, 0)]
        [TestCase(22, 3)]
        public void ForestWolfHasNoDayPenaltyAndSummonsCubsAtNight(int hour, int expectedCubs)
        {
            var engine = Start("HLS-004", hour);
            var player = engine.State.Players[0];
            player.Mana = 10;
            var card = player.Hand.First(hand => hand.CardId == "HLS-004");

            Assert.That(engine.PlayCard(0, card.Uid).Ok, Is.True);

            var wolf = player.BoardList.Single(minion => minion.CardId == "HLS-004");
            var cubs = player.BoardList.Where(minion => minion.CardId == "TKN-012").ToArray();
            Assert.That(engine.EffectiveAttack(wolf), Is.EqualTo(3));
            Assert.That(engine.IncomingMultiplier(wolf), Is.EqualTo(1));
            Assert.That(cubs.Count(), Is.EqualTo(expectedCubs));
            foreach (var cub in cubs)
            {
                Assert.That(cub.Attack, Is.EqualTo(1));
                Assert.That(cub.Health, Is.EqualTo(1));
                Assert.That(engine.Attack(0, cub.Uid, Target.Hero(1)).Ok, Is.False);
            }
        }

        [Test]
        public void BayunBattlecryDoesNotDamageBayun()
        {
            var engine = Start("NEU-043", 22);
            var player = engine.State.Players[0];
            player.Mana = 10;
            var card = player.Hand.First(hand => hand.CardId == "NEU-043");
            engine.RecordsSteps = true;

            Assert.That(engine.PlayCard(0, card.Uid).Ok, Is.True);

            Assert.That(engine.TakeSteps().Any(step =>
                step.Kind == BattleStepKind.Damage && step.Target != null && step.Target.Owner == 0), Is.False);
        }

        [TestCase(12, true)]
        [TestCase(22, false)]
        public void LesavikGrantsDayStealthToOtherAlliesAndShowsDeathrattle(int hour, bool stealth)
        {
            var engine = Start("HLS-008", hour);
            var player = engine.State.Players[0];
            player.Mana = 10;
            var beast = new Minion { Uid = "beast", CardId = "HLS-004", CreatureType = CreatureType.Beast, Health = 3, MaxHealth = 3 };
            var human = new Minion { Uid = "human", CardId = "KNZ-002", CreatureType = CreatureType.Human, Health = 2, MaxHealth = 2 };
            player.BoardList.Add(beast);
            player.BoardList.Add(human);
            var card = player.Hand.First(hand => hand.CardId == "HLS-008");

            Assert.That(engine.PlayCard(0, card.Uid).Ok, Is.True);

            Assert.That(beast.Stealth, Is.EqualTo(stealth));
            Assert.That(human.Stealth, Is.EqualTo(stealth));
            var lesavik = engine.Snapshot().Sides[0].Board.Single(minion => minion.CardId == "HLS-008");
            Assert.That(lesavik.Stealth, Is.False);
            Assert.That(lesavik.Deathrattle, Is.True);
        }

        [Test]
        public void FernFlowerDrawsSelectedCardAndReordersRemainingCards()
        {
            var engine = Start("HLS-010", 12);
            var player = engine.State.Players[0];
            player.Mana = 10;
            player.DeckList.Clear();
            player.DeckList.AddRange(new[] { "HLS-004", "HLS-005", "HLS-006", "HLS-007" });
            foreach (var id in player.DeckList)
                engine.State.CardTable[id] = _data.CardsById[id];
            var card = player.Hand.First(hand => hand.CardId == "HLS-010");
            var spec = engine.Status(0, card.Uid).Choice;
            var options = spec.Steps.Single().Options;
            var order = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.IReadOnlyList<string>>
            {
                ["fernOrder"] = new[] { options[1].Id, options[2].Id, options[0].Id }
            };

            Assert.That(engine.PlayCard(0, card.Uid, choices: order).Ok, Is.True);
            Assert.That(player.Hand.Any(hand => hand.CardId == "HLS-005"), Is.True);
            Assert.That(player.DeckList, Is.EqualTo(new[] { "HLS-006", "HLS-004", "HLS-007" }));
        }

        [Test]
        public void VarginMirageBypassesTauntOnlyForHeroAndBeasts()
        {
            var engine = Start("HLS-011", 12);
            var player = engine.State.Players[0];
            player.Mana = 10;
            player.BoardList.Add(new Minion { Uid = "beast", CardId = "HLS-004", CreatureType = CreatureType.Beast, Health = 3, MaxHealth = 3 });
            player.BoardList.Add(new Minion { Uid = "human", CardId = "KNZ-002", CreatureType = CreatureType.Human, Health = 3, MaxHealth = 3 });
            engine.State.Players[1].BoardList.Add(new Minion { Uid = "guard", CardId = "KNZ-002", Taunt = true, Health = 3, MaxHealth = 3 });
            var card = player.Hand.First(hand => hand.CardId == "HLS-011");

            Assert.That(engine.PlayCard(0, card.Uid).Ok, Is.True);
            Assert.That(engine.EligibleAttackTargets(0).Any(target => target.IsHero), Is.True);
            Assert.That(engine.EligibleAttackTargets(0, "beast").Any(target => target.IsHero), Is.True);
            Assert.That(engine.EligibleAttackTargets(0, "human").Any(target => target.IsHero), Is.False);
        }

        [TestCase(12, 1)]
        [TestCase(22, 0)]
        public void TangledPathProtectsHeroAndDrawsOnlyByDay(int hour, int drawn)
        {
            var engine = Start("HLS-012", hour);
            var player = engine.State.Players[0];
            player.Mana = 10;
            var before = player.DeckList.Count;
            var card = player.Hand.First(hand => hand.CardId == "HLS-012");

            Assert.That(engine.PlayCard(0, card.Uid).Ok, Is.True);
            Assert.That(player.DeckList.Count, Is.EqualTo(before - drawn));
            Assert.That(engine.EligibleAttackTargets(1).Any(target => target.IsHero), Is.False);
        }

        [TestCase(12, true, 6)]
        [TestCase(22, false, 4)]
        public void DabrakhocyAppliesDayLockOrNightCombat(int hour, bool frozen, int health)
        {
            var engine = Start("HLS-006", hour);
            var player = engine.State.Players[0];
            player.Mana = 10;
            var enemy = engine.State.Players[1];
            enemy.BoardList.Add(new Minion { Uid = "left", CardId = "HLS-006", Attack = 1, Health = 6, MaxHealth = 6 });
            enemy.BoardList.Add(new Minion { Uid = "right", CardId = "HLS-006", Attack = 1, Health = 6, MaxHealth = 6 });
            var card = player.Hand.First(hand => hand.CardId == "HLS-006");
            engine.RecordsSteps = true;

            Assert.That(engine.PlayCard(0, card.Uid).Ok, Is.True);
            Assert.That(enemy.BoardList.Select(minion => minion.Health), Is.EqualTo(new[] { health, health }));
            Assert.That(engine.Snapshot().Sides[1].Board.All(minion => minion.Frozen == frozen), Is.True);
            var attacks = engine.TakeSteps().Where(step => step.Kind == BattleStepKind.Attack).ToList();
            Assert.That(attacks.Select(step => step.Uid), Is.EqualTo(frozen ? new string[0] : new[] { "left", "right" }));
        }

        [Test]
        public void MonsterOfShoFightsBothSidesBeforeRemovingTheDead()
        {
            var engine = Start("NEU-030", 12);
            var player = engine.State.Players[0];
            player.Mana = 10;
            var ally = new Minion { Uid = "ally", CardId = "NEU-030", Attack = 20, Health = 30, MaxHealth = 30 };
            var enemy = new Minion { Uid = "enemy", CardId = "NEU-030", Attack = 0, Health = 30, MaxHealth = 30 };
            player.BoardList.Add(ally);
            engine.State.Players[1].BoardList.Add(enemy);
            var card = player.Hand.First(hand => hand.CardId == "NEU-030");

            Assert.That(engine.PlayCard(0, card.Uid).Ok, Is.True);

            Assert.That(player.BoardList.Select(minion => minion.Uid), Is.EqualTo(new[] { "ally" }));
            Assert.That(ally.Health, Is.LessThan(30));
            Assert.That(enemy.Health, Is.LessThan(30));
        }

        [Test]
        public void KlikunReturnsSwallowedCreaturesToTheirOriginalOwnersAfterReload()
        {
            var engine = Start("NEU-032", 12);
            var player = engine.State.Players[0];
            var opponent = engine.State.Players[1];
            player.Mana = 10;
            var ally = new Minion { Uid = "ally", CardId = "NEU-032", Health = 3, MaxHealth = 5 };
            var enemy = new Minion { Uid = "enemy", CardId = "NEU-032", Health = 4, MaxHealth = 4 };
            player.BoardList.Add(ally);
            opponent.BoardList.Add(enemy);
            var card = player.Hand.First(hand => hand.CardId == "NEU-032");

            Assert.That(engine.PlayCard(0, card.Uid).Ok, Is.True);
            Assert.That(player.GraveyardList, Is.Empty);
            Assert.That(opponent.GraveyardList, Is.Empty);
            var klikun = player.BoardList.Single();
            Assert.That(opponent.BoardList, Is.Empty);
            var deck = new DeckDefinition("test", "test", "Чернокнижник", CardClass.Warlock, "", new[] { new DeckEntry("NEU-032", 30) });
            var json = new BattleSave(engine, deck, deck, null).ToJson();
            var restored = BattleSave.Parse(_data, json);
            Assert.That(restored.ToJson(), Is.EqualTo(json));
            engine = restored.Engine;
            player = engine.State.Players[0];
            opponent = engine.State.Players[1];
            opponent.BoardList.Add(new Minion { Uid = "killer", CardId = "NEU-032", Attack = 20, Health = 30, MaxHealth = 30, Ready = true });
            Assert.That(engine.EndTurn(0).Ok, Is.True);

            Assert.That(engine.Attack(1, "killer", Target.Minion(0, klikun.Uid)).Ok, Is.True);
            Assert.That(player.BoardList.Single(minion => minion.Uid == ally.Uid).Health, Is.EqualTo(3));
            Assert.That(opponent.BoardList.Any(minion => minion.Uid == enemy.Uid), Is.True);

        }

        [Test]
        public void HandSpellDamageTracksEveryActiveCat()
        {
            var engine = Start("NEU-023", 12);
            var board = engine.State.Players[0].BoardList;
            Assert.That(engine.Snapshot().Sides[0].Hand.First(card => card.CardId == "NEU-023").SpellDamageBonus, Is.Zero);

            var cat = new Minion { Uid = "cat", CardId = "NEU-022", Health = 2, MaxHealth = 2 };
            board.Add(cat);
            board.Add(new Minion { Uid = "cat2", CardId = "NEU-022", Health = 2, MaxHealth = 2 });
            Assert.That(engine.Snapshot().Sides[0].Hand.First(card => card.CardId == "NEU-023").SpellDamageBonus, Is.EqualTo(4));

            cat.Silenced = true;
            Assert.That(engine.Snapshot().Sides[0].Hand.First(card => card.CardId == "NEU-023").SpellDamageBonus, Is.EqualTo(2));
            board.Clear();
            Assert.That(engine.Snapshot().Sides[0].Hand.First(card => card.CardId == "NEU-023").SpellDamageBonus, Is.Zero);
        }

        [TestCase(12, false)]
        [TestCase(22, true)]
        public void KhapunCanReturnStrongEnemiesOnlyAtNight(int hour, bool allowed)
        {
            var engine = Start("CHR-017", hour);
            var player = engine.State.Players[0];
            var enemy = engine.State.Players[1];
            player.Mana = 10;
            engine.State.CardTable["KNZ-019"] = _data.CardsById["KNZ-019"];
            enemy.BoardList.Add(new Minion { Uid = "strong", CardId = "KNZ-019", Attack = 4, Health = 4, MaxHealth = 4 });
            var card = player.Hand.First(hand => hand.CardId == "CHR-017");
            var target = Target.Minion(1, "strong");
            var before = enemy.Hand.Count;

            Assert.That(engine.IsCardTarget(0, card.CardId, target), Is.EqualTo(allowed));
            if (allowed)
            {
                Assert.That(engine.PlayCard(0, card.Uid, target).Ok, Is.True);
                Assert.That(enemy.BoardList, Is.Empty);
                Assert.That(enemy.Hand.Count, Is.EqualTo(before + 1));
                Assert.That(enemy.GraveyardList, Is.Empty);
            }
        }

        [TestCase(12)]
        [TestCase(22)]
        public void MeneskPowersSpendTwoMana(int hour)
        {
            var engine = Start("CHR-002", hour);
            var player = engine.State.Players[0];
            player.HeroProfile = BattleEngine.MeneskProfile;
            player.Mana = 2;
            if (hour == 12)
            {
                var enemy = new Minion { Uid = "enemy", CardId = "CHR-002", Health = 2, MaxHealth = 2 };
                engine.State.Players[1].BoardList.Add(enemy);
                Assert.That(engine.IsHeroPowerTarget(0, Target.Hero(1)), Is.False);
                Assert.That(engine.UseHeroPower(0, Target.Minion(1, enemy.Uid)).Ok, Is.True);
                Assert.That(enemy.Health, Is.EqualTo(1));
            }
            else
            {
                Assert.That(engine.UseHeroPower(0, null).Ok, Is.True);
                var token = player.BoardList.Single();
                Assert.That(token.CardId, Is.EqualTo("TKN-002"));
                Assert.That(token.Attack, Is.EqualTo(1));
                Assert.That(token.Health, Is.EqualTo(1));
            }
            Assert.That(player.Mana, Is.Zero);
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
