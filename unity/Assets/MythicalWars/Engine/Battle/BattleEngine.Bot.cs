using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using MythicalWars.Engine.Cards;

namespace MythicalWars.Engine.Battle
{
    public sealed partial class BattleEngine
    {
        private static readonly Regex BotDrawText = new Regex("Вазьм|вазм|Вазьмі|Добор", RegexOptions.CultureInvariant);
        private static readonly Regex BotHealText = new Regex("аднаўля|леч", RegexOptions.CultureInvariant);
        private static readonly HashSet<string> BotHeals = new HashSet<string> { "KNZ-017", "KNZ-037" };

        private static readonly HashSet<string> BotBuffs = new HashSet<string>
        {
            "KNZ-001", "KNZ-004", "KNZ-011", "KNZ-015", "NCR-018", "NCR-023", "NCR-028", "CHR-008", "CHR-025"
        };

        private static readonly HashSet<string> BotWeakens = new HashSet<string> { "NEU-015", "CHR-024", "CHR-036" };

        private static readonly Dictionary<string, int> BotDamage = new Dictionary<string, int>
        {
            { "CHR-001", 1 }, { "NCR-020", 3 }, { "NCR-010", 2 }, { "KNZ-014", 3 }, { "KNZ-038", 4 }, { "NEU-023", 1 }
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
            foreach (var action in BotLethal(owner))
                yield return action;
            if (_s.Phase == BattlePhase.Ended)
                yield break;
            for (var iteration = 0; iteration < 25 && _s.Phase == BattlePhase.Battle; iteration++)
            {
                var played = BotPlay(owner);
                if (played == null)
                    break;
                yield return played;
            }
            if (_s.Phase == BattlePhase.Battle)
            {
                var power = BotHeroPower(owner);
                if (power != null)
                    yield return power;
                foreach (var action in BotAttacks(owner))
                    yield return action;
            }
            if (_s.Phase == BattlePhase.Battle)
                EndTurn(owner);
        }

        // A lethal attack that is already available goes before spending mana.
        private IEnumerable<BotAction> BotLethal(int owner)
        {
            var player = P(owner);
            var enemy = P(Other(owner));
            var face = Target.Hero(Other(owner));
            var attackers = player.BoardList
                .Where(minion => minion.Ready && !minion.Attacked && EffectiveAttack(minion) > 0 && !minion.Has(TimedKind.Frozen) &&
                    minion.CardId != "NCR-009")
                .ToList();
            var damage = attackers.Sum(EffectiveAttack) +
                (HeroAttackValue(owner) > 0 && !player.HeroAttacked ? HeroAttackValue(owner) : 0);
            if (enemy.BoardList.Any(minion => IsTaunting(minion) && !minion.Stealth) || damage < enemy.Health + enemy.Armor)
                yield break;
            foreach (var minion in attackers)
            {
                if (_s.Phase != BattlePhase.Battle)
                    break;
                if (Attack(owner, minion.Uid, face).Ok)
                    yield return new BotAction(BotActionKind.Attack, null, minion.Uid, face);
            }
            if (_s.Phase == BattlePhase.Battle && HeroAttackValue(owner) > 0 && !player.HeroAttacked && Attack(owner, null, face).Ok)
                yield return new BotAction(BotActionKind.Attack, null, null, face);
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
                if (status.TargetMode == TargetMode.None || target != null)
                    options.Add(new BotOption { Hand = hand, Card = card, Status = status, Target = target, Score = BotPlayScore(owner, card, status.Cost) });
            }
            foreach (var option in options
                .OrderByDescending(option => option.Score)
                .ThenByDescending(option => option.Card.CostValue ?? 0)
                .ThenBy(option => option.Hand.Uid, StringComparer.Ordinal))
                if (PlayCard(owner, option.Hand.Uid, option.Target, BotChoices(option.Status.Choice)).Ok)
                    return new BotAction(BotActionKind.Play, option.Card.CardId, null, option.Target);
            return null;
        }

        private BotAction BotHeroPower(int owner)
        {
            var power = HeroPower(owner);
            if (!power.Ok)
                return null;
            var ally = power.Targeted && power.Id != HeroPowerId.WarlockDrain
                ? P(owner).BoardList
                    .Where(minion => IsHeroPowerTarget(owner, Target.Minion(owner, minion.Uid)))
                    .OrderBy(minion => minion.Stealth)
                    .ThenByDescending(EffectiveAttack)
                    .FirstOrDefault()
                : null;
            var target = power.Id == HeroPowerId.WarlockDrain ? Target.Hero(Other(owner))
                : ally != null ? Target.Minion(owner, ally.Uid)
                : null;
            return UseHeroPower(owner, target).Ok ? new BotAction(BotActionKind.HeroPower, null, null, target) : null;
        }

