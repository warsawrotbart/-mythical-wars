using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using MythicalWars.Engine.Cards;
using Newtonsoft.Json.Linq;

namespace MythicalWars.Engine.Battle
{
    public sealed partial class BattleEngine
    {
        private static readonly Regex BotDrawText = new Regex("Вазьм|вазм|Вазьмі|Добор", RegexOptions.CultureInvariant);
        private static readonly Regex BotHealText = new Regex("аднаўля|леч", RegexOptions.CultureInvariant);
        private static readonly HashSet<string> BotHeals = new HashSet<string> { "KNZ-017", "KNZ-037" };

        private static readonly HashSet<string> BotBuffs = new HashSet<string>
        {
            "KNZ-001", "KNZ-004", "KNZ-011", "NCR-023", "NCR-028", "CHR-025"
        };

        private static readonly Dictionary<string, int> BotSummons = new Dictionary<string, int>
        {
            { "ROG-011", 1 }, { "ROG-012", 2 }, { "ROG-017", 3 },
            { "ARC-018", 2 }, { "CHR-005", 2 }, { "CHR-044", 3 }, { "KNZ-026", 3 },
            { "KNZ-036", 7 }, { "NEU-016", 3 }, { "CHR-014", 2 }, { "CHR-021", 3 },
            { "NEU-017", 2 }, { "NCR-021", 1 }, { "TKN-007", 1 }
        };

        private static readonly HashSet<string> BotWeakens = new HashSet<string> { "NEU-015", "CHR-024", "CHR-036" };

        private static readonly Dictionary<string, int> BotDamage = new Dictionary<string, int>
        {
            { "ROG-013", 2 }, { "CHR-001", 1 }, { "NCR-020", 3 }, { "NCR-010", 2 }, { "KNZ-014", 3 }, { "KNZ-038", 4 }, { "NEU-023", 1 }, { "ARC-001", 2 }, { "ARC-002", 3 }, { "ARC-003", 3 }
        };

        public ActionResult RunBotTurn(int owner)
        {
            if (_s.Phase != BattlePhase.Battle || _s.Turn != owner)
                return ActionResult.Fail("Не ход управляемого игрока.");
            foreach (var _ in BotTurn(owner))
            {
                // Draining the iterator plays the whole turn.
            }
            return ActionResult.Success;
        }

        // Yields after every action, so the view can show the turn step by step; the last step ends the turn.
        public IEnumerable<BotAction> BotTurn(int owner)
        {
            if (_s.Phase != BattlePhase.Battle || _s.Turn != owner)
                yield break;
            var searchBudget = 48;
            for (var iteration = 0; iteration < 35 && _s.Phase == BattlePhase.Battle; iteration++)
            {
                var lethal = BotFindLethal(owner, ref searchBudget);
                if (lethal != null && ExecuteBotMove(owner, lethal, out var winningAction))
                {
                    yield return winningAction;
                    continue;
                }

                var sacrificeSetup = BotPrepareSacrifice(owner);
                if (sacrificeSetup != null && ExecuteBotMove(owner, sacrificeSetup, out var setupAction))
                {
                    yield return setupAction;
                    continue;
                }

                var action = BotPlay(owner) ?? BotHeroPower(owner) ?? BotAttack(owner);
                if (action == null)
                    break;
                yield return action;
            }
            if (_s.Phase == BattlePhase.Battle)
                EndTurn(owner);
        }

