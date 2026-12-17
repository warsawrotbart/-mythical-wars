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
        public void TwilightScytheEquipsWithoutASacrifice()
        {
            var engine = Start("CHR-015", 10);
            var player = engine.State.Players[0];
            player.Mana = 10;
            var card = player.Hand.First(hand => hand.CardId == "CHR-015");
            var cost = engine.CurrentCost(0, card);

            Assert.That(engine.PlayCard(0, card.Uid).Ok, Is.True);
            Assert.That(player.Weapon.CardId, Is.EqualTo("CHR-015"));
            Assert.That(player.Mana, Is.EqualTo(10 - cost));
            Assert.That(player.Hand, Has.No.Member(card));
        }

        [Test]
        public void TwilightScytheDealsThreeToBothBoardsButNotHeroes()
        {
            var engine = BotPosition(12, CardClass.Warlock, "Чернокнижник", "CHR-015");
            var player = engine.State.Players[0];
            var enemy = engine.State.Players[1];
            player.Mana = 6;
            var ally = BotMinion("ally", "NEU-030", 1, 5);
            var spirit = BotMinion("spirit", "TKN-003", 2, 2);
            spirit.CreatureType = CreatureType.Spirit;
            var opponent = BotMinion("enemy", "NEU-030", 1, 4);
            player.BoardList.AddRange(new[] { ally, spirit });
            enemy.BoardList.Add(opponent);
            var heroLife = new[] { player.Health, enemy.Health };
            var status = engine.Status(0, "test-CHR-015");
            Assert.That(status.TargetMode, Is.EqualTo(TargetMode.None));
            Assert.That(engine.PlayCard(0, "test-CHR-015").Ok, Is.True);
            Assert.That(player.Mana, Is.Zero);
            Assert.That(player.Weapon.Attack, Is.EqualTo(4));
            Assert.That(player.Weapon.Durability, Is.EqualTo(2));
            Assert.That(ally.Health, Is.EqualTo(2));
            Assert.That(opponent.Health, Is.EqualTo(1));
            Assert.That(engine.FindMinion(0, "spirit"), Is.Null);
            Assert.That(new[] { player.Health, enemy.Health }, Is.EqualTo(heroLife));
        }

        [Test]
        public void StaffOfTheAbyssCostsFourAndStillSummonsItsShadowOnAttack()
        {
            var engine = BotPosition(12, CardClass.Warlock, "Чернокнижник", "CHR-019");
            var player = engine.State.Players[0];
            player.Mana = 4;
            Assert.That(engine.PlayCard(0, "test-CHR-019").Ok, Is.True);
            Assert.That(player.Mana, Is.Zero);
            Assert.That(player.Weapon.Attack, Is.EqualTo(3));
            Assert.That(player.Weapon.Durability, Is.EqualTo(2));
            Assert.That(engine.Attack(0, null, Target.Hero(1)).Ok, Is.True);
            Assert.That(player.Weapon.Durability, Is.EqualTo(1));
            var shadow = player.BoardList.Single();
            Assert.That(shadow.CardId, Is.EqualTo("TKN-003"));
            Assert.That(shadow.Attack, Is.EqualTo(2));
            Assert.That(shadow.Health, Is.EqualTo(2));
        }

        [TestCase("ARC-004")]
        [TestCase("CHR-010")]
        [TestCase("NCR-022")]
        [TestCase("KNZ-057")]
        [TestCase("CHR-015")]
        public void BotAttacksWithItsCreatureBeforeProfitableSymmetricAreaDamage(string cardId)
        {
            var engine = BotPosition(12, CardClass.Warlock, "Чернокнижник", cardId);
            var player = engine.State.Players[0];
            player.Mana = 10;
            if (cardId == "KNZ-057")
                player.Weapon = new Weapon("CHR-019", "test staff", 3, 2);
            player.BoardList.Add(BotMinion("friendly", "NEU-030", 1, 1));
            var enemy = engine.State.Players[1];
            enemy.BoardList.Add(BotMinion("enemy1", "NEU-030", 4, 2));
            enemy.BoardList.Add(BotMinion("enemy2", "NEU-030", 4, 2));
            var actions = engine.BotTurn(0).Take(2).ToArray();
            Assert.That(actions.Select(action => action.Kind),
                Is.EqualTo(new[] { BotActionKind.Attack, BotActionKind.Play }));
            Assert.That(actions[0].AttackerUid, Is.EqualTo("friendly"));
            Assert.That(actions[1].CardId, Is.EqualTo(cardId));
            Assert.That(player.BoardList, Is.Empty);
            Assert.That(enemy.BoardList, Is.Empty);
        }

        [Test]
        public void BotDoesNotSpendAoeOnAnEmptyEnemyBoard()
        {
            var engine = BotPosition(12, CardClass.Warlock, "Чернокнижник", "ARC-004");
            var player = engine.State.Players[0];
            player.Mana = 4;
            player.BoardList.Add(BotMinion("friendly", "NEU-030", 2, 2));
            var actions = engine.BotTurn(0).ToArray();
            Assert.That(actions.Any(action => action.AttackerUid == "friendly"), Is.True);
            Assert.That(actions.Any(action => action.CardId == "ARC-004"), Is.False);
            Assert.That(player.BoardList.Any(m => m.Uid == "friendly"), Is.True);
        }

        [TestCase("CHR-008")]
        [TestCase("NCR-018")]
        public void BotUsesCheapTokenAgainstTauntBeforeSacrificingIt(string spell)
        {
            var engine = BotPosition(12, CardClass.Warlock, "Чернокнижник", spell);
            var player = engine.State.Players[0];
            player.Mana = 3;
            var guard = BotMinion("guard", "NEU-030", 0, 1);
            guard.Taunt = true;
            engine.State.Players[1].BoardList.Add(guard);
            var token = BotMinion("cheap-token", "TKN-001", 1, 1);
            token.Token = true;
            player.BoardList.Add(token);
            player.BoardList.Add(BotMinion("valuable", "NEU-030", 4, 5));
            var actions = engine.BotTurn(0).Take(2).ToArray();
            Assert.That(actions[0].AttackerUid, Is.EqualTo("cheap-token"));
            Assert.That(actions[0].Target.Uid, Is.EqualTo("guard"));
            Assert.That(actions[1].CardId, Is.EqualTo(spell));
            Assert.That(actions[1].Target.Uid, Is.EqualTo("cheap-token"));
            Assert.That(engine.FindMinion(0, "valuable"), Is.Not.Null);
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

        [TestCase(5, false)]
        [TestCase(6, true)]
        [TestCase(12, true)]
        [TestCase(17, true)]
        [TestCase(18, false)]
        [TestCase(22, false)]
        public void LesavikDayAuraHidesOtherAlliesAndShowsDeathrattle(int hour, bool stealth)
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

            var board = engine.Snapshot().Sides[0].Board;
            Assert.That(board.Single(minion => minion.Uid == beast.Uid).Stealth, Is.EqualTo(stealth));
            Assert.That(board.Single(minion => minion.Uid == human.Uid).Stealth, Is.EqualTo(stealth));
            Assert.That(beast.Stealth || human.Stealth, Is.False, "Aura must not mutate granted Stealth.");
            var lesavik = board.Single(minion => minion.CardId == "HLS-008");
            Assert.That(lesavik.Stealth, Is.False);
            Assert.That(lesavik.Deathrattle, Is.True);
        }

        [Test]
        public void LesavikAuraHidesLaterCreaturesAndImmediatelyRehidesAttackers()
        {
            var engine = Start("HLS-008", 12);
            var player = engine.State.Players[0];
            player.Mana = 10;
            var card = player.Hand.First(hand => hand.CardId == "HLS-008");
            Assert.That(engine.PlayCard(0, card.Uid).Ok, Is.True);

            var ally = new Minion { Uid = "late-ally", CardId = "KNZ-002", Attack = 2, Health = 6, MaxHealth = 6, Ready = true };
            player.BoardList.Add(ally);
            var target = Target.Minion(0, ally.Uid);
            Assert.That(engine.Snapshot().Sides[0].Board.Single(m => m.Uid == ally.Uid).Stealth, Is.True);
            Assert.That(engine.IsCardTarget(1, "ARC-001", target), Is.False);
            Assert.That(engine.IsCardTarget(0, "ARC-003", target), Is.True);

            Assert.That(engine.Attack(0, ally.Uid, Target.Hero(1)).Ok, Is.True);
            Assert.That(ally.Attacked, Is.True);
            Assert.That(engine.Snapshot().Sides[0].Board.Single(m => m.Uid == ally.Uid).Stealth, Is.True);
            Assert.That(engine.EligibleAttackTargets(1).Any(t => t.Uid == ally.Uid), Is.False);
        }

        [TestCase(5, false)]
        [TestCase(17, true)]
        public void LesavikAuraFollowsTheClockWithoutRemovingOtherStealth(int hour, bool initial)
        {
            var engine = Start("HLS-008", hour);
            var player = engine.State.Players[0];
            player.Mana = 10;
            var ordinary = new Minion { Uid = "ordinary", CardId = "KNZ-002", Health = 5, MaxHealth = 5 };
            var hidden = new Minion { Uid = "already-hidden", CardId = "KNZ-002", Health = 5, MaxHealth = 5, Stealth = true };
            player.BoardList.Add(ordinary);
            player.BoardList.Add(hidden);
            Assert.That(engine.PlayCard(0, player.Hand.First(hand => hand.CardId == "HLS-008").Uid).Ok, Is.True);

            Assert.That(engine.Snapshot().Sides[0].Board.Single(m => m.Uid == ordinary.Uid).Stealth, Is.EqualTo(initial));
            Assert.That(engine.EndTurn(0).Ok, Is.True);
            var board = engine.Snapshot().Sides[0].Board;
            Assert.That(board.Single(m => m.Uid == ordinary.Uid).Stealth, Is.EqualTo(!initial));
            Assert.That(board.Single(m => m.Uid == hidden.Uid).Stealth, Is.True);
            Assert.That(engine.IsCardTarget(1, "ARC-001", Target.Minion(0, ordinary.Uid)), Is.EqualTo(initial));
        }

        [Test]
        public void LesavikAuraVanishesOnDeathWithoutRemovingOtherStealth()
        {
            var engine = Start("HLS-008", 12);
            var player = engine.State.Players[0];
            var opponent = engine.State.Players[1];
            player.Mana = 10;
            var ordinary = new Minion { Uid = "ordinary", CardId = "KNZ-002", Health = 5, MaxHealth = 5 };
            var hidden = new Minion { Uid = "already-hidden", CardId = "KNZ-002", Health = 5, MaxHealth = 5, Stealth = true };
            player.BoardList.Add(ordinary);
            player.BoardList.Add(hidden);
            Assert.That(engine.PlayCard(0, player.Hand.First(hand => hand.CardId == "HLS-008").Uid).Ok, Is.True);
            var source = player.BoardList.Single(m => m.CardId == "HLS-008");
            Assert.That(engine.EndTurn(0).Ok, Is.True);
            var attacker = new Minion { Uid = "enemy", CardId = "KNZ-002", Attack = 10, Health = 10, MaxHealth = 10, Ready = true };
            opponent.BoardList.Add(attacker);

            Assert.That(engine.Attack(1, attacker.Uid, Target.Minion(0, source.Uid)).Ok, Is.True);
            var board = engine.Snapshot().Sides[0].Board;
            Assert.That(board.Any(m => m.CardId == "HLS-008"), Is.False);
            Assert.That(board.Count(m => m.CardId == "TKN-013" && !m.Stealth), Is.EqualTo(2));
            Assert.That(board.Single(m => m.Uid == ordinary.Uid).Stealth, Is.False);
            Assert.That(board.Single(m => m.Uid == hidden.Uid).Stealth, Is.True);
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
        public void BotRemovesTauntThenWinsWithAttackAndSpell()
        {
            var engine = BotPosition(12, CardClass.Warlock, "Чернокнижник", "ARC-003", "ARC-001", "NEU-030");
            engine.State.Players[0].Mana = 3;
            engine.State.Players[1].Health = 6;
            engine.State.Players[0].BoardList.Add(BotMinion("attacker", "NEU-030", 3, 5));
            var guard = BotMinion("guard", "NEU-030", 0, 2);
            guard.Taunt = true;
            engine.State.Players[1].BoardList.Add(guard);

            Assert.That(engine.RunBotTurn(0).Ok, Is.True);
            Assert.That(engine.State.Winner, Is.EqualTo(BattleWinner.Player));
        }

        [Test]
        public void BotAttacksHeroInsteadOfTradingWithAnOrdinaryMinion()
        {
            var engine = BotPosition(12, CardClass.Warlock, "Чернокнижник", "NEU-030");
            engine.State.Players[0].BoardList.Add(BotMinion("attacker", "NEU-030", 4, 6));
            engine.State.Players[1].BoardList.Add(BotMinion("enemy", "NEU-030", 2, 4));
            var first = engine.BotTurn(0).First();
            Assert.That(first.Kind, Is.EqualTo(BotActionKind.Attack));
            Assert.That(first.Target.IsHero, Is.True);
        }

        [Test]
        public void BotAttacksWithTemporarySummonBeforeSacrificingIt()
        {
            var engine = BotPosition(1, CardClass.Necromancer, "Некромант", "CHR-008", "NEU-030");
            engine.State.Players[0].Mana = 5;
            engine.State.Players[0].BoardList.Add(BotMinion("valuable", "NEU-030", 5, 6));
            var actions = engine.BotTurn(0).Take(3).ToArray();

            Assert.That(actions.Select(action => action.Kind),
                Is.EqualTo(new[] { BotActionKind.HeroPower, BotActionKind.Attack, BotActionKind.Play }));
            Assert.That(actions[1].Target.IsHero, Is.True);
            Assert.That(actions[2].CardId, Is.EqualTo("CHR-008"));
            Assert.That(actions[2].Target.Uid, Is.EqualTo(actions[1].AttackerUid));
            Assert.That(engine.FindMinion(0, "valuable"), Is.Not.Null);
        }

        [Test]
        public void BotCreditsCreatureLeftByDeathrattleWhenPickingSacrifice()
        {
            var engine = BotPosition(12, CardClass.Warlock, "Чернокнижник", "CHR-008", "NEU-030", "ARC-010");
            engine.State.Players[0].Mana = 3;
            engine.State.Players[0].BoardList.Add(BotMinion("plain", "NEU-030", 0, 1));
            engine.State.Players[0].BoardList.Add(BotMinion("egg", "ARC-010", 0, 1));
            var first = engine.BotTurn(0).First();
            Assert.That(first.CardId, Is.EqualTo("CHR-008"));
            Assert.That(first.Target.Uid, Is.EqualTo("egg"));
            Assert.That(engine.State.Players[0].BoardList.Any(minion => minion.CardId == "TKN-018"), Is.True);
        }

        [TestCase(0, false)]
        [TestCase(4, true)]
        public void BotMulliganReplacesExpensiveCardsAndAccountsForDawn(int hour, bool replaceNightCard)
        {
            var engine = BotPosition(hour, CardClass.Warlock, "Чернокнижник", "NEU-030", "CHR-002");
            var selected = engine.BotMulligan(0).ToArray();
            Assert.That(selected, Does.Contain("test-NEU-030"));
            Assert.That(selected.Contains("test-CHR-002"), Is.EqualTo(replaceNightCard));
        }

        private BattleEngine BotPosition(int hour, CardClass heroClass, string classId, params string[] cards)
        {
            var deck = new DeckDefinition("test", "test", classId, heroClass, "",
                cards.Select(id => new DeckEntry(id, 10)).ToArray());
            var engine = BattleEngine.Create(_data, deck, deck, new BattleOptions
            {
                Seed = 1, FirstPlayer = 0, Hour = hour, TimeMode = TimeMode.Floor,
                HeroProfiles = new[] { BattleEngine.ApprovedProfile, BattleEngine.ApprovedProfile }
            });
            engine.ConfirmMulligan();
            engine.State.Players[0].HandList.Clear();
            engine.State.Players[0].HandList.AddRange(cards.Select(id => new HandCard("test-" + id, id)));
            return engine;
        }

        private static Minion BotMinion(string uid, string cardId, int attack, int health)
        {
            return new Minion { Uid = uid, CardId = cardId, Name = uid, Attack = attack, Health = health, MaxHealth = health, Ready = true };
        }

        [Test]
        public void MonsterOfShoResolvesSeparateAttacksAndStopsAtDeath()
        {
            var engine = Start("NEU-030", 12);
            var player = engine.State.Players[0];
            player.Mana = 10;
            var ally = new Minion { Uid = "ally", CardId = "NEU-030", Attack = 20, Health = 30, MaxHealth = 30 };
            var enemy = new Minion { Uid = "enemy", CardId = "NEU-030", Attack = 0, Health = 30, MaxHealth = 30 };
            player.BoardList.Add(ally);
            engine.State.Players[1].BoardList.Add(enemy);
            var card = player.Hand.First(hand => hand.CardId == "NEU-030");

            engine.RecordsSteps = true;
            Assert.That(engine.PlayCard(0, card.Uid).Ok, Is.True);

            Assert.That(player.BoardList.Select(minion => minion.Uid), Is.EqualTo(new[] { "ally" }));
            Assert.That(ally.Health, Is.LessThan(30));
            var attacks = engine.TakeSteps().Where(step => step.Kind == BattleStepKind.Attack).ToList();
            Assert.That(attacks.Last().Uid, Is.EqualTo("ally"));
            Assert.That(enemy.Health, Is.EqualTo(attacks.Count == 2 ? 26 : 30));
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

        [TestCase(12, 0)]
        [TestCase(12, 1)]
        [TestCase(22, 0)]
        [TestCase(22, 1)]
        public void KhapunTakesAnyCreatureIntoCastersHandUntilNextTurn(int hour, int victimOwner)
        {
            var engine = Start("CHR-017", hour);
            var player = engine.State.Players[0];
            var victim = engine.State.Players[victimOwner];
            player.Mana = 10;
            engine.State.CardTable["KNZ-019"] = _data.CardsById["KNZ-019"];
            victim.BoardList.Add(new Minion { Uid = "strong", CardId = "KNZ-019", Attack = 8, Health = 4, MaxHealth = 4 });
            var card = player.Hand.First(hand => hand.CardId == "CHR-017");
            var target = Target.Minion(victimOwner, "strong");
            var before = engine.State.Players[1].Hand.Count;

            Assert.That(engine.IsCardTarget(0, card.CardId, Target.Hero(1)), Is.False);
            Assert.That(engine.IsCardTarget(0, card.CardId, target), Is.True);
            Assert.That(engine.PlayCard(0, card.Uid).Ok, Is.False);
            Assert.That(engine.PlayCard(0, card.Uid, target).Ok, Is.True);
            Assert.That(engine.FindMinion(victimOwner, "strong"), Is.Null);
            Assert.That(engine.State.Players[1].Hand.Count, Is.EqualTo(before));
            Assert.That(victim.GraveyardList, Is.Empty);
            Assert.That(victim.Corpses, Is.Zero);
            var taken = player.Hand.Single(entry => entry.CardId == "KNZ-019");
            Assert.That(engine.PlayCard(0, taken.Uid).Ok, Is.False);

            var loaded = BattleEngine.ReadState(_data, engine.WriteState(includeHistory: true));
            Assert.That(loaded.PlayCard(0, taken.Uid).Ok, Is.False);
            Assert.That(loaded.EndTurn(0).Ok, Is.True);
            Assert.That(loaded.EndTurn(1).Ok, Is.True);
            loaded.State.Players[0].Mana = 0;
            Assert.That(loaded.PlayCard(0, taken.Uid).Ok, Is.False);
            loaded.State.Players[0].Mana = 10;
            Assert.That(loaded.PlayCard(0, taken.Uid).Ok, Is.True);
            Assert.That(loaded.State.Players[0].Board.Any(unit => unit.CardId == "KNZ-019"), Is.True);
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

        [Test]
        public void WaterJetTargetsOnlyEnemyCreaturesAndDealsTwoDamage()
        {
            var engine = Start("ARC-001", 12);
            engine.RecordsSteps = true;
            var player = engine.State.Players[0];
            var opponent = engine.State.Players[1];
            player.Mana = 10;
            var ally = new Minion { Uid = "ally", CardId = "KNZ-002", Health = 4, MaxHealth = 4 };
            var enemy = new Minion { Uid = "enemy", CardId = "KNZ-002", Health = 4, MaxHealth = 4 };
            player.BoardList.Add(ally);
            opponent.BoardList.Add(enemy);
            var card = player.Hand.First(hand => hand.CardId == "ARC-001");
            var cost = engine.CurrentCost(0, card);

            Assert.That(engine.IsCardTarget(0, "ARC-001", Target.Minion(0, ally.Uid)), Is.False);
            Assert.That(engine.IsCardTarget(0, "ARC-001", Target.Hero(1)), Is.False);
            Assert.That(engine.IsCardTarget(0, "ARC-001", Target.Minion(1, enemy.Uid)), Is.True);
            Assert.That(engine.PlayCard(0, card.Uid, Target.Minion(0, ally.Uid)).Ok, Is.False);
            Assert.That(engine.PlayCard(0, card.Uid, Target.Hero(1)).Ok, Is.False);
            Assert.That(player.Mana, Is.EqualTo(10));
            Assert.That(engine.PlayCard(0, card.Uid, Target.Minion(1, enemy.Uid)).Ok, Is.True);
            Assert.That(ally.Health, Is.EqualTo(4));
            Assert.That(enemy.Health, Is.EqualTo(2));
            Assert.That(engine.TakeSteps().Single(step => step.Kind == BattleStepKind.Damage).DamageVisual, Is.EqualTo(DamageVisual.Default));
            Assert.That(player.Mana, Is.EqualTo(10 - cost));
        }

        [TestCase(true, 5)]
        [TestCase(true, 3)]
        [TestCase(false, 5)]
        [TestCase(false, 3)]
        public void IceShardFreezesOnlySurvivors(bool heroTarget, int targetHealth)
        {
            var engine = Start("ARC-003", 12);
            engine.RecordsSteps = true;
            var player = engine.State.Players[0];
            var opponent = engine.State.Players[1];
            player.Mana = 10;
            opponent.Armor = 0;
            opponent.Health = heroTarget ? targetHealth : 20;
            var creature = new Minion { Uid = "ice-target", CardId = "KNZ-002", Health = targetHealth, MaxHealth = targetHealth };
            if (!heroTarget)
                opponent.BoardList.Add(creature);
            var card = player.Hand.First(hand => hand.CardId == "ARC-003");
            var target = heroTarget ? Target.Hero(1) : Target.Minion(1, creature.Uid);

            Assert.That(engine.IsCardTarget(0, "ARC-003", target), Is.True);
            Assert.That(engine.PlayCard(0, card.Uid, target).Ok, Is.True);
            var hit = engine.TakeSteps().Single(step => step.Kind == BattleStepKind.Damage);
            Assert.That(hit.DamageVisual, Is.EqualTo(DamageVisual.Ice));
            Assert.That(hit.Target.IsHero, Is.EqualTo(heroTarget));

            var after = engine.Snapshot().Sides[1];
            if (heroTarget)
            {
                Assert.That(opponent.Health, Is.EqualTo(targetHealth - 3));
                Assert.That(after.HeroFrozen, Is.EqualTo(targetHealth > 3));
            }
            else if (targetHealth > 3)
            {
                Assert.That(creature.Health, Is.EqualTo(targetHealth - 3));
                Assert.That(after.Board.Single().Frozen, Is.True);
            }
            else
                Assert.That(after.Board, Is.Empty);
        }

        [Test]
        public void StrikeFromTheDepthsDamagesAllCreaturesButNeitherHero()
        {
            var engine = Start("ARC-004", 12);
            var player = engine.State.Players[0];
            var opponent = engine.State.Players[1];
            player.Mana = 10;
            var ally = new Minion { Uid = "depths-ally", CardId = "KNZ-002", Health = 6, MaxHealth = 6 };
            var enemy = new Minion { Uid = "depths-enemy", CardId = "KNZ-002", Health = 6, MaxHealth = 6 };
            player.BoardList.Add(ally);
            opponent.BoardList.Add(enemy);
            var playerHealth = player.Health;
            var opponentHealth = opponent.Health;
            var playerArmor = player.Armor;
            var opponentArmor = opponent.Armor;
            var card = player.Hand.First(hand => hand.CardId == "ARC-004");

            Assert.That(engine.PlayCard(0, card.Uid).Ok, Is.True);
            Assert.That(ally.Health, Is.EqualTo(3));
            Assert.That(enemy.Health, Is.EqualTo(3));
            Assert.That(player.Health, Is.EqualTo(playerHealth));
            Assert.That(opponent.Health, Is.EqualTo(opponentHealth));
            Assert.That(player.Armor, Is.EqualTo(playerArmor));
            Assert.That(opponent.Armor, Is.EqualTo(opponentArmor));
        }

        [Test]
        public void LakeOverflowsDealsFiveToAllCreaturesButNeitherHero()
        {
            var engine = Start("ARC-006", 12);
            var player = engine.State.Players[0];
            var opponent = engine.State.Players[1];
            player.Mana = 10;
            var ally = new Minion { Uid = "lake-ally", CardId = "KNZ-002", Health = 8, MaxHealth = 8 };
            var enemy = new Minion { Uid = "lake-enemy", CardId = "KNZ-002", Health = 8, MaxHealth = 8 };
            player.BoardList.Add(ally);
            opponent.BoardList.Add(enemy);
            player.BoardList.Add(new Minion { Uid = "lake-ally-lethal", CardId = "KNZ-002", Health = 5, MaxHealth = 5 });
            opponent.BoardList.Add(new Minion { Uid = "lake-enemy-lethal", CardId = "KNZ-002", Health = 5, MaxHealth = 5 });
            var playerHealth = player.Health;
            var opponentHealth = opponent.Health;
            var playerArmor = player.Armor;
            var opponentArmor = opponent.Armor;
            var card = player.Hand.First(hand => hand.CardId == "ARC-006");

            Assert.That(engine.PlayCard(0, card.Uid).Ok, Is.True);
            Assert.That(player.BoardList.Single(), Is.SameAs(ally));
            Assert.That(opponent.BoardList.Single(), Is.SameAs(enemy));
            Assert.That(ally.Health, Is.EqualTo(3));
            Assert.That(enemy.Health, Is.EqualTo(3));
            Assert.That(player.Health, Is.EqualTo(playerHealth));
            Assert.That(opponent.Health, Is.EqualTo(opponentHealth));
            Assert.That(player.Armor, Is.EqualTo(playerArmor));
            Assert.That(opponent.Armor, Is.EqualTo(opponentArmor));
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