        private IEnumerable<BotAction> BotAttacks(int owner)
        {
            var player = P(owner);
            var attackers = player.BoardList
                .Where(minion => minion.Ready && !minion.Attacked && !minion.Has(TimedKind.Frozen))
                .Select(minion => minion.Uid)
                .ToList();
            if (HeroAttackValue(owner) > 0 && !player.HeroAttacked)
                attackers.Add(null);
            foreach (var uid in attackers)
            {
                if (_s.Phase != BattlePhase.Battle)
                    yield break;
                var minion = uid == null ? null : FindMinion(owner, uid);
                if (uid != null && minion == null)
                    continue;
                var goal = EligibleAttackTargets(owner, uid)
                    .Where(target => !target.IsHero || minion?.CardId != "NCR-009")
                    .OrderByDescending(target => BotAttackScore(owner, minion, target))
                    .FirstOrDefault();
                if (goal != null && Attack(owner, uid, goal).Ok)
                    yield return new BotAction(BotActionKind.Attack, null, uid, goal);
            }
        }

        private Target BotTarget(int owner, CardDefinition card)
        {
            var mode = ModeOf(owner, card.CardId);
            if (mode == TargetMode.None)
                return null;
            var options = AllMinions()
                .Select(entry => Target.Minion(entry.Owner, entry.Minion.Uid))
                .Where(target => IsCardTarget(owner, card.CardId, target))
                .ToList();
            if (mode == TargetMode.Any && (P(Other(owner)).Health <= 1 || options.Count == 0))
                return Target.Hero(Other(owner));
            return options
                .OrderByDescending(target => BotTargetScore(owner, card.CardId, target))
                .ThenBy(target => target.Uid, StringComparer.Ordinal)
                .FirstOrDefault();
        }

        private double BotTargetScore(int owner, string cardId, Target target)
        {
            var minion = FindMinion(target.Owner, target.Uid);
            double attack = EffectiveAttack(minion);
            if (BotHeals.Contains(cardId))
                return Math.Max(0, minion.MaxHealth - minion.Health) * 4 + attack * .3 + (minion.IsSpirit ? 2 : 0);
            if (BotBuffs.Contains(cardId))
                return attack * 1.3 + minion.Health * .25 + (minion.Ready && !minion.Attacked ? 2 : 0);
            if (target.Owner == owner)
                return -(attack * 1.2 + minion.Health);
            BotDamage.TryGetValue(cardId, out var damage);
            var lethal = damage > 0 && minion.Health <= damage ? 12 : 0;
            return lethal + attack * 1.2 + (minion.Taunt ? 2 : 0) + (BotWeakens.Contains(cardId) ? attack * 2 : 0) -
                Math.Max(0, damage - minion.Health) * .15;
        }

        private double BotPlayScore(int owner, CardDefinition card, int cost)
        {
            var player = P(owner);
            double value;
            if (card.Type == CardType.Creature)
            {
                value = 4 + (card.Attack ?? 0) * .65 + (card.Health ?? 0) * .55 + Math.Min(cost, 8) * .2;
                if (player.BoardList.Count == 0)
                    value += 1.5;
                if (card.Ability.Contains("Правакацыя"))
                    value += 2;
                if (player.BoardList.Count >= 6)
                    value -= 3;
            }
            else if (card.Type == CardType.Weapon)
            {
                value = 3 + (card.Attack ?? 0) * .75 + (card.Durability ?? 0) * .5;
                if (player.Weapon != null)
                    value -= 4;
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
                if (card.CardId == "CHR-038" || card.CardId == "NCR-022")
                    value += P(Other(owner)).BoardList.Count * 1.4 - player.BoardList.Count * .7;
                if (card.CardId == "CHR-044")
                    value += Math.Min(3, MaxBoard - player.BoardList.Count) * 1.5;
            }
            return value - cost * .1;
        }

        private double BotAttackScore(int owner, Minion attacker, Target target)
        {
            var player = P(owner);
            var enemy = P(Other(owner));
            var damage = attacker == null ? HeroAttackValue(owner) : EffectiveAttack(attacker);
            if (target.IsHero)
                return enemy.Health <= damage ? 1000 : 5 + damage * .9 + (enemy.BoardList.Count > 0 ? -.5 : 1);
            var defender = FindMinion(target.Owner, target.Uid);
            var dealt = damage * IncomingMultiplier(defender);
            var retaliation = EffectiveAttack(defender);
            var received = attacker == null ? retaliation : retaliation * IncomingMultiplier(attacker);
            var dies = received >= (attacker == null ? player.Health + player.Armor : attacker.Health);
            return (dealt >= defender.Health ? 15 : 0) + retaliation * 1.5 + (defender.Taunt ? 2 : 0) + Math.Min(dealt, defender.Health) * .25 -
                (dies ? attacker == null ? 12 : 6 + EffectiveAttack(attacker) : 0);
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