        // Try a few plausible lines on copies of the battle. Unknown draws never become
        // candidates and an unknown trap prevents claiming lethal through a hero attack.
        private BotMove BotFindLethal(int owner, ref int searchBudget)
        {
            var enemy = Other(owner);
            var hand = P(owner).HandList;
            var power = HeroPower(owner);
            var face = Target.Hero(enemy);
            var faceDamage = BotFaceAttackDamage(owner, face);
            var remaining = P(enemy).Health + P(enemy).Armor;
            var unknownTrap = P(enemy).Traps.Count > 0;
            if (faceDamage >= remaining && !unknownTrap && !P(owner).LakeMist && !P(enemy).LakeMist && !HasBlackCat())
                return BotAttackMoves(owner).Where(move => move.Target.IsHero)
                    .OrderByDescending(move => move.Priority).FirstOrDefault();

            if (searchBudget <= 0)
                return null;

            var potential = P(owner).BoardList.Where(m => m.Ready && !m.Attacked && !m.Has(TimedKind.Frozen) && !m.Has(TimedKind.Tethered))
                .Sum(m => Math.Max(0, EffectiveAttack(m))) + (P(owner).HeroAttacked ? 0 : HeroAttackValue(owner));
            potential += hand.Sum(h => BotDamage.TryGetValue(h.CardId, out var damage) ? damage + SpellPower(owner)
                : h.CardId == "ARC-016" ? 5 : h.CardId == "KNZ-031" ? P(owner).BoardList.Count * 2
                : h.CardId == "ROG-014" ? P(owner).BoardList.Count(m => _s.Card(m.CardId)?.Subtype == CardSubtype.Bandit)
                : h.CardId == "ROG-005" || _s.Card(h.CardId)?.Type == CardType.Weapon ? _s.Card(h.CardId).Attack ?? 0 : 0);
            if (power.Ok)
                potential += 2;
            if (potential < P(enemy).Health + P(enemy).Armor)
                return null;

            var handIds = new HashSet<string>(hand.Select(card => card.Uid));
            var initial = BotSimulationState(owner);
            var frontier = new[] { (State: initial, First: (BotMove)null, Score: 0d) };
            for (var depth = 0; depth < 5; depth++)
            {
                var next = new List<(BattleEngine Position, BotMove First, double Score)>();
                foreach (var node in frontier)
                {
                    var position = ReadState(_data, node.State);
                    var moves = position.BotTacticalMoves(owner, handIds, unknownTrap)
                        .OrderByDescending(move => move.Priority).Take(7).ToList();
                    foreach (var move in moves)
                    {
                        if (searchBudget-- <= 0)
                            return null;
                        var trial = ReadState(_data, node.State);
                        var random = trial._s.RandomState;
                        if (!trial.ExecuteBotMove(owner, move, out _) || random != trial._s.RandomState)
                            continue;
                        var first = node.First ?? move;
                        if (trial._s.Winner == (owner == 0 ? BattleWinner.Player : BattleWinner.Opponent))
                            return first;
                        if (trial._s.Phase != BattlePhase.Battle)
                            continue;
                        var score = -(trial.P(enemy).Health + trial.P(enemy).Armor) * 3
                            + trial.BotFaceAttackDamage(owner, face) * 2
                            - trial.P(enemy).BoardList.Where(trial.IsTaunting).Sum(m => m.Health) * 1.5
                            + trial.P(owner).Mana * .5;
                        next.Add((trial, first, score));
                    }
                }
                frontier = next.OrderByDescending(node => node.Score).Take(3)
                    .Select(node => (State: node.Position.WriteState(includeHistory: false), node.First, node.Score)).ToArray();
                if (frontier.Length == 0)
                    break;
            }
            return null;
        }

        private JObject BotSimulationState(int owner)
        {
            var state = WriteState(includeHistory: false);
            var players = (JArray)state["players"];
            var enemy = players[Other(owner)];
            enemy["hand"] = new JArray();
            enemy["traps"] = new JArray();
            foreach (var side in players)
                side["deck"] = new JArray(Enumerable.Repeat("TKN-001", ((JArray)side["deck"]).Count));
            state["randomState"] = 1;
            return state;
        }

        private IEnumerable<BotMove> BotTacticalMoves(int owner, HashSet<string> knownHand, bool unknownTrap)
        {
            var enemy = Other(owner);
            if (!HasBlackCat() && !P(owner).LakeMist && !P(enemy).LakeMist)
                foreach (var move in BotAttackMoves(owner))
                    if (!(move.Target.IsHero && unknownTrap))
                        yield return move;

            var power = HeroPower(owner);
            if (power.Ok && power.Id is HeroPowerId.WarlockStrike or HeroPowerId.WarlockDrain
                or HeroPowerId.MeneskMillstone or HeroPowerId.VarginClaw or HeroPowerId.YaromirSword
                or HeroPowerId.ForgeWeapon or HeroPowerId.TrainingFormation or HeroPowerId.NecroUndead or HeroPowerId.ShishBlade)
                if (power.Id != HeroPowerId.ShishBlade || P(owner).Weapon == null)
            {
                foreach (var target in BotPowerTargets(owner, power))
                    yield return new BotMove(BotActionKind.HeroPower, null, target,
                        target?.IsHero == true ? 95 : 22);
            }

            foreach (var hand in P(owner).HandList.Where(card => knownHand.Contains(card.Uid)))
            {
                var card = _s.Card(hand.CardId);
                if (!hand.IsCoin && card == null)
                    continue;
                if (!hand.IsCoin && !BotDamage.ContainsKey(card.CardId) && !BotBuffs.Contains(card.CardId)
                    && card.Type != CardType.Weapon && card.CardId is not ("KNZ-015" or "KNZ-031" or "ARC-004" or "ARC-005" or "ARC-006" or "ARC-016"
                        or "ROG-004" or "ROG-005" or "ROG-006" or "ROG-014"))
                    continue;
                var status = Status(owner, hand.Uid);
                if (!status.Ok || status.Choice != null)
                    continue;
                var targets = status.TargetMode == TargetMode.None
                    ? new Target[] { null } : BotCardTargets(owner, card.CardId);
                foreach (var target in targets.Where(t => t == null || t.Owner == enemy || BotBuffs.Contains(card.CardId)))
                    yield return new BotMove(BotActionKind.Play, hand.Uid, target,
                        target?.IsHero == true ? 95 : 18 + (target == null ? 0 : BotTargetScore(owner, card.CardId, target)));
            }
        }

