using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Engine.Tests
{
    public sealed class BattleStepTests
    {
        private CardData _data;

        [OneTimeSetUp]
        public void Load()
        {
            _data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/MythicalWars/Data/card-data.json").text);
        }

        [Test]
        public void NothingIsRecordedByDefault()
        {
            var engine = Start(false);

            engine.EndTurn(0);

            Assert.That(engine.TakeSteps(), Is.Empty);
        }

        [Test]
        public void TradeIsAnAttackThenBothDamagesThenOneWaveOfDeaths()
        {
            var engine = Start(true);
            engine.State.Players[0].BoardList.Add(new Minion { Uid = "mine", CardId = "KNZ-002", Name = "", Attack = 2, Health = 2, MaxHealth = 2, Ready = true });
            engine.State.Players[1].BoardList.Add(new Minion { Uid = "enemy", CardId = "KNZ-002", Name = "", Attack = 2, Health = 2, MaxHealth = 2 });

            Assert.That(engine.Attack(0, "mine", Target.Minion(1, "enemy")).Ok, Is.True);
            var steps = engine.TakeSteps();

            Assert.That(steps.Select(step => step.Kind).Take(4),
                Is.EqualTo(new[] { BattleStepKind.Attack, BattleStepKind.Damage, BattleStepKind.Damage, BattleStepKind.Death }));
            Assert.That(steps.Take(4).Select(step => step.Together), Is.EqualTo(new[] { false, false, true, false }));
            Assert.That(steps[1].Target.Uid, Is.EqualTo("enemy"));
            Assert.That(steps[2].Target.Uid, Is.EqualTo("mine"));
            Assert.That(steps[3].Dead.Select(target => target.Uid), Is.EqualTo(new[] { "mine", "enemy" }));
            Assert.That(steps[2].After.Sides[0].Board.Select(minion => minion.Uid), Is.EqualTo(new[] { "mine" }));
            Assert.That(steps[3].After.Sides.SelectMany(side => side.Board), Is.Empty);
            Assert.That(engine.TakeSteps(), Is.Empty);
        }

        [TestCase(1, false, true)]
        [TestCase(0, false, false)]
        [TestCase(1, true, false)]
        public void PoisonDestroysOnlyAfterPositiveDamageFromAnActiveSource(int attack, bool silenced, bool destroys)
        {
            var engine = Start(true);
            var definition = _data.CardsById["KNZ-002"];
            engine.State.CardTable[definition.CardId] = new CardDefinition(definition.Fields
                .Where(field => field.Name != "keywords")
                .Append(new CardField("keywords", "Яд", null)).ToArray());
            engine.State.Players[0].BoardList.Add(new Minion
                { Uid = "poison", CardId = definition.CardId, Attack = attack, Health = 2, MaxHealth = 2, Ready = true, Silenced = silenced });
            engine.State.Players[1].BoardList.Add(new Minion
                { Uid = "target", CardId = "KNZ-004", Health = 6, MaxHealth = 6 });

            Assert.That(engine.Snapshot().Sides[0].Board.Single().Poison, Is.EqualTo(!silenced));
            Assert.That(engine.Attack(0, "poison", Target.Minion(1, "target")).Ok, Is.EqualTo(attack > 0));
            Assert.That(engine.State.Players[1].BoardList.Count, Is.EqualTo(destroys ? 0 : 1));
            Assert.That(engine.TakeSteps().Any(step => step.DamageVisual == DamageVisual.Poison), Is.EqualTo(destroys));
        }

        [Test]
        public void SnapshotShowsOnlyActiveDeathrattleAndLifesteal()
        {
            var engine = Start(false);
            var board = engine.State.Players[0].BoardList;
            var deathrattle = new Minion { Uid = "death", CardId = "NCR-002", Attack = 1, Health = 2, MaxHealth = 2 };
            var lifesteal = new Minion { Uid = "life", CardId = "NCR-007", Attack = 1, Health = 2, MaxHealth = 2 };
            var plain = new Minion { Uid = "plain", CardId = "KNZ-002", Attack = 1, Health = 2, MaxHealth = 2 };
            board.AddRange(new[] { deathrattle, lifesteal, plain });

            var effects = engine.Snapshot().Sides[0].Board.Select(m => (m.Deathrattle, m.Lifesteal));
            Assert.That(effects, Is.EqualTo(new[] { (true, false), (false, true), (false, false) }));

            deathrattle.NoDeathrattle = true;
            lifesteal.Silenced = true;
            Assert.That(engine.Snapshot().Sides[0].Board.All(m => !m.Deathrattle && !m.Lifesteal), Is.True);

            deathrattle.NoDeathrattle = false;
            deathrattle.Silenced = true;
            Assert.That(engine.Snapshot().Sides[0].Board[0].Deathrattle, Is.False);
        }

        [Test]
        public void EndOfTurnIsTheClockThenTheTurnThenTheDraw()
        {
            var engine = Start(true);

            engine.EndTurn(0);

            Assert.That(engine.TakeSteps().Select(step => (step.Kind, step.Owner)).Take(3), Is.EqualTo(new[]
            {
                (BattleStepKind.Clock, 0), (BattleStepKind.Turn, 1), (BattleStepKind.Draw, 1)
            }));
        }

        [Test]
        public void StepsOfWholeBattlesHideTheBotsCardsAndEndInTheState()
        {
            var kinds = new HashSet<BattleStepKind>();
            foreach (var deck in _data.Decks)
                foreach (var enemy in _data.Decks)
                {
                    var engine = BattleEngine.Create(_data, deck, enemy, Options(7));
                    engine.RecordsSteps = true;
                    engine.ConfirmMulligan();
                    for (var turn = 0; turn < 120 && engine.State.Phase == BattlePhase.Battle; turn++)
                    {
                        engine.RunBotTurn(engine.State.Turn);
                        Check(engine, engine.TakeSteps(), kinds);
                    }
                }
            Assert.That(kinds, Is.SupersetOf(new[]
            {
                BattleStepKind.CardPlayed, BattleStepKind.HeroPower, BattleStepKind.Attack, BattleStepKind.Damage, BattleStepKind.Heal,
                BattleStepKind.Buff, BattleStepKind.Summon, BattleStepKind.Death, BattleStepKind.Draw, BattleStepKind.Turn, BattleStepKind.Clock
            }));
        }

        [Test]
        public void BurntCardLeavesTheHandInItsStep()
        {
            foreach (var owner in new[] { 0, 1 })
            {
                var engine = Start(true);
                if (owner == 1)
                    engine.EndTurn(0);
                var card = engine.State.Players[owner].Hand[0];
                var count = engine.State.Players[owner].Hand.Count;
                card.BurnTurnsLeft = 1;
                card.BurnStartedAt = -1;
                engine.TakeSteps();

                engine.EndTurn(owner);
                var step = engine.TakeSteps().Single(entry => entry.Kind == BattleStepKind.Discard);

                Assert.That(step.Owner, Is.EqualTo(owner));
                Assert.That(step.After.Sides[owner].HandCount, Is.EqualTo(count - 1));
                Assert.That(step.Uid, Is.EqualTo(owner == 0 ? card.Uid : null));
                Assert.That(step.CardId, Is.EqualTo(owner == 0 ? card.CardId : null));
                Assert.That(step.After.Sides[0].Hand.Select(entry => entry.Uid), Has.No.Member(card.Uid));
            }
        }

        [Test]
        public void OverflowOfTheBotIsHidden()
        {
            var engine = Start(true);
            var bot = engine.State.Players[1];
            while (bot.HandList.Count < BattleEngine.MaxHand)
                bot.HandList.Add(new HandCard("x" + bot.HandList.Count, bot.HandList[0].CardId));

            engine.EndTurn(0);
            var step = engine.TakeSteps().Single(entry => entry.Kind == BattleStepKind.Discard);

            Assert.That(step.Owner, Is.EqualTo(1));
            Assert.That(step.Source, Is.EqualTo("deck"));
            Assert.That(step.CardId, Is.Null);
            Assert.That(step.Uid, Is.Null);
        }

        [Test]
        public void HeroPowerIsPaidInItsStep()
        {
            var engine = Start(true);
            var player = engine.State.Players[0];
            player.Mana = 10;
            var cost = engine.HeroPower(0).Cost;

            Assert.That(engine.UseHeroPower(0).Ok, Is.True);
            var step = engine.TakeSteps()[0];

            Assert.That(step.Kind, Is.EqualTo(BattleStepKind.HeroPower));
            Assert.That(step.After.Sides[0].Mana, Is.EqualTo(10 - cost));
            Assert.That(step.After.Sides[0].PowerUsed, Is.True);
        }

        [Test]
        public void RebornCreatureIsNotAmongTheDead()
        {
            var engine = Start(true);
            var board = engine.State.Players[0].BoardList;
            board.Add(new Minion { Uid = "left", CardId = "KNZ-002", Health = 2, MaxHealth = 2 });
            board.Add(new Minion { Uid = "mine", CardId = "KNZ-002", Name = "", Attack = 2, Health = 2, MaxHealth = 2, Ready = true, Reborn = true });
            board.Add(new Minion { Uid = "right", CardId = "KNZ-002", Health = 2, MaxHealth = 2 });
            engine.State.Players[1].BoardList.Add(new Minion { Uid = "enemy", CardId = "KNZ-002", Name = "", Attack = 2, Health = 2, MaxHealth = 2 });

            engine.Attack(0, "mine", Target.Minion(1, "enemy"));
            var steps = engine.TakeSteps();

            Assert.That(steps.Select(step => step.Kind).Skip(3).Take(2), Is.EqualTo(new[] { BattleStepKind.Death, BattleStepKind.Rebirth }));
            Assert.That(steps[3].Dead.Select(target => target.Uid), Is.EqualTo(new[] { "enemy" }));
            Assert.That(steps[4].Uid, Is.EqualTo("mine"));
            Assert.That(engine.State.Players[0].BoardList.Select(minion => minion.Uid),
                Is.EqualTo(new[] { "left", "mine", "right" }));
        }

        [TestCase(12, 1)]
        [TestCase(22, 0)]
        public void TimedEffectIsABuff(int hour, int effectiveDelta)
        {
            var deck = _data.Decks.Single(candidate => candidate.DeckId == "D_WARRIOR_MARCH");
            var engine = BattleEngine.Create(_data, deck, deck, Options(1, hour));
            engine.ConfirmMulligan();
            engine.State.Players[0].Mana = 10;
            engine.State.CardTable["KNZ-001"] = _data.CardsById["KNZ-001"];
            engine.State.Players[0].HandList.Add(new HandCard("timed-effect-card", "KNZ-001"));
            engine.State.Players[0].BoardList.Add(new Minion
            {
                Uid = "mine", CardId = "KNZ-002", Name = "", Attack = 2, Health = 2, MaxHealth = 2, CreatureType = CreatureType.Human, Affinity = TimeAffinity.Day
            });
            engine.RecordsSteps = true;

            Assert.That(engine.PlayCard(0, "timed-effect-card", Target.Minion(0, "mine")).Ok, Is.True);
            var steps = engine.TakeSteps();

            Assert.That(steps.Select(step => step.Kind), Is.EqualTo(new[] { BattleStepKind.CardPlayed, BattleStepKind.Buff }));
            Assert.That(steps[1].Target.Uid, Is.EqualTo("mine"));
            Assert.That(steps[1].Amount, Is.EqualTo(effectiveDelta));
        }

        private static void Check(BattleEngine engine, IReadOnlyList<BattleStep> steps, HashSet<BattleStepKind> kinds)
        {
            foreach (var step in steps)
            {
                kinds.Add(step.Kind);
                Assert.That(step.After.Sides[0].Hand.Count, Is.EqualTo(step.After.Sides[0].HandCount));
                if (step.Kind == BattleStepKind.Summon)
                    Assert.That(step.After.Sides[step.Owner].Board.Select(minion => minion.Uid), Has.Member(step.Uid));
                foreach (var dead in step.Dead)
                    Assert.That(step.After.Sides[dead.Owner].Board.Select(minion => minion.Uid), Has.No.Member(dead.Uid));
                Assert.That(step.After.Sides[1].Hand, Is.Empty);
                if (step.Owner == 1 && (step.Kind == BattleStepKind.Draw || step.Kind == BattleStepKind.Discard))
                {
                    Assert.That(step.Uid, Is.Null);
                    Assert.That(step.CardId, Is.Null);
                }
            }
            if (steps.Count == 0)
                return;
            var last = steps[steps.Count - 1].After;
            Assert.That(last.Sides.Select(side => side.Health), Is.EqualTo(engine.State.Players.Select(player => player.Health)));
            Assert.That(last.Sides.Select(side => side.HandCount), Is.EqualTo(engine.State.Players.Select(player => player.Hand.Count)));
            var shown = engine.Snapshot();
            for (var owner = 0; owner < 2; owner++)
            {
                var player = engine.State.Players[owner];
                var side = shown.Sides[owner];
                Assert.That(side.Health, Is.EqualTo(player.Health));
                Assert.That(side.HandCount, Is.EqualTo(player.Hand.Count));
                Assert.That(side.Board.Select(minion => (minion.Uid, minion.Attack, minion.Health)),
                    Is.EqualTo(player.Board.Select(minion => (minion.Uid, engine.EffectiveAttack(minion), minion.Health))));
            }
            Assert.That(shown.Sides[0].Hand.Select(card => card.Uid), Is.EqualTo(engine.State.Players[0].Hand.Select(card => card.Uid)));
        }

        [Test]
        public void TorchbearerCreatesDayForAdjacentFriendlyHumans()
        {
            var engine = Start(false);
            engine.State.Time = 20;
            var row = engine.State.Players[0].BoardList;
            Minion DayHuman() => new Minion { Affinity = TimeAffinity.Day, CreatureType = CreatureType.Human, Attack = 5 };
            var farLeft = DayHuman();
            var left = DayHuman();
            var right = DayHuman();
            var farRight = DayHuman();
            var enemy = DayHuman();
            var torch = new Minion { CardId = "KNZ-019", Affinity = TimeAffinity.Night, CreatureType = CreatureType.Human, Attack = 3 };
            row.AddRange(new[] { farLeft, left, torch, right, farRight });
            engine.State.Players[1].BoardList.Add(enemy);

            foreach (var neighbor in new[] { left, right })
            {
                Assert.That(engine.IsLocallyBright(neighbor), Is.True);
                Assert.That(engine.EffectiveAttack(neighbor), Is.EqualTo(5));
                Assert.That(engine.IncomingMultiplier(neighbor), Is.EqualTo(1));
            }

            foreach (var unaffected in new[] { farLeft, farRight, enemy })
            {
                Assert.That(engine.IsLocallyBright(unaffected), Is.False);
                Assert.That(engine.EffectiveAttack(unaffected), Is.EqualTo(2));
                Assert.That(engine.IncomingMultiplier(unaffected), Is.EqualTo(2));
            }

            Assert.That(engine.IsLocallyBright(torch), Is.False);
            right.CreatureType = CreatureType.Spirit;
            Assert.That(engine.IsLocallyBright(right), Is.False);
            torch.Silenced = true;
            Assert.That(engine.IsLocallyBright(left), Is.False);
            torch.Silenced = false;
            row.Remove(torch);
            Assert.That(engine.EffectiveAttack(left), Is.EqualTo(2));
        }

        [Test]
        public void ArmorAndGuardRevealSeparatelyBeforeTheRedirectedAttack()
        {
            var deck = _data.Decks.Single(d => d.DeckId == "D_DRAGON");
            var options = Options(1);
            options.FirstPlayer = 0;
            var e = BattleEngine.Create(_data, deck, deck, options);
            e.ConfirmMulligan();
            var defender = e.State.Players[0];
            defender.Traps.AddRange(new[] { "ARC-021", "ARC-022" });
            e.EndTurn(0);
            e.State.Players[1].BoardList.Add(new Minion
                { Uid = "test-attacker", CardId = "ARC-011", Attack = 2, Health = 3, MaxHealth = 3, Ready = true });
            e.RecordsSteps = true;
            Assert.That(e.Attack(1, "test-attacker", Target.Hero(0)).Ok);
            var steps = e.TakeSteps().ToList();
            var reveals = steps.Where(s => s.Kind == BattleStepKind.TrapReveal).ToArray();
            Assert.That(reveals.Select(s => s.CardId), Is.EqualTo(new[] { "ARC-021", "ARC-022" }));
            Assert.That(reveals.All(s => !s.Together));
            Assert.That(reveals.Select(s => s.After.Sides[0].TrapCount), Is.EqualTo(new[] { 1, 0 }));
            Assert.That(steps.IndexOf(reveals[1]), Is.LessThan(steps.FindIndex(s => s.Kind == BattleStepKind.Attack)));
            Assert.That(defender.Armor, Is.EqualTo(8));
            Assert.That(defender.Board.Single().CardId, Is.EqualTo("TKN-020"));
        }

        [TestCase("ARC-021", 0)]
        [TestCase("ARC-021", 1)]
        [TestCase("ARC-022", 0)]
        [TestCase("ARC-022", 1)]
        public void DragonTrapsShowTheirFaceOnlyToTheOwnerUntilTriggered(string id, int owner)
        {
            var deck = _data.Decks.Single(entry => entry.DeckId == "D_DRAGON");
            var options = Options(1);
            options.FirstPlayer = owner;
            var engine = BattleEngine.Create(_data, deck, deck, options);
            engine.ConfirmMulligan();
            engine.RecordsSteps = true;
            var caster = engine.State.Players[owner];
            caster.Mana = 10;
            caster.HandList.Add(new HandCard("test-trap", id));

            Assert.That(engine.PlayCard(owner, "test-trap").Ok, Is.True);
            var placement = engine.TakeSteps().Single(step => step.Kind == BattleStepKind.TrapSet);
            Assert.That(placement.Uid, Is.EqualTo(owner == 0 ? "test-trap" : null));
            Assert.That(placement.CardId, Is.EqualTo(owner == 0 ? id : null));
            Assert.That(placement.PlayedCard?.CardId, Is.EqualTo(owner == 0 ? id : null));
            Assert.That(placement.After.Sides[owner].OwnTraps, Is.EqualTo(owner == 0 ? new[] { id } : new string[0]));
            Assert.That(placement.After.Sides[owner].TrapCount, Is.EqualTo(1));
            engine.EndTurn(owner);
            engine.State.Players[1 - owner].BoardList.Add(new Minion
                { Uid = "test-attacker", CardId = "ARC-011", Attack = 2, Health = 3, MaxHealth = 3, Ready = true });

            Assert.That(engine.Attack(1 - owner, "test-attacker", Target.Hero(owner)).Ok, Is.True);
            var reveal = engine.TakeSteps().Single(step => step.Kind == BattleStepKind.TrapReveal);
            Assert.That(reveal.CardId, Is.EqualTo(id));
            Assert.That(engine.Snapshot().Sides[owner].TrapCount, Is.Zero);
            Assert.That(caster.Health, Is.EqualTo(30));
            if (id == "ARC-021")
                Assert.That(caster.Armor, Is.EqualTo(6));
            else
                Assert.That(caster.BoardList.Single().CardId, Is.EqualTo("TKN-020"));
        }

        [Test]
        public void OpponentSpellPowerIsRevealedOnlyWhenTheSpellIsPlayed()
        {
            var engine = Start(true);
            engine.EndTurn(0);
            engine.TakeSteps();
            var enemy = engine.State.Players[1];
            enemy.Mana = 10;
            engine.State.CardTable["ARC-001"] = _data.CardsById["ARC-001"];
            enemy.HandList.Add(new HandCard("test-water-jet", "ARC-001"));
            enemy.BoardList.Add(new Minion { Uid = "test-cat", CardId = "NEU-022", Health = 2, MaxHealth = 2 });
            var target = new Minion { Uid = "test-victim", CardId = "KNZ-002", Health = 6, MaxHealth = 6 };
            engine.State.Players[0].BoardList.Add(target);

            Assert.That(engine.Snapshot().Sides[1].Hand, Is.Empty);
            Assert.That(engine.PlayCard(1, "test-water-jet", Target.Minion(0, target.Uid)).Ok, Is.True);

            var steps = engine.TakeSteps();
            Assert.That(steps.Single(step => step.Kind == BattleStepKind.CardPlayed).PlayedCard.SpellDamageBonus, Is.EqualTo(2));
            Assert.That(steps.Single(step => step.Kind == BattleStepKind.Damage).Amount, Is.EqualTo(4));
            Assert.That(target.Health, Is.EqualTo(2));
            Assert.That(steps.All(step => step.After.Sides[1].Hand.Count == 0), Is.True);
        }

        [Test]
        public void GreatVigilIsPublicAndBuffsTheBoardOnTheNextOwnTurn()
        {
            var engine = Start(true);
            var player = engine.State.Players[0];
            player.Mana = 2;
            player.Corpses = 7;
            engine.State.CardTable["NCR-028"] = _data.CardsById["NCR-028"];
            player.HandList.Add(new HandCard("vigil", "NCR-028"));
            var ally = new Minion { Uid = "ally", CardId = "KNZ-002", Attack = 1, Health = 2, MaxHealth = 2 };
            player.BoardList.Add(ally);

            Assert.That(engine.PlayCard(0, "vigil").Ok, Is.True);
            Assert.That(player.Mana, Is.Zero);
            Assert.That(player.Corpses, Is.EqualTo(7));
            Assert.That(engine.Snapshot().Sides[0].PublicRituals, Is.EqualTo(new[] { "NCR-028" }));
            engine.EndTurn(0);
            Assert.That(ally.Health, Is.EqualTo(2));
            var laterAlly = new Minion { Uid = "later", CardId = "KNZ-002", Attack = 1, Health = 2, MaxHealth = 2 };
            player.BoardList.Add(laterAlly);
            engine.EndTurn(1);
            Assert.That(ally.Health, Is.EqualTo(4));
            Assert.That(laterAlly.Health, Is.EqualTo(4));
            Assert.That(engine.Snapshot().Sides[0].PublicRituals, Is.Empty);
        }

        [TestCase(12, 3, 0)]
        [TestCase(0, 1, 1)]
        public void VelimirPowerCanDamageFriendlyCreatures(int hour, int cost, int healing)
        {
            var deck = _data.Decks.Single(candidate => candidate.DeckId == "D_HILL_WARLOCK");
            var options = Options(1, hour);
            options.HeroProfiles = new[] { BattleEngine.ApprovedProfile, BattleEngine.ApprovedProfile };
            var engine = BattleEngine.Create(_data, deck, deck, options);
            engine.ConfirmMulligan();
            var player = engine.State.Players[0];
            player.Mana = 5;
            player.Health = 20;
            var ally = new Minion { Uid = "velimir-ally", CardId = "CHR-029", Health = 4, MaxHealth = 4 };
            player.BoardList.Add(ally);

            Assert.That(engine.UseHeroPower(0, Target.Minion(0, ally.Uid)).Ok, Is.True);
            Assert.That(player.Mana, Is.EqualTo(5 - cost));
            Assert.That(ally.Health, Is.EqualTo(3));
            Assert.That(player.Health, Is.EqualTo(20 + healing));
            Assert.That(player.Armor, Is.Zero);
        }

        [Test]
        public void BladeOfDawnProtectsFriendlyDayCreaturesAtNight()
        {
            var deck = _data.Decks.Single(candidate => candidate.DeckId == "D_WARRIOR_MARCH");
            var engine = BattleEngine.Create(_data, deck, deck, Options(1, 0));
            engine.ConfirmMulligan();
            var player = engine.State.Players[0];
            player.Mana = 10;
            player.HandList.Add(new HandCard("blade", "KNZ-032"));
            var ally = new Minion { Uid = "ally", CardId = "KNZ-002", Affinity = TimeAffinity.Day, Attack = 4, Health = 6, MaxHealth = 6 };
            var enemy = new Minion { Uid = "enemy", CardId = "KNZ-002", Affinity = TimeAffinity.Day, Attack = 4, Health = 6, MaxHealth = 6 };
            player.BoardList.Add(ally);
            engine.State.Players[1].BoardList.Add(enemy);
            Assert.That(engine.EffectiveAttack(ally), Is.EqualTo(2));
            Assert.That(engine.IncomingMultiplier(ally), Is.EqualTo(2));

            Assert.That(engine.PlayCard(0, "blade").Ok, Is.True);
            Assert.That(engine.IsLocallyBright(ally), Is.True);
            Assert.That(engine.EffectiveAttack(ally), Is.EqualTo(4));
            Assert.That(engine.IncomingMultiplier(ally), Is.EqualTo(1));
            Assert.That(engine.IncomingMultiplier(enemy), Is.EqualTo(2));
            Assert.That(engine.Snapshot().Sides[0].Board.Single().Vulnerable, Is.False);
            engine.EndTurn(0);
            Assert.That(engine.IsLocallyBright(ally), Is.True);
            player.Weapon = null;
            Assert.That(engine.IncomingMultiplier(ally), Is.EqualTo(2));
        }

        [Test]
        public void SkarbnikCreatesThreeCoinsAndNeedleRestoresDeathrattle()
        {
            var engine = Start(true);
            var player = engine.State.Players[0];
            player.Mana = 10;
            engine.State.CardTable["NEU-029"] = _data.CardsById["NEU-029"];
            player.HandList.Add(new HandCard("skarbnik", "NEU-029"));
            var maxMana = player.MaxMana;
            var coins = player.HandList.Count(card => card.IsCoin);
            Assert.That(engine.PlayCard(0, "skarbnik").Ok, Is.True);
            Assert.That(player.HandList.Count(card => card.IsCoin), Is.EqualTo(coins + 3));
            Assert.That(player.Mana, Is.EqualTo(7));
            Assert.That(player.MaxMana, Is.EqualTo(maxMana));

            engine.State.CardTable["NCR-015"] = _data.CardsById["NCR-015"];
            player.GraveyardList.Add(new GraveEntry { Uid = "fallen-koschei", CardId = "NCR-015" });
            player.HandList.Add(new HandCard("needle", "TKN-007"));
            var choices = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.IReadOnlyList<string>>
            {
                ["grave"] = new[] { "grave:fallen-koschei" }
            };
            Assert.That(engine.PlayCard(0, "needle", choices: choices).Ok, Is.True);
            Assert.That(engine.Snapshot().Sides[0].Board.Single(unit => unit.CardId == "NCR-015").Deathrattle, Is.True);
            Assert.That(player.GraveyardList.Any(entry => entry.Uid == "fallen-koschei"), Is.False);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void BlackCatRedirectsAttacksToBothSidesIncludingStealthedUnits(int owner)
        {
            var enemy = 1 - owner;
            var destinations = new HashSet<string>();
            for (uint seed = 1; seed <= 32; seed++)
            {
                var deck = new DeckDefinition("test", "test", "Нейтральная", CardClass.Neutral, "",
                    new[] { new DeckEntry("NEU-024", 15), new DeckEntry("KNZ-002", 15) });
                var options = Options(seed);
                options.FirstPlayer = owner;
                var engine = BattleEngine.Create(_data, deck, deck, options);
                engine.ConfirmMulligan();
                engine.RecordsSteps = true;
                var attacker = new Minion { Uid = "attacker", CardId = "KNZ-002", Name = "attacker",
                    Attack = 2, Health = 10, MaxHealth = 10, Ready = true };
                engine.State.Players[owner].BoardList.Add(attacker);
                engine.State.Players[owner].BoardList.Add(new Minion
                    { Uid = "ally", CardId = "KNZ-002", Name = "ally", Health = 10, MaxHealth = 10 });
                engine.State.Players[enemy].BoardList.Add(new Minion
                    { Uid = "cat", CardId = "NEU-024", Name = "cat", Health = 10, MaxHealth = 10 });
                engine.State.Players[enemy].BoardList.Add(new Minion
                    { Uid = "hidden", CardId = "KNZ-002", Name = "hidden", Health = 10, MaxHealth = 10, Stealth = true });
                engine.State.RandomState = unchecked(seed * 2654435761u);
                var ownHealth = engine.State.Players[owner].Health;

                Assert.That(engine.Attack(owner, attacker.Uid, Target.Hero(enemy)).Ok, Is.True);
                var attack = engine.TakeSteps().Single(step => step.Kind == BattleStepKind.Attack);
                destinations.Add(attack.Target.Uid ?? "hero-" + attack.Target.Owner);
                var redirected = !attack.Target.IsHero || attack.Target.Owner != enemy;
                Assert.That(attack.DeclaredTarget?.Owner, Is.EqualTo(redirected ? (int?)enemy : null));
                Assert.That(engine.State.Players[owner].Health,
                    Is.EqualTo(attack.Target.IsHero && attack.Target.Owner == owner ? ownHealth - 2 : ownHealth));
            }
            Assert.That(destinations, Is.EquivalentTo(new[] { "hero-0", "hero-1", "ally", "cat", "hidden" }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BlackCatStopsRedirectingAfterSilenceOrRemoval(bool removed)
        {
            var deck = new DeckDefinition("test", "test", "Нейтральная", CardClass.Neutral, "",
                new[] { new DeckEntry("NEU-024", 30) });
            var engine = BattleEngine.Create(_data, deck, deck, Options(1));
            engine.ConfirmMulligan();
            engine.RecordsSteps = true;
            var player = engine.State.Players[0];
            player.Mana = 10;
            var card = player.HandList.First(hand => hand.CardId == "NEU-024");
            Assert.That(engine.PlayCard(0, card.Uid).Ok, Is.True);
            Assert.That(engine.State.Players[1].EnemySpellTax, Is.Zero);
            var cat = player.BoardList.Single();
            if (removed)
                player.BoardList.Remove(cat);
            else
                cat.Silenced = true;
            player.TemporaryHeroAttack = 2;

            Assert.That(engine.Attack(0, null, Target.Hero(1)).Ok, Is.True);
            var attack = engine.TakeSteps().Single(step => step.Kind == BattleStepKind.Attack);
            Assert.That(attack.Target.IsHero && attack.Target.Owner == 1, Is.True);
            Assert.That(attack.DeclaredTarget, Is.Null);
        }

        [TestCase(12, 2)]
        [TestCase(0, 0)]
        public void KupalaGrandfatherDrawsOnlySpellAndSetsNightCostBeforeReveal(int hour, int expectedCost)
        {
            var deck = new DeckDefinition("test", "test", "Нейтральная", CardClass.Neutral, "",
                new[] { new DeckEntry("NEU-035", 14), new DeckEntry("KNZ-002", 15), new DeckEntry("ARC-003", 1) });
            var engine = BattleEngine.Create(_data, deck, deck, Options(1, hour));
            engine.ConfirmMulligan();
            engine.RecordsSteps = true;
            var player = engine.State.Players[0];
            player.Mana = 10;
            player.HandList.Clear();
            player.HandList.Add(new HandCard("grandfather", "NEU-035"));
            player.DeckList.Clear();
            player.DeckList.AddRange(new[] { "KNZ-002", "ARC-003" });

            Assert.That(engine.PlayCard(0, "grandfather").Ok, Is.True);
            Assert.That(player.DeckList, Is.EqualTo(new[] { "KNZ-002" }));
            var spell = player.HandList.Single();
            Assert.That(spell.CardId, Is.EqualTo("ARC-003"));
            Assert.That(engine.CurrentCost(0, spell), Is.EqualTo(expectedCost));
            var draw = engine.TakeSteps().Single(step => step.Kind == BattleStepKind.Draw);
            Assert.That(draw.After.Sides[0].Hand.Single().Cost, Is.EqualTo(expectedCost));

            engine.State.Time = (hour + 12) % 24;
            var restored = BattleEngine.ReadState(_data, engine.WriteState());
            Assert.That(restored.CurrentCost(0, restored.State.Players[0].HandList.Single()), Is.EqualTo(expectedCost));
        }

        [Test]
        public void KupalaGrandfatherDrawsNothingWhenDeckHasNoSpell()
        {
            var deck = new DeckDefinition("test", "test", "Нейтральная", CardClass.Neutral, "",
                new[] { new DeckEntry("NEU-035", 30) });
            var engine = BattleEngine.Create(_data, deck, deck, Options(1, 0));
            engine.ConfirmMulligan();
            var player = engine.State.Players[0];
            player.Mana = 10;
            var deckCount = player.DeckList.Count;
            var handCount = player.HandList.Count;

            Assert.That(engine.PlayCard(0, player.HandList[0].Uid).Ok, Is.True);
            Assert.That(player.HandList.Count, Is.EqualTo(handCount - 1));
            Assert.That(player.DeckList.Count, Is.EqualTo(deckCount));
        }

        [TestCase(0, BattleWinner.Opponent)]
        [TestCase(1, BattleWinner.Player)]
        public void SurrenderEndsBattleWithoutDamagingHeroes(int owner, BattleWinner winner)
        {
            var engine = Start(true);
            var health = engine.State.Players.Select(player => player.Health).ToArray();

            Assert.That(engine.Surrender(owner).Ok, Is.True);
            Assert.That(engine.State.Phase, Is.EqualTo(BattlePhase.Ended));
            Assert.That(engine.State.Winner, Is.EqualTo(winner));
            Assert.That(engine.State.Players.Select(player => player.Health), Is.EqualTo(health));
            Assert.That(engine.EndTurn(engine.State.Turn).Ok, Is.False);
            Assert.That(engine.Surrender(1 - owner).Ok, Is.False);
            Assert.That(BattleEngine.ReadState(_data, engine.WriteState()).State.Winner, Is.EqualTo(winner));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void TorchesUseLocalDayThroughOpponentTurnAndSurviveSave(int owner)
        {
            var enemy = 1 - owner;
            var options = Options(1, 0);
            options.FirstPlayer = owner;
            var engine = TorchBattle(options);
            engine.ConfirmMulligan();
            engine.RecordsSteps = true;
            var player = engine.State.Players[owner];
            player.Mana = 10;
            player.HandList.Clear();
            player.HandList.AddRange(new[] { new HandCard("torches", "KNZ-015"), new HandCard("late", "KNZ-002") });
            var ally = new Minion { Uid = "ally", CardId = "KNZ-002", Attack = 4, Health = 4, MaxHealth = 4, Affinity = TimeAffinity.Day };
            var nightAlly = new Minion { Uid = "night", CardId = "NCR-002", Attack = 4, Health = 4, MaxHealth = 4, Affinity = TimeAffinity.Night };
            var opposing = new Minion { Uid = "opposing", CardId = "KNZ-002", Attack = 4, Health = 4, MaxHealth = 4, Affinity = TimeAffinity.Day };
            player.BoardList.AddRange(new[] { ally, nightAlly });
            engine.State.Players[enemy].BoardList.Add(opposing);
            var nightHeroPower = engine.HeroPower(owner).Id;

            Assert.That(engine.EffectiveAttack(ally), Is.EqualTo(2));
            Assert.That(engine.IncomingMultiplier(ally), Is.EqualTo(2));
            Assert.That(engine.EffectiveAttack(nightAlly), Is.EqualTo(4));
            var status = engine.Status(owner, "torches");
            Assert.That(status.Ok, Is.True, status.Reason);
            Assert.That(status.Choice, Is.Null);
            Assert.That(status.TargetMode, Is.EqualTo(TargetMode.None));
            Assert.That(engine.PlayCard(owner, "torches").Ok, Is.True);
            Assert.That(engine.State.Time, Is.Zero);
            Assert.That(engine.HeroPower(owner).Id, Is.EqualTo(nightHeroPower));
            Assert.That(engine.Snapshot().Sides[owner].Board[0].Attack, Is.EqualTo(4));
            Assert.That(engine.Snapshot().Sides[owner].Board[0].Vulnerable, Is.False);
            Assert.That(engine.IsLocallyBright(nightAlly), Is.True);
            Assert.That(engine.EffectiveAttack(nightAlly), Is.EqualTo(2));
            Assert.That(engine.IncomingMultiplier(nightAlly), Is.EqualTo(2));
            Assert.That(engine.EffectiveAttack(opposing), Is.EqualTo(2));
            Assert.That(engine.IncomingMultiplier(opposing), Is.EqualTo(2));

            Assert.That(engine.PlayCard(owner, "late").Ok, Is.True);
            var lateUid = player.BoardList.Single(minion => minion.Uid != "ally" && minion.Uid != "night").Uid;
            Assert.That(engine.IsLocallyBright(engine.FindMinion(owner, lateUid)), Is.True);
            Assert.That(engine.EndTurn(owner).Ok, Is.True);
            Assert.That(engine.State.Turn, Is.EqualTo(enemy));
            Assert.That(engine.IsLocallyBright(engine.FindMinion(owner, lateUid)), Is.True);

            var restored = BattleEngine.ReadState(_data, engine.WriteState());
            Assert.That(restored.State.Turn, Is.EqualTo(enemy));
            Assert.That(restored.State.Time, Is.EqualTo(1));
            Assert.That(restored.IsLocallyBright(restored.FindMinion(owner, "ally")), Is.True);
            Assert.That(restored.IsLocallyBright(restored.FindMinion(owner, lateUid)), Is.True);
            Assert.That(restored.IsLocallyBright(restored.FindMinion(enemy, "opposing")), Is.False);
            Assert.That(restored.EndTurn(enemy).Ok, Is.True);
            Assert.That(restored.State.Turn, Is.EqualTo(owner));
            Assert.That(restored.State.Time, Is.EqualTo(2));
            Assert.That(restored.IsLocallyBright(restored.FindMinion(owner, "ally")), Is.False);
            Assert.That(restored.EffectiveAttack(restored.FindMinion(owner, "night")), Is.EqualTo(4));
        }

        [Test]
        public void TorchesCanBePlayedOnEmptyBoardAndAffectFollowingBattlecry()
        {
            var engine = TorchBattle(Options(1, 0));
            engine.ConfirmMulligan();
            var player = engine.State.Players[0];
            player.Mana = 10;
            player.HandList.Clear();
            player.HandList.AddRange(new[] { new HandCard("torches", "KNZ-015"), new HandCard("mara", "CHR-007") });
            var enemy = new Minion { Uid = "enemy", CardId = "KNZ-002", Attack = 4, Health = 6, MaxHealth = 6 };
            engine.State.Players[1].BoardList.Add(enemy);
            Assert.That(engine.Status(0, "mara").TargetMode, Is.EqualTo(TargetMode.EnemyMinion));

            Assert.That(engine.PlayCard(0, "torches").Ok, Is.True);
            Assert.That(engine.Status(0, "mara").TargetMode, Is.EqualTo(TargetMode.None));
            Assert.That(engine.PlayCard(0, "mara").Ok, Is.True);
            Assert.That(enemy.Health, Is.EqualTo(6));
            Assert.That(engine.IsLocallyBright(player.BoardList.Single()), Is.True);
        }

        [Test]
        public void BotCastsTorchesBeforeUsingTheBoostedAttack()
        {
            var engine = TorchBattle(Options(1, 0));
            engine.ConfirmMulligan();
            var player = engine.State.Players[0];
            player.Mana = 3;
            player.HandList.Clear();
            player.HandList.Add(new HandCard("torches", "KNZ-015"));
            player.BoardList.Add(new Minion
                { Uid = "ally", CardId = "KNZ-002", Attack = 4, Health = 4, MaxHealth = 4, Affinity = TimeAffinity.Day, Ready = true });

            var actions = engine.BotTurn(0).ToArray();

            Assert.That(actions[0].CardId, Is.EqualTo("KNZ-015"));
            Assert.That(actions[0].Target, Is.Null);
            Assert.That(actions[1].Kind, Is.EqualTo(BotActionKind.Attack));
            Assert.That(engine.State.Players[1].Health, Is.EqualTo(26));
        }

        private BattleEngine TorchBattle(BattleOptions options)
        {
            // The live engine imports only cards actually included in the decks.
            var deck = new DeckDefinition("test", "test", "Нейтральная", CardClass.Neutral, "",
                new[] { new DeckEntry("KNZ-002", 26), new DeckEntry("NCR-002", 1),
                    new DeckEntry("KNZ-015", 1), new DeckEntry("CHR-007", 2) });
            return BattleEngine.Create(_data, deck, deck, options);
        }

        private BattleEngine Start(bool recordsSteps)
        {
            var engine = BattleEngine.Create(_data, _data.Decks[0], _data.Decks[1], Options(1));
            engine.ConfirmMulligan();
            engine.RecordsSteps = recordsSteps;
            return engine;
        }

        private static BattleOptions Options(uint seed, int hour = 10)
        {
            return new BattleOptions
            {
                Seed = seed,
                FirstPlayer = 0,
                Hour = hour,
                TimeMode = TimeMode.Floor,
                HeroProfiles = new[] { BattleEngine.ApprovedProfile, BattleEngine.ApprovedProfile }
            };
        }
    }
}
