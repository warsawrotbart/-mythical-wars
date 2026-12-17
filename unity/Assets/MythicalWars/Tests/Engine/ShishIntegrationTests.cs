using System.Linq;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Engine.Tests
{
    public sealed class ShishIntegrationTests
    {
        private CardData _data;
        private DeckDefinition _shish;
        private DeckDefinition _yaromir;

        [TestCase("D_YAROMIR_START", BattleEngine.YaromirStarterProfile, 0)]
        [TestCase("D_YAROMIR_START", BattleEngine.YaromirStarterProfile, 1)]
        [TestCase("D_START_MILITIA", BattleEngine.PakaciharoshakProfile, 0)]
        [TestCase("D_START_MILITIA", BattleEngine.PakaciharoshakProfile, 1)]
        public void ShishCanFinishBattleOnEitherSideAfterReload(string opponent, string profile, int side)
        {
            var other = _data.Decks.Single(d => d.DeckId == opponent);
            var profiles = new[] { profile, profile };
            profiles[side] = BattleEngine.ShishProfile;
            var battle = BattleEngine.Create(_data, side == 0 ? _shish : other, side == 0 ? other : _shish,
                new BattleOptions { Seed = 47, Hour = 16, FirstPlayer = 0, HeroProfiles = profiles });
            Assert.That(battle.ConfirmMulligan().Ok);
            for (var turn = 0; turn < 120 && battle.State.Phase == BattlePhase.Battle; turn++)
            {
                if (turn == 4)
                {
                    battle = BattleEngine.ReadState(_data, battle.WriteState());
                    Assert.That(battle.State.Players[side].HeroProfile, Is.EqualTo(BattleEngine.ShishProfile));
                }
                Assert.That(battle.RunBotTurn(battle.State.Turn).Ok);
            }
            Assert.That(battle.State.Phase, Is.Not.EqualTo(BattlePhase.Battle));
        }

        [SetUp]
        public void ReadData()
        {
            _data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/MythicalWars/Data/card-data.json").text);
            _shish = _data.Decks.Single(d => d.DeckId == "D_BANDITS_START");
            _yaromir = _data.Decks.Single(d => d.DeckId == "D_YAROMIR_START");
        }

        private BattleEngine Start(int hour = 12)
        {
            var engine = BattleEngine.Create(_data, _shish, _yaromir, new BattleOptions {
                Hour = hour, FirstPlayer = 0, Seed = 41, TimeMode = TimeMode.Off,
                HeroProfiles = new[] { BattleEngine.ShishProfile, BattleEngine.YaromirStarterProfile }
            });
            Assert.That(engine.ConfirmMulligan().Ok);
            engine.State.Players[0].Mana = 10;
            return engine;
        }

        private static Minion Unit(PlayerState player, string uid, string id = "KNZ-002", int hp = 8, int attack = 1)
        {
            var unit = new Minion { Uid = uid, CardId = id, Name = uid, Attack = attack, Health = hp, MaxHealth = hp, Ready = true };
            player.BoardList.Add(unit);
            return unit;
        }

        private static ActionResult Play(BattleEngine engine, string id, Target target = null)
        {
            var player = engine.State.Players[0];
            player.Mana = 10;
            var hand = new HandCard("shish-test-" + player.HandList.Count + "-" + id, id);
            player.HandList.Add(hand);
            return engine.PlayCard(0, hand.Uid, target);
        }

        [Test]
        public void ApprovedDeckIsValidAndAllCardsAreSupported()
        {
            Assert.That(_shish.QuestId, Is.EqualTo("Q015"));
            Assert.That(_shish.Cards.Count, Is.EqualTo(16));
            Assert.That(DeckRules.Total(_shish.Cards), Is.EqualTo(30));
            Assert.That(DeckRules.Check(_shish, _data).Ok);
            Assert.That(_shish.Cards.All(c => BattleEngine.Support(_data.CardsById[c.CardId]) == AbilitySupport.Complete));
            Assert.That(_data.Tokens.Single(t => t.CardId == "TKN-023").Subtype, Is.EqualTo(CardSubtype.Bandit));
            Assert.That(Start().State.Players[0].Health, Is.EqualTo(30));
        }

        [Test]
        public void DayPowerEquipsOneAttackTwoDurability()
        {
            var e = Start();
            var p = e.State.Players[0];
            var power = e.HeroPower(0);
            Assert.That(power.Id, Is.EqualTo(HeroPowerId.ShishBlade));
            Assert.That(power.Cost, Is.EqualTo(2));
            Assert.That(Play(e, "ROG-020").Ok);
            p.Mana = 5;
            Assert.That(e.UseHeroPower(0).Ok);
            Assert.That(p.Mana, Is.EqualTo(3));
            Assert.That(p.Weapon.CardId, Is.EqualTo("TKN-024"));
            Assert.That(p.Weapon.Attack, Is.EqualTo(1));
            Assert.That(p.Weapon.Durability, Is.EqualTo(2));
            Assert.That(e.UseHeroPower(0).Ok, Is.False);
        }

        [Test]
        public void LassoBlocksOnlySelectedEnemyForItsNextTurn()
        {
            var e = Start(22);
            var p = e.State.Players[0];
            var q = e.State.Players[1];
            var chosen = Unit(q, "chosen");
            var untouched = Unit(q, "untouched");
            var ally = Unit(p, "ally");
            Assert.That(e.HeroPower(0).Id, Is.EqualTo(HeroPowerId.ShishLasso));
            Assert.That(e.UseHeroPower(0, Target.Minion(0, ally.Uid)).Ok, Is.False);
            Assert.That(e.UseHeroPower(0, Target.Minion(1, chosen.Uid)).Ok);
            Assert.That(p.Mana, Is.EqualTo(8));
            Assert.That(e.EndTurn(0).Ok);
            Assert.That(e.Attack(1, chosen.Uid, Target.Hero(0)).Ok, Is.False);
            Assert.That(e.Attack(1, untouched.Uid, Target.Hero(0)).Ok);
            Assert.That(e.EndTurn(1).Ok);
            Assert.That(e.EndTurn(0).Ok);
            Assert.That(e.Attack(1, chosen.Uid, Target.Hero(0)).Ok);
        }

        [Test]
        public void SummonsAndRaidBuffUseBanditSubtype()
        {
            var e = Start(22);
            var p = e.State.Players[0];
            var regular = Unit(p, "regular");
            Assert.That(Play(e, "ROG-011").Ok);
            Assert.That(Play(e, "ROG-012").Ok);
            Assert.That(Play(e, "ROG-017").Ok);
            Assert.That(p.Board.Count(m => m.CardId == "TKN-023"), Is.EqualTo(6));
            Assert.That(Play(e, "ROG-014").Ok);
            Assert.That(p.Board.Where(m => m.CardId == "TKN-023").All(m => m.Has(TimedKind.Attack)));
            Assert.That(regular.Has(TimedKind.Attack), Is.False);
            Assert.That(e.EndTurn(0).Ok);
            Assert.That(p.Board.All(m => !m.Has(TimedKind.Attack)));
        }

        [TestCase("ROG-002")]
        [TestCase("ROG-003")]
        public void RushCanImmediatelyAttackOnlyCreatures(string id)
        {
            var e = Start(22);
            var me = e.State.Players[0];
            var opponent = e.State.Players[1];
            var target = Unit(opponent, "target");
            Assert.That(Play(e, id).Ok);
            var unit = me.Board.Single();
            Assert.That(e.AttackStatus(0, unit.Uid, Target.Hero(1)).Ok, Is.False);
            Assert.That(e.Attack(0, unit.Uid, Target.Minion(1, target.Uid)).Ok);
            Assert.That(e.AttackStatus(0, unit.Uid, Target.Minion(1, target.Uid)).Ok, Is.False);
        }

        [Test]
        public void CutthroatChargeCanImmediatelyAttackTheHero()
        {
            var e = Start();
            Assert.That(Play(e, "ROG-005").Ok);
            var cutthroat = e.State.Players[0].Board.Single();
            Assert.That(e.Attack(0, cutthroat.Uid, Target.Hero(1)).Ok);
            Assert.That(e.State.Players[1].Health, Is.EqualTo(27));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CleaveHitsOnlyTheTwoAdjacentUnitsUnlessSilenced(bool silenced)
        {
            var e = Start();
            var me = e.State.Players[0];
            var opponent = e.State.Players[1];
            Assert.That(Play(e, "ROG-005").Ok);
            var cutthroat = me.Board.Single();
            var left = Unit(opponent, "left", attack: 4);
            var middle = Unit(opponent, "middle");
            var right = Unit(opponent, "right", attack: 5);
            var far = Unit(opponent, "far");
            cutthroat.Silenced = silenced;
            if (silenced)
            {
                Assert.That(e.EndTurn(0).Ok);
                Assert.That(e.EndTurn(1).Ok);
            }
            Assert.That(e.Attack(0, cutthroat.Uid, Target.Minion(1, middle.Uid)).Ok);
            Assert.That(cutthroat.Health, Is.EqualTo(2), "only the primary target retaliates");
            Assert.That(middle.Health, Is.EqualTo(5));
            Assert.That(left.Health, Is.EqualTo(silenced ? 8 : 5));
            Assert.That(right.Health, Is.EqualTo(silenced ? 8 : 5));
            Assert.That(far.Health, Is.EqualTo(8));
        }

        [Test]
        public void ConvictDeathrattleSummonsTwoRobbersAndHonorsTheBoardLimit()
        {
            foreach (var crowded in new[] { false, true })
            {
                var e = Start(22);
                var me = e.State.Players[0];
                var them = e.State.Players[1];
                var attacker = Unit(them, "attacker", attack: 3);
                Assert.That(Play(e, "ROG-010").Ok);
                var convict = me.Board.Single();
                if (crowded)
                    for (int i = 0; i < 6; i++) Unit(me, "ally" + i);
                Assert.That(e.EndTurn(0).Ok);
                Assert.That(e.Attack(1, attacker.Uid, Target.Minion(0, convict.Uid)).Ok);
                Assert.That(me.Board.Count(m => m.CardId == "TKN-023"), Is.EqualTo(crowded ? 1 : 2));
            }
        }

        [Test]
        public void FlailmanTargetsEnemyOnlyAndBruteProtectsTheHero()
        {
            var e = Start();
            var me = e.State.Players[0];
            var them = e.State.Players[1];
            var ally = Unit(me, "ally");
            var enemy = Unit(them, "enemy");
            Assert.That(e.IsCardTarget(0, "ROG-006", Target.Minion(0, ally.Uid)), Is.False);
            Assert.That(Play(e, "ROG-006", Target.Minion(1, enemy.Uid)).Ok);
            Assert.That(enemy.Health, Is.EqualTo(6));
            Assert.That(Play(e, "ROG-008").Ok);
            Assert.That(e.EndTurn(0).Ok);
            var brute = me.Board.Single(m => m.CardId == "ROG-008");
            Assert.That(brute.Taunt, Is.True);
            Assert.That(e.AttackStatus(1, enemy.Uid, Target.Hero(0)).Ok, Is.False);
            Assert.That(e.AttackStatus(1, enemy.Uid, Target.Minion(0, brute.Uid)).Ok);
        }

        [Test]
        public void BotChoosesAThreeTargetCleaveInsteadOfAnEdge()
        {
            var e = Start();
            var me = e.State.Players[0];
            var enemy = e.State.Players[1];
            Assert.That(Play(e, "ROG-005").Ok);
            me.HandList.Clear();
            me.Mana = 0;
            var left = Unit(enemy, "left", hp: 2);
            var mid = Unit(enemy, "middle", hp: 2);
            var right = Unit(enemy, "right", hp: 2);
            var action = e.BotTurn(0).First();
            Assert.That(action.Kind, Is.EqualTo(BotActionKind.Attack));
            Assert.That(action.Target.Uid, Is.EqualTo(mid.Uid));
            Assert.That(enemy.Board, Is.Empty);
        }

        [Test]
        public void BotUsesPoacherWithoutHarmingItsOwnUnitAndKeepsIdleRaid()
        {
            var e = Start();
            var me = e.State.Players[0];
            var ally = Unit(me, "ally", id: "ROG-001");
            ally.Ready = false;
            me.HandList.Clear();
            me.HandList.Add(new HandCard("poacher", "ROG-004"));
            me.HandList.Add(new HandCard("raid", "ROG-014"));
            me.Mana = 4;
            var actions = e.BotTurn(0).ToArray();
            Assert.That(actions.Any(a => a.CardId == "ROG-004"));
            Assert.That(actions.Any(a => a.CardId == "ROG-014"), Is.False);
            Assert.That(ally.Health, Is.EqualTo(8));
            Assert.That(me.Hand.Any(h => h.CardId == "ROG-014"));
        }

        [Test]
        public void BotUsesAmbushOnTheTargetItCanKill()
        {
            var e = Start();
            var me = e.State.Players[0];
            var enemy = e.State.Players[1];
            me.HandList.Clear();
            me.HandList.Add(new HandCard("ambush", "ROG-013"));
            me.Mana = 2;
            Unit(enemy, "big", hp: 7, attack: 5);
            var killable = Unit(enemy, "killable", hp: 2, attack: 4);
            var action = e.BotTurn(0).First();
            Assert.That(action.CardId, Is.EqualTo("ROG-013"));
            Assert.That(action.Target.Uid, Is.EqualTo(killable.Uid));
        }

        [Test]
        public void BotLassosTheBiggerThreatRatherThanTheLowestHealth()
        {
            var e = Start(22);
            var me = e.State.Players[0];
            var enemy = e.State.Players[1];
            me.HandList.Clear();
            me.Mana = 2;
            Unit(enemy, "weak", hp: 1, attack: 1);
            var big = Unit(enemy, "big", hp: 6, attack: 6);
            var action = e.BotTurn(0).First();
            Assert.That(action.Kind, Is.EqualTo(BotActionKind.HeroPower));
            Assert.That(action.Target.Uid, Is.EqualTo(big.Uid));
        }

        [Test]
        public void BotUsesItsHealthyHeroToClearTauntThenAttacksFaceWithCreature()
        {
            var e = Start();
            var me = e.State.Players[0];
            var enemy = e.State.Players[1];
            me.Health = 25;
            Assert.That(Play(e, "ROG-020").Ok);
            var ally = Unit(me, "ally", attack: 3);
            var guard = Unit(enemy, "guard", hp: 2, attack: 2);
            guard.Taunt = true;
            me.HandList.Clear();
            me.Mana = 0;
            var actions = e.BotTurn(0).ToArray();
            Assert.That(actions[0].Kind, Is.EqualTo(BotActionKind.Attack));
            Assert.That(actions[0].AttackerUid, Is.Null);
            Assert.That(actions[0].Target.Uid, Is.EqualTo(guard.Uid));
            Assert.That(actions[1].AttackerUid, Is.EqualTo(ally.Uid));
            Assert.That(actions[1].Target.IsHero);
            Assert.That(me.Health, Is.EqualTo(23));
            Assert.That(enemy.Health, Is.EqualTo(27));
        }

        [Test]
        public void BotCombinesTwoAttacksIfTauntCannotBeKilledInOneHit()
        {
            var e = Start();
            var me = e.State.Players[0];
            var enemy = e.State.Players[1];
            me.Health = 25;
            Assert.That(Play(e, "ROG-020").Ok);
            var ally = Unit(me, "ally", hp: 8, attack: 2);
            var guard = Unit(enemy, "guard", hp: 4, attack: 4);
            guard.Taunt = true;
            me.HandList.Clear();
            me.Mana = 0;
            var actions = e.BotTurn(0).Where(a => a.Kind == BotActionKind.Attack).ToArray();
            Assert.That(actions.Length, Is.EqualTo(2));
            Assert.That(actions.All(a => a.Target.Uid == guard.Uid));
            Assert.That(actions.Any(a => a.AttackerUid == ally.Uid));
            Assert.That(enemy.Board, Is.Empty);
        }

        [TestCase(20, 6)]
        [TestCase(25, 30)]
        public void BotSkipsAnUnprofitableOrLethalHeroAttack(int health, int retaliation)
        {
            var e = Start();
            var me = e.State.Players[0];
            var enemy = e.State.Players[1];
            me.Health = health;
            Assert.That(Play(e, "ROG-020").Ok);
            var guard = Unit(enemy, "guard", hp: 8, attack: retaliation);
            guard.Taunt = true;
            me.HandList.Clear();
            me.Mana = 0;
            Assert.That(e.BotTurn(0).Any(a => a.Kind == BotActionKind.Attack), Is.False);
            Assert.That(me.Health, Is.EqualTo(health));
            Assert.That(guard.Health, Is.EqualTo(8));
        }

        [Test]
        public void BotDoesNotReplaceFlailWithWeakerBlade()
        {
            var e = Start();
            Assert.That(Play(e, "ROG-020").Ok);
            var me = e.State.Players[0];
            me.HandList.Clear();
            me.Mana = 2;
            var actions = e.BotTurn(0).ToArray();
            Assert.That(actions.Any(a => a.Kind == BotActionKind.HeroPower), Is.False);
            Assert.That(me.Weapon.CardId, Is.EqualTo("ROG-020"));
        }

        [Test]
        public void TheftMovesTheCardAndPoacherCanTargetAlly()
        {
            var e = Start();
            var p = e.State.Players[0];
            var q = e.State.Players[1];
            var ally = Unit(p, "ally");
            Assert.That(Play(e, "ROG-004", Target.Minion(0, ally.Uid)).Ok);
            Assert.That(ally.Health, Is.EqualTo(6));
            var top = q.Deck[0];
            var count = q.Deck.Count;
            Assert.That(Play(e, "ROG-007").Ok);
            Assert.That(q.Deck.Count, Is.EqualTo(count - 1));
            Assert.That(p.Hand.Any(c => c.CardId == top));
            var before = p.Deck.Count;
            Assert.That(Play(e, "ROG-015").Ok);
            Assert.That(p.Deck.Count, Is.EqualTo(before - 2));
        }
    }
}