        private bool ExecuteBotMove(int owner, BotMove move, out BotAction action)
        {
            var cardId = move.Kind == BotActionKind.Play ? P(owner).HandList.FirstOrDefault(c => c.Uid == move.Uid)?.CardId : null;
            var result = move.Kind switch
            {
                BotActionKind.Play => PlayCard(owner, move.Uid, move.Target),
                BotActionKind.Attack => Attack(owner, move.Uid, move.Target),
                _ => UseHeroPower(owner, move.Target)
            };
            action = result.Ok ? new BotAction(move.Kind, cardId, move.Kind == BotActionKind.Attack ? move.Uid : null, move.Target) : null;
            return result.Ok;
        }

        private sealed class BotMove
        {
            public readonly BotActionKind Kind;
            public readonly string Uid;
            public readonly Target Target;
            public readonly double Priority;

            public BotMove(BotActionKind kind, string uid, Target target, double priority)
            {
                Kind = kind;
                Uid = uid;
                Target = target;
                Priority = priority;
            }
        }

        private BotAction BotPlay(int owner)
        {
            var options = new List<BotOption>();
            foreach (var hand in P(owner).HandList.ToList())
            {
                var status = Status(owner, hand.Uid);
                var card = _s.Card(hand.CardId);
                if (!status.Ok || card == null)
                    continue;
                var target = BotTarget(owner, card);
                // The Poacher's battlecry is optional; do not shoot a friendly unit to deploy it.
                if (card.CardId == "ROG-004" && target?.Owner == owner)
                    target = null;
                if (status.TargetMode != TargetMode.None && target == null && card.CardId != "ROG-004")
                    continue;
                var score = BotPlayScore(owner, card, status.Cost, target);
                if (score > 0)
                    options.Add(new BotOption { Hand = hand, Card = card, Status = status, Target = target, Score = score });
            }
            foreach (var option in options
                .OrderByDescending(option => option.Score)
                .ThenByDescending(option => option.Card.CostValue ?? 0)
                .ThenBy(option => option.Hand.Uid, StringComparer.Ordinal))
            {
                // Spend useful attacks before damaging our own board, then re-evaluate the wipe.
                if (BotAreaBaseDamage(owner, option.Card.CardId) > 0 && option.Card.CardId != "ARC-005")
                {
                    var beforeWipe = BotAttackMoves(owner)
                        .Where(move => move.Uid != null && BotAreaHits(option.Card.CardId, FindMinion(owner, move.Uid))
                            && move.Priority > 0)
                        .OrderByDescending(move => move.Priority).FirstOrDefault();
                    if (beforeWipe != null && ExecuteBotMove(owner, beforeWipe, out var attack))
                        return attack;
                }
                if (option.Card.Type == CardType.Weapon && P(owner).Weapon?.Durability == 1)
                {
                    var existingAttack = EligibleAttackTargets(owner, null)
                        .OrderByDescending(target => BotAttackScore(owner, null, target))
                        .FirstOrDefault(target => AttackStatus(owner, null, target).Ok && BotAttackScore(owner, null, target) > 0);
                    if (existingAttack != null && Attack(owner, null, existingAttack).Ok)
                        return new BotAction(BotActionKind.Attack, null, null, existingAttack);
                }
                if (PlayCard(owner, option.Hand.Uid, option.Target, BotChoices(option.Status.Choice)).Ok)
                    return new BotAction(BotActionKind.Play, option.Card.CardId, null, option.Target);
            }
            return null;
        }

        private BotAction BotHeroPower(int owner)
        {
            var power = HeroPower(owner);
            if (!power.Ok)
                return null;
            if (power.Id == HeroPowerId.ShishBlade && P(owner).Weapon is { Attack: >= 1, Durability: > 0 })
                return null;
            var targets = BotPowerTargets(owner, power);
            var target = targets.OrderByDescending(candidate => BotPowerTargetScore(owner, power, candidate)).FirstOrDefault();
            if (power.Id == HeroPowerId.ShishLasso && (target == null || BotPowerTargetScore(owner, power, target) <= 0))
                return null;
            return UseHeroPower(owner, target).Ok ? new BotAction(BotActionKind.HeroPower, null, null, target) : null;
        }

        private IEnumerable<Target> BotPowerTargets(int owner, HeroPowerStatus power)
        {
            if (!power.Targeted)
                return new Target[] { null };
            var face = Target.Hero(Other(owner));
            return AllMinions().Select(entry => Target.Minion(entry.Owner, entry.Minion.Uid))
                .Where(target => IsHeroPowerTarget(owner, target))
                .Where(target => target.Owner != owner || power.Id is not (HeroPowerId.WarlockStrike or HeroPowerId.WarlockDrain))
                .Concat(IsHeroPowerTarget(owner, face) ? new[] { face } : Array.Empty<Target>());
        }

        private double BotPowerTargetScore(int owner, HeroPowerStatus power, Target target)
        {
            if (target == null)
                return 0;
            if (target.IsHero)
                return 5;
            var minion = FindMinion(target.Owner, target.Uid);
            if (power.Id == HeroPowerId.ShishLasso)
            {
                if (minion.Has(TimedKind.Tethered) || minion.Has(TimedKind.Frozen))
                    return 0;
                // This power prevents attacks rather than dealing damage.
                var nextHour = _s.TimeMode == TimeMode.Off ? _s.Time : (_s.Time + 1) % 24;
                var printed = _s.Card(minion.CardId);
                var attack = Math.Max(0, minion.Attack + minion.TimedList
                    .Where(effect => effect.Kind == TimedKind.Attack && effect.UntilOwner != owner).Sum(effect => effect.Amount));
                return attack * (printed == null || BotCreatureTiming(printed, nextHour) >= 0 ? 1d : .5d);
            }
            if (target.Owner == owner)
                return EffectiveAttack(minion);
            return minion.Health == 1 ? 7 + EffectiveAttack(minion) : EffectiveAttack(minion) * .5;
        }

        private IEnumerable<BotMove> BotAttackMoves(int owner)
        {
            foreach (var uid in P(owner).BoardList.Select(m => m.Uid).Concat(new string[] { null }))
            {
                var minion = uid == null ? null : FindMinion(owner, uid);
                foreach (var target in EligibleAttackTargets(owner, uid))
                    if (AttackStatus(owner, uid, target).Ok)
                        yield return new BotMove(BotActionKind.Attack, uid, target, BotAttackScore(owner, minion, target));
            }
        }

        private BotAction BotAttack(int owner)
        {
            var move = BotAttackMoves(owner).OrderByDescending(candidate => candidate.Priority).FirstOrDefault();
            return move != null && move.Priority > 0 && ExecuteBotMove(owner, move, out var action) ? action : null;
        }

        private static bool BotSacrificeCard(string id) => id is "CHR-008" or "NCR-018";

        private BotMove BotPrepareSacrifice(int owner)
        {
            var player = P(owner);
            if (player.DeckList.Count < 2 || player.HandList.Count >= MaxHand)
                return null;
            foreach (var bargain in player.HandList.Where(card => BotSacrificeCard(card.CardId))
                .OrderBy(card => CurrentCost(owner, card)))
            {
                var cost = CurrentCost(owner, bargain);
                if (player.Mana < cost)
                    continue;
                var victim = player.BoardList.Where(minion => IsCardTarget(owner, bargain.CardId, Target.Minion(owner, minion.Uid)))
                    .OrderBy(minion => BotSacrificeCost(owner, minion))
                    .ThenBy(minion => minion.Uid, StringComparer.Ordinal).FirstOrDefault();
                var power = HeroPower(owner);
                if (power.Ok && power.Id == HeroPowerId.NecroUndead && player.Mana >= power.Cost + cost
                    && (victim == null || BotSacrificeCost(owner, victim) > 2))
                    return new BotMove(BotActionKind.HeroPower, null, null, 0);
                if (victim == null || BotSacrificeCost(owner, victim) > 7)
                    continue;
                var attack = EligibleAttackTargets(owner, victim.Uid)
                    .Where(target => AttackStatus(owner, victim.Uid, target).Ok)
                    .Select(target => new BotMove(BotActionKind.Attack, victim.Uid, target,
                        BotAttackScore(owner, victim, target)))
                    .Where(move => move.Priority > 0)
                    .OrderByDescending(move => move.Priority).FirstOrDefault();
                if (attack != null)
                    return attack;
                if (victim.ExpiresEndTurn == owner && Status(owner, bargain.Uid).Ok)
                    return new BotMove(BotActionKind.Play, bargain.Uid, Target.Minion(owner, victim.Uid), 0);
            }
            return null;
        }

        private double BotSacrificeCost(int owner, Minion minion)
        {
            if (minion.ExpiresEndTurn == owner)
                return 0;
            // Fodder is usually cheap; do not throw away a buffed token or a valuable guard for its label alone.
            var value = Math.Max(0, EffectiveAttack(minion)) * 1.35 + minion.Health * .65 + (IsTaunting(minion) ? 1.5 : 0)
                + (_s.Card(minion.CardId)?.CostValue ?? 0) * .55 - (minion.Token ? 1.2 : 0);
            if (HasDeathrattle(minion))
            {
                value -= minion.CardId switch
                {
                    "HLS-008" => Math.Min(2, MaxBoard - P(owner).BoardList.Count + 1) * 2,
                    "ARC-010" or "TKN-017" => 3,
                    "NEU-003" => 2,
                    _ => .75
                };
            }
            return value;
        }

        private Target BotTarget(int owner, CardDefinition card)
        {
            if (ModeOf(owner, card.CardId) == TargetMode.None)
                return null;
            return BotCardTargets(owner, card.CardId)
                .OrderByDescending(target => BotTargetScore(owner, card.CardId, target))
                .ThenBy(target => target.Uid, StringComparer.Ordinal)
                .FirstOrDefault();
        }

        private IEnumerable<Target> BotCardTargets(int owner, string cardId)
        {
            if (cardId == "NEU-048")
                return P(owner).BoardList.Select(minion => Target.Minion(owner, minion.Uid))
                    .Append(Target.Hero(owner)).Where(target => IsCardTarget(owner, cardId, target));
            var face = Target.Hero(Other(owner));
            return AllMinions().Select(entry => Target.Minion(entry.Owner, entry.Minion.Uid))
                .Where(target => IsCardTarget(owner, cardId, target))
                .Concat(ModeOf(owner, cardId) == TargetMode.Any && IsCardTarget(owner, cardId, face)
                    ? new[] { face } : Array.Empty<Target>());
        }

        private double BotTargetScore(int owner, string cardId, Target target)
        {
            if (cardId == "NEU-048")
                return BotFieldHealerScore(owner, target);
            var damage = cardId is "ROG-004" or "ROG-006" ? 2
                : BotDamage.TryGetValue(cardId, out var baseDamage) ? baseDamage + SpellPower(owner) : 0;
            if (target.IsHero)
            {
                var enemy = P(target.Owner);
                var remaining = enemy.Health + enemy.Armor;
                return damage > 0 && damage + BotFaceAttackDamage(owner, target) >= remaining
                    ? 1000 : damage > 0 ? 8 + damage + (remaining <= 8 ? 5 : 0) : 0;
            }
            var minion = FindMinion(target.Owner, target.Uid);
            double attack = EffectiveAttack(minion);
            if (BotHeals.Contains(cardId))
                return Math.Max(0, minion.MaxHealth - minion.Health) * 4 + attack * .3 + (minion.IsSpirit ? 2 : 0);
            if (BotBuffs.Contains(cardId))
                return (target.Owner == owner ? 0 : -100) + attack * 1.3 + minion.Health * .25 +
                    (minion.Ready && !minion.Attacked ? 2 : 0);
            if (BotSacrificeCard(cardId))
                return 7 - BotSacrificeCost(owner, minion);
            if (target.Owner == owner)
                return -(attack * 1.2 + minion.Health);
            if (cardId is "ROG-004" or "ROG-006" or "ROG-013")
                damage *= IncomingMultiplier(minion);
            var lethal = damage > 0 && minion.Health <= damage ? 12 : 0;
            return lethal + attack * 1.2 + (minion.Taunt ? 2 : 0) + (BotWeakens.Contains(cardId) ? attack * 2 : 0) -
                Math.Max(0, damage - minion.Health) * .15;
        }

        private double BotFieldHealerScore(int owner, Target target)
        {
            if (target.Owner != owner)
                return -100;
            var hero = P(owner);
            if (target.IsHero)
            {
                var healing = Math.Min(6, Math.Max(0, MaxHeroHealth - hero.Health));
                return healing * 1.3 + (healing > 0 && hero.Health <= 12 ? 12 : 0);
            }
            var minion = FindMinion(owner, target.Uid);
            var restored = Math.Min(6, Math.Max(0, minion.MaxHealth - minion.Health));
            if (restored == 0)
                return -1;
            var bodyValue = Math.Min(6, Math.Max(0, EffectiveAttack(minion))) * .4;
            return restored * 1.5 + bodyValue + (IsTaunting(minion) ? 1.5 : 0);
        }

        private double BotPlayScore(int owner, CardDefinition card, int cost, Target target)
        {
            var player = P(owner);
            var enemy = P(Other(owner));
            var freeSlots = MaxBoard - player.BoardList.Count;
            if (target?.IsHero == true && BotDamage.TryGetValue(card.CardId, out var damage) &&
                damage + SpellPower(owner) + BotFaceAttackDamage(owner, target) >= enemy.Health + enemy.Armor)
                return 1000;
            if (target != null && !target.IsHero && BotTargetScore(owner, card.CardId, target) < 0 && card.Type == CardType.Spell)
                return 0;
            if (BotSacrificeCard(card.CardId) && (player.DeckList.Count < 2 || player.HandList.Count >= MaxHand))
                return 0;
            if (card.CardId == "NCR-024" && target != null && !target.IsHero)
                return BotSacrificeCost(target.Owner, FindMinion(target.Owner, target.Uid)) - 1;
            if (card.CardId == "NCR-027")
                return freeSlots > 0 && ResurrectionPool(owner).Count > 0 ? 8 : 2;
            if (BotSummons.TryGetValue(card.CardId, out var summons))
                return Math.Min(freeSlots, summons) * 2.5;
            if (card.CardId == "ROG-014")
            {
                var ready = player.BoardList.Where(m => _s.Card(m.CardId)?.Subtype == CardSubtype.Bandit
                    && m.Ready && !m.Attacked && !m.Has(TimedKind.Frozen) && !m.Has(TimedKind.Tethered)).ToArray();
                return ready.Length == 0 ? 0 : 1 + ready.Length * 3.5;
            }
            if (card.CardId == "HLS-005")
                return player.BoardList.Count(minion => minion.CreatureType == CreatureType.Beast && !IsStealthed(minion)) * 2.2;
            if (card.CardId == "KNZ-015")
                return BotTorchlightScore(owner);
            if (card.CardId == "KNZ-031")
            {
                var humans = player.BoardList.Count(minion => minion.IsHuman);
                if (humans == 0)
                    return 0;
                var ready = player.BoardList.Count(minion => minion.IsHuman && minion.Ready && !minion.Attacked && !minion.Has(TimedKind.Frozen));
                var face = Target.Hero(Other(owner));
                var faceDamage = player.BoardList.Where(minion => AttackStatus(owner, minion.Uid, face).Ok)
                    .Sum(minion => EffectiveAttack(minion) + (minion.IsHuman ? 2 : 0));
                if (AttackStatus(owner, null, face).Ok)
                    faceDamage += HeroAttackValue(owner);
                return faceDamage >= enemy.Health + enemy.Armor ? 900 : humans * 2.2 + ready;
            }
            var areaDamage = BotAreaBaseDamage(owner, card.CardId);
            var areaValue = areaDamage > 0 ? BotAreaValue(owner, card.CardId, areaDamage) : 0;
            if (areaDamage > 0 && card.Type == CardType.Spell)
                return areaValue;
            double value;
            if (card.Type == CardType.Creature)
            {
                value = 4 + (card.Attack ?? 0) * .65 + (card.Health ?? 0) * .55 + Math.Min(cost, 8) * .2;
                if (player.BoardList.Count == 0)
                    value += 1.5;
                value += BotCreatureTiming(card, _s.Time, player.Torchlight);
                if (card.CardId == "ARC-016")
                {
                    if (enemy.Health + enemy.Armor <= 5)
                        return 1000;
                    value += areaValue;
                }
                if (card.Ability.Contains("Правакацыя"))
                    value += 2;
                if (card.CardId is "ROG-004" or "ROG-006" && target != null)
                    value += Math.Max(0, BotTargetScore(owner, card.CardId, target)) * .45;
                if (card.CardId == "ROG-010")
                    value += Math.Min(2, freeSlots) * 1.1;
                if (card.CardId == "NEU-048" && target != null)
                {
                    var treatment = BotFieldHealerScore(owner, target);
                    value += treatment > 0 ? treatment * .55 : -2;
                }
                if (player.BoardList.Count >= 6)
                    value -= 3;
            }
            else if (card.Type == CardType.Weapon)
            {
                value = 3 + (card.Attack ?? 0) * .75 + (card.Durability ?? 0) * .5;
                if (card.CardId == "CHR-015" && areaValue < 0 && player.BoardList.Any(m => BotAreaHits(card.CardId, m)))
                    return 0;
                var weapon = player.Weapon;
                if (weapon != null)
                {
                    var battlecryValue = card.CardId switch
                    {
                        "KNZ-006" => player.BoardList.Count(minion => minion.IsDruzhina) * 2,
                        "CHR-015" => areaValue,
                        _ => 0
                    };
                    var replacesWithLethal = !player.HeroAttacked && !player.FrozenThroughTurn.HasValue &&
                        (card.Attack ?? 0) >= enemy.Health + enemy.Armor &&
                        !enemy.BoardList.Any(minion => IsTaunting(minion) && !IsStealthed(minion));
                    var upgrade = (card.Attack ?? 0) - weapon.Attack;
                    if (replacesWithLethal)
                        return 1000;
                    if (battlecryValue < 4 && upgrade < 2 && !(card.CardId == "ROG-020" && weapon.CardId == "TKN-024" && upgrade > 0))
                        return 0;
                    value += battlecryValue - weapon.Attack * weapon.Durability * .6;
                }
                else if (card.CardId == "CHR-015")
                    value += areaValue;
            }
            else
            {
                value = 3 + Math.Min(cost, 8) * .15;
                if (BotDrawText.IsMatch(card.Ability))
                    value += player.HandList.Count < 6 ? 2.5 : -1;
                if (BotHealText.IsMatch(card.Ability))
                    value += player.Health < 18 ? 3 : -1;
                if (card.CardId == "NCR-017" && player.Corpses < 3)
                    value += 4;
                if (BotBuffs.Contains(card.CardId) && target != null)
                {
                    var recipient = FindMinion(target.Owner, target.Uid);
                    if (recipient != null && recipient.Ready && !recipient.Attacked && !recipient.Has(TimedKind.Frozen))
                        value += 2;
                }
            }
            return value - cost * .1;
        }

        private int BotAreaBaseDamage(int owner, string id) => id switch
        {
            "ARC-004" or "NCR-022" => 3 + SpellPower(owner),
            "ARC-005" => 1 + SpellPower(owner),
            "ARC-006" => 5 + SpellPower(owner),
            "ARC-020" => int.MaxValue,
            "CHR-010" => (IsDay ? 2 : 5) + SpellPower(owner),
            "CHR-038" => 2 + SpellPower(owner),
            "CHR-015" or "NEU-044" => 3,
            "ARC-016" or "NEU-043" => 5,
            "KNZ-057" => P(owner).Weapon?.Attack ?? 0,
            _ => 0
        };

        private static bool BotAreaHits(string id, Minion minion) => minion != null && (id switch
        {
            "CHR-010" => !minion.IsSpirit,
            "CHR-038" => minion.CreatureType != CreatureType.Nechysts,
            _ => true
        });

        private double BotAreaValue(int owner, string id, int damage)
        {
            double Impact(Minion minion, bool ally)
            {
                if (!BotAreaHits(id, minion))
                    return 0;
                var baseDamage = id == "NEU-043" && minion.IsHuman ? 10 : damage;
                var packet = (long)baseDamage * IncomingMultiplier(minion);
                if (packet < minion.Health)
                    return packet * .5;
                var value = 2 + Math.Max(0, EffectiveAttack(minion)) + minion.Health * .5
                    + (IsTaunting(minion) ? 1 : 0);
                if (id != "ARC-020" && HasDeathrattle(minion))
                    value -= 1.25;
                if (ally && (minion.Token || minion.ExpiresEndTurn == owner))
                    value -= 1;
                return Math.Max(0, value);
            }
            return P(Other(owner)).BoardList.Sum(minion => Impact(minion, false))
                - (id == "ARC-005" ? 0 : P(owner).BoardList.Sum(minion => Impact(minion, true)) * 1.1);
        }

        internal IEnumerable<string> BotMulligan(int owner)
        {
            var player = P(owner);
            var firstHour = (_s.Time + (_s.FirstPlayer == owner ? 0 : 1)) % 24;
            var cards = player.HandList.Where(hand => !hand.IsCoin).ToList();
            var hasEarlyPlay = cards.Any(hand => _s.Card(hand.CardId) is CardDefinition card
                && card.Type == CardType.Creature && card.CostType == CostType.Mana && card.CostValue <= 2);
            foreach (var hand in cards)
            {
                var card = _s.Card(hand.CardId);
                if (card.CostType == CostType.Corpses || card.CostValue >= 4
                    || !hasEarlyPlay && card.CostValue == 3 && card.Type != CardType.Creature
                    || card.Type == CardType.Creature && card.CostValue >= 1 && BotCreatureTiming(card, firstHour + 2 * (card.CostValue.Value - 1)) < 0)
                    yield return hand.Uid;
            }
        }

        private double BotCreatureTiming(CardDefinition card, int hour, bool torchlight = false)
        {
            if (_s.TimeMode == TimeMode.Off || card.TimeAffinity is not (TimeAffinity.Day or TimeAffinity.Night))
                return 0;
            var likesDay = card.TimeAffinity == TimeAffinity.Day;
            var current = (torchlight || IsBright(hour % 24)) == likesDay;
            var nextAttack = IsBright((hour + 2) % 24) == likesDay;
            var rush = card.Ability.Contains("Рывок") || card.Ability.Contains("Націск");
            if (current && !nextAttack)
                return rush ? 2 : -1;
            return nextAttack ? (current ? 1 : .5) : -2;
        }

        private double BotTorchlightScore(int owner)
        {
            var player = P(owner);
            if (player.Torchlight || player.BoardList.Count == 0)
                return 0;
            var face = Target.Hero(Other(owner));
            var beforeFace = BotFaceAttackDamage(owner, face);
            var before = BoardValue();
            player.Torchlight = true;
            try
            {
                var afterFace = BotFaceAttackDamage(owner, face);
                var enemy = P(Other(owner));
                if (afterFace > beforeFace && afterFace >= enemy.Health + enemy.Armor)
                    return 900;
                var gain = BoardValue() - before;
                return gain > 0 ? 2 + gain : 0;
            }
            finally { player.Torchlight = false; }

            double BoardValue() => player.BoardList.Sum(minion =>
                (minion.Ready && !minion.Attacked ? 1.5 : .25) * EffectiveAttack(minion) +
                (IncomingMultiplier(minion) == 1 ? Math.Min(5, minion.Health) * .75 : 0) +
                (IsStealthed(minion) ? 1 : 0) + (IsTaunting(minion) ? .5 : 0));
        }

        private int BotFaceAttackDamage(int owner, Target face)
        {
            var minions = P(owner).BoardList.Where(minion => AttackStatus(owner, minion.Uid, face).Ok);
            return minions.Sum(EffectiveAttack) + (AttackStatus(owner, null, face).Ok ? HeroAttackValue(owner) : 0);
        }

        private double BotAttackScore(int owner, Minion attacker, Target target)
        {
            var player = P(owner);
            var enemy = P(Other(owner));
            var damage = attacker == null ? HeroAttackValue(owner) : EffectiveAttack(attacker);
            var remaining = enemy.Health + enemy.Armor;
            if (target.IsHero)
                return remaining <= damage ? 1000 : 12 + damage * 1.5 + (remaining <= 10 ? 5 : 0);
            var defender = FindMinion(target.Owner, target.Uid);
            var dealt = damage * IncomingMultiplier(defender);
            var retaliation = EffectiveAttack(defender);
            var received = attacker == null ? (player.HeroImmune ? 0 : retaliation) : retaliation * IncomingMultiplier(attacker);
            if (attacker == null && received >= player.Health + player.Armor)
                return -100;
            var kills = dealt >= defender.Health;
            var dies = attacker != null && received >= attacker.Health;
            var threat = enemy.BoardList.Where(m => !m.Has(TimedKind.Frozen) && !m.Has(TimedKind.Tethered) && !IsVeil(m))
                .Sum(EffectiveAttack) + (enemy.Weapon?.Attack ?? 0);
            var life = player.Health + player.Armor;
            var defense = kills && retaliation > 0 && threat >= life ? 22 : 0;
            var opensFace = 0d;
            if (IsTaunting(defender))
            {
                var lastGuard = !enemy.BoardList.Any(m => m != defender && !IsStealthed(m) && IsTaunting(m));
                var heroHealthLoss = Math.Max(0, received - player.Armor);
                var safeHeroTrade = attacker == null && player.Health > 20
                    && heroHealthLoss <= 7 && player.Health - heroHealthLoss >= 14
                    && life - received > Math.Max(0, threat - (kills ? retaliation : 0));
                var followUp = kills ? 0 : BotDamageAvailableAgainstGuard(owner, attacker, target, defender);
                var canClear = kills || dealt + followUp >= defender.Health;

                if (kills)
                    opensFace += lastGuard ? 13 : 8;
                if (attacker == null)
                {
                    if (safeHeroTrade && (canClear || dealt > 0))
                        opensFace += canClear ? 12 : 5;
                    // If the hero can take a safe hit, keep a creature free for the opened lane.
                    else if (!kills)
                        opensFace -= 2;
                }
                else if (canClear)
                    opensFace += lastGuard ? 9 : 5;
                else if (!dies && dealt > 0)
                    opensFace += 3;
            }
            var pressure = kills ? 4 + retaliation * 1.5 : 0;
            if (kills && HasDeathrattle(defender))
                pressure -= 2;
            if (dies && HasDeathrattle(attacker))
                pressure += 2;
            if (HasCleave(attacker, player.Weapon))
                foreach (var neighbor in CleaveNeighbors(target.Owner, defender, attacker))
                {
                    var splash = damage * IncomingMultiplier(neighbor);
                    pressure += Math.Min(splash, neighbor.Health) * .7;
                    if (splash >= neighbor.Health)
                        pressure += 4 + EffectiveAttack(neighbor) * 1.5 - (HasDeathrattle(neighbor) ? 2 : 0);
                }
            return defense + opensFace + pressure + Math.Min(dealt, defender.Health) * .35
                - (dies ? 2 + EffectiveAttack(attacker) * .75 : 0) - (attacker == null ? received * .6 : 0);
        }

        private int BotDamageAvailableAgainstGuard(int owner, Minion attacker, Target target, Minion defender)
        {
            var player = P(owner);
            var attack = player.BoardList.Where(m => m != attacker && AttackStatus(owner, m.Uid, target).Ok)
                .Sum(EffectiveAttack);
            if (attacker != null && AttackStatus(owner, null, target).Ok)
            {
                var retaliation = player.HeroImmune ? 0 : EffectiveAttack(defender);
                if (player.Health > 20 && retaliation < player.Health + player.Armor
                    && Math.Max(0, retaliation - player.Armor) <= 7)
                    attack += HeroAttackValue(owner);
            }
            return attack * IncomingMultiplier(defender);
        }

        private static IReadOnlyDictionary<string, IReadOnlyList<string>> BotChoices(ChoiceSpec spec)
        {
            if (spec == null || spec.Blocked)
                return null;
            var choices = new Dictionary<string, IReadOnlyList<string>>();
            foreach (var step in spec.Steps)
            {
                var names = new HashSet<string>();
                var ids = new List<string>();
                foreach (var option in step.Options)
                {
                    if (ids.Count >= step.Max)
                        break;
                    if (!names.Add(option.CardId) && step.DistinctCardIds)
                        continue;
                    ids.Add(option.Id);
                }
                choices.Add(step.Key, ids);
            }
            if (choices.ContainsKey("fireTarget") && !choices["zav"].Contains(ZavPrefix + FireSpirit))
                choices["fireTarget"] = Array.Empty<string>();
            return choices;
        }

        private sealed class BotOption
        {
            public HandCard Hand;
            public CardDefinition Card;
            public CardStatus Status;
            public Target Target;
            public double Score;
        }
    }
}
