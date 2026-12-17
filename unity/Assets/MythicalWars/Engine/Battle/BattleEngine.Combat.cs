using System;
using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Cards;

namespace MythicalWars.Engine.Battle
{
    public sealed partial class BattleEngine
    {
        // Time of day, auras and attack.
        private TimeAffinity AffinityOf(Minion minion)
        {
            var owner = BoardOwner(minion);
            if (owner < 0)
                return minion.Affinity;
            if (minion.Has(TimedKind.Day))
                return TimeAffinity.Day;
            if (minion.Has(TimedKind.Night))
                return TimeAffinity.Night;
            return minion.Affinity;
        }

        private static bool HasNeighbour(PlayerState player, Minion minion, Func<Minion, bool> filter)
        {
            var index = player.BoardList.IndexOf(minion);
            return index > 0 && filter(player.BoardList[index - 1]) ||
                index + 1 < player.BoardList.Count && filter(player.BoardList[index + 1]);
        }

        // "Acts as by day or night" overrides both the clock and the veil of darkness.
        private bool HasBladeOfDawn(Minion minion)
        {
            if (minion.Affinity != TimeAffinity.Day)
                return false;
            var owner = BoardOwner(minion);
            return owner >= 0 && P(owner).Weapon?.CardId == "KNZ-032";
        }

        private bool IsDayForCreatures(int owner) => P(owner).Torchlight || IsDay;

        public bool IsLocallyBright(Minion minion)
        {
            var owner = BoardOwner(minion);
            if (owner >= 0 && P(owner).Torchlight)
                return true;
            if (HasBladeOfDawn(minion))
                return true;
            if (minion.Has(TimedKind.Day))
                return true;
            if (minion.Has(TimedKind.Night))
                return false;
            if (owner >= 0)
            {
                var player = P(owner);
                if (minion.IsHuman && HasNeighbour(player, minion, other => other.CardId == "KNZ-019" && !other.Silenced))
                    return true;
                if (HasNeighbour(player, minion, IsVeil))
                    return false;
            }
            return IsDay;
        }

        private static bool IsVeil(Minion minion)
        {
            return !minion.Silenced && (minion.HeroPowerToken == HeroPowerToken.Idol || minion.CardId == "TKN-010");
        }

        private bool IsUnfavorable(Minion minion)
        {
            if (HasBladeOfDawn(minion))
                return false;
            if (minion.CardId == "HLS-004" && !minion.Silenced)
                return false;
            if (minion.CardId == "KNZ-044" && !minion.Silenced && !IsLocallyBright(minion))
                return false;
            var affinity = AffinityOf(minion);
            return affinity == TimeAffinity.Day && !IsLocallyBright(minion) || affinity == TimeAffinity.Night && IsLocallyBright(minion);
        }

        public int IncomingMultiplier(Minion minion)
        {
            return _s.TimeMode != TimeMode.Off && IsUnfavorable(minion) ? 2 : 1;
        }

        public int EffectiveAttack(Minion minion)
        {
            if (minion.Has(TimedKind.ZeroAttack))
                return 0;
            var owner = BoardOwner(minion);
            var amount = minion.Attack + (owner < 0 ? 0 : AuraAttack(minion, owner));
            foreach (var effect in minion.TimedList)
                if (effect.Kind == TimedKind.Attack)
                    amount += effect.Amount;
            amount = Math.Max(0, amount);
            if (_s.TimeMode == TimeMode.Off || !IsUnfavorable(minion))
                return amount;
            return _s.TimeMode == TimeMode.Ceil ? (amount + 1) / 2 : amount / 2;
        }

        private bool IsStealthed(Minion minion)
        {
            // Keep the aura separate from granted/printed Stealth. Attacking still clears the latter.
            if (minion.Stealth)
                return true;
            var owner = BoardOwner(minion);
            return owner >= 0 && IsDayForCreatures(owner) && P(owner).BoardList.Any(source =>
                source != minion && source.CardId == "HLS-008" && source.Health > 0 && !source.Silenced);
        }

        private int AuraAttack(Minion minion, int owner)
        {
            var player = P(owner);
            var attack = _s.Turn == owner ? -player.TurnAttackReduction : 0;
            foreach (var source in player.BoardList)
            {
                if (source.Silenced)
                    continue;
                if (source.CardId == "KNZ-005" && source != minion && minion.IsDruzhina)
                    attack++;
                if (source.CardId == "NEU-007" && source != minion && minion.IsPeasant)
                    attack++;
                if (source.CardId == "NEU-004" && source == minion && player.BoardList.Any(other => other.IsPeasant))
                    attack++;
                if (source.CardId == "NCR-014" && source.Health > 0 && minion.IsUndead)
                    attack++;
                if (source.CardId == "NEU-027" && minion.IsCat)
                    attack += 2;
            }
            if (!minion.Silenced && (minion.CardId == "CHR-029" || minion.CardId == "CHR-039") && HasSwarm(owner, minion))
                attack++;
            if (!minion.Silenced && minion.CardId == "HLS-008")
                attack += player.BoardList.Count(ally => ally.CreatureType == CreatureType.Beast);
            if (!minion.Silenced && minion.CardId == "CHR-042" && HasSwarm(owner, minion))
                attack += 2;
            attack -= 2 * _s.Players.SelectMany(side => side.BoardList)
                .Count(source => source.CardId == "CHR-027" && source != minion && !source.Silenced && source.Health > 0);
            return attack;
        }

        private static int AuraHealth(PlayerState player, Minion minion)
        {
            var health = 0;
            foreach (var source in player.BoardList)
            {
                if (source.CardId == "KNZ-024" && minion.IsHuman)
                    health++;
                if (source.CardId == "NEU-019" && source != minion && minion.IsHuman)
                    health++;
                if (source.CardId == "NEU-039" && minion.IsSpirit)
                    health++;
            }
            return health;
        }

        private void SyncAuras()
        {
            for (var owner = 0; owner < 2; owner++)
                foreach (var minion in P(owner).BoardList)
                {
                    if (minion.CardId == "CHR-029" && minion.SummonedTurn == _s.Turns && _s.Turn == owner && !minion.Attacked)
                        minion.Ready = minion.Charge || HasKasnaRush(owner, minion);
                    var desired = AuraHealth(P(owner), minion);
                    var delta = desired - minion.AuraHealth;
                    minion.MaxHealth += delta;
                    minion.Health += delta;
                    minion.AuraHealth = desired;
                }
        }

        private void AddTimed(Minion minion, TimedKind kind, int amount, int untilOwner, int remaining = 1)
        {
            var before = EffectiveAttack(minion);
            minion.TimedList.Add(new TimedEffect(kind, amount, untilOwner, remaining));
            RecordBuff(minion, EffectiveAttack(minion) - before);
        }

        private void RecordBuff(Minion minion, int amount)
        {
            var owner = BoardOwner(minion);
            if (owner >= 0)
                Record(BattleStepKind.Buff, owner, minion.Uid, minion.CardId, Target.Minion(owner, minion.Uid), amount);
        }

        private static int Cleanse(Minion minion)
        {
            var removed = minion.TimedList.RemoveAll(effect =>
                effect.Kind == TimedKind.Frozen || effect.Kind == TimedKind.ZeroAttack ||
                effect.Kind == TimedKind.Attack && effect.Amount < 0);
            if (minion.Infected)
                removed++;
            minion.Infected = false;
            if (minion.Cursed)
                removed++;
            minion.Cursed = false;
            return removed;
        }

        private void Buff(Minion minion, int attack, int health)
        {
            if (minion == null)
                return;
            minion.Attack += attack;
            minion.MaxHealth += health;
            minion.Health += health;
            RecordBuff(minion, attack + health);
        }

        // Summoning.
        private Minion Summon(int owner, CardDefinition card, int bonus = 0, bool taunt = false, bool charge = false,
            bool withCorpses = false, int? position = null, bool resurrected = false)
        {
            var player = P(owner);
            if (card == null || player.BoardList.Count >= MaxBoard)
                return null;
            var text = card.Ability.Trim();
            var minion = new Minion
            {
                Uid = NextUid(),
                CardId = card.CardId,
                Name = card.Name,
                Attack = (card.Attack ?? 0) + bonus,
                Health = (card.Health ?? 0) + bonus,
                MaxHealth = (card.Health ?? 0) + bonus,
                Affinity = card.TimeAffinity,
                CreatureType = card.CreatureType,
                Subtype = card.Subtype,
                Taunt = taunt || card.CardId is not ("KNZ-041" or "CHR-022") && TauntText.IsMatch(text),
                Charge = charge || ChargeText.IsMatch(text),
                Stealth = StealthText.IsMatch(text),
                Unsupported = Support(card) == AbilitySupport.Partial,
                Token = card.Origin == "token" || card.CardId.StartsWith("TKN-", StringComparison.Ordinal),
                SummonedWithCorpses = withCorpses,
                WasResurrected = resurrected,
                SummonedTurn = _s.Turns
            };
            minion.Ready = minion.Charge || HasPrintedRush(minion);
            player.BoardList.Insert(position ?? player.BoardList.Count, minion);
            SyncAuras();
            Log(Who(owner) + " призывает " + minion.Name + ".", "summon", owner, minion.CardId);
            Record(BattleStepKind.Summon, owner, minion.Uid, minion.CardId);
            if (minion.IsPeasant && minion.Attack == 1 && player.BoardList.Any(source => source != minion && source.CardId == "NEU-010"))
                Buff(minion, 1, 1);
            return minion;
        }

        private List<Minion> SummonTokens(int owner, string id, int count, int bonus = 0, bool taunt = false, bool charge = false)
        {
            var result = new List<Minion>();
            for (var i = 0; i < count; i++)
            {
                var minion = Summon(owner, _tokens[id], bonus, taunt, charge);
                if (minion == null)
                    break;
                result.Add(minion);
            }
            return result;
        }

        private Minion RandomMinion(int owner, Func<Minion, bool> filter)
        {
            return Pick(P(owner).BoardList.Where(filter).ToList());
        }

        private Minion MostWounded(int owner)
        {
            return P(owner).BoardList
                .Where(minion => minion.Health < minion.MaxHealth)
                .OrderBy(minion => minion.Health - minion.MaxHealth)
                .FirstOrDefault();
        }

        // Damage and healing.
        private int DamageHero(int owner, int amount, DamageVisual visual = DamageVisual.Default)
        {
            var player = P(owner);
            if (player.HeroImmune)
                return 0;
            var packet = Math.Max(0, amount);
            var armorLoss = Math.Min(packet, Math.Max(0, player.Armor));
            var healthLoss = Math.Min(Math.Max(0, player.Health), packet - armorLoss);
            player.Armor -= armorLoss;
            player.Health -= packet - armorLoss;
            var actual = armorLoss + healthLoss;
            if (actual > 0)
            {
                player.LastDamageTurn = _s.Turns;
                Log("Герой " + Whose(owner) + " получает " + actual + " урона.", "damage", owner, null, actual);
                Record(BattleStepKind.Damage, owner, target: Target.Hero(owner), amount: actual, damageVisual: visual);
            }
            CheckEnd();
            return actual;
        }

        private int HealHero(int owner, int amount)
        {
            var player = P(owner);
            if (player.Health <= 0)
                return 0;
            var before = player.Health;
            player.Health = Math.Min(MaxHeroHealth, player.Health + Math.Max(0, amount));
            var restored = player.Health - before;
            if (restored != 0)
            {
                Log("Герой " + Whose(owner) + " восстанавливает " + restored + " здоровья.", "healing", owner, null, restored);
                Record(BattleStepKind.Heal, owner, target: Target.Hero(owner), amount: restored);
            }
            return restored;
        }

        private int HealMinion(int owner, string uid, int amount)
        {
            var minion = FindMinion(owner, uid);
            if (minion == null)
                return 0;
            var before = minion.Health;
            minion.Health = Math.Min(minion.MaxHealth, minion.Health + Math.Max(0, amount));
            var restored = minion.Health - before;
            if (restored > 0)
            {
                Log(minion.Name + " восстанавливает " + restored + " здоровья.", "healing", owner, minion.CardId, restored);
                Record(BattleStepKind.Heal, owner, uid, minion.CardId, Target.Minion(owner, uid), restored);
                if (minion.CardId == "KNZ-028")
                    Buff(RandomMinion(owner, other => other.IsHuman), 1, 1);
            }
            return restored;
        }

        private int DamageMinion(int owner, string uid, int amount, bool batch = false, DamageVisual visual = DamageVisual.Default, Minion source = null, bool fixedAmount = false)
        {
            var minion = FindMinion(owner, uid);
            if (minion == null)
                return 0;
            var packet = Math.Max(0, amount) * (fixedAmount ? 1 : IncomingMultiplier(minion));
            var actual = Math.Min(Math.Max(0, minion.Health), packet);
            var poisoned = actual > 0 && HasPoison(source);
            minion.Health -= packet;
            if (actual > 0)
                Record(BattleStepKind.Damage, owner, uid, minion.CardId, Target.Minion(owner, uid), actual, damageVisual: poisoned ? DamageVisual.Poison : visual);
            if (actual > 0 && !minion.Silenced && minion.CardId == "KNZ-042")
                GainArmor(owner, 1);
            if (actual > 0 && minion.Health > 0 && !minion.Silenced && minion.CardId == "CHR-041" && HasSwarm(owner, minion) &&
                minion.DamageTriggeredTurn != _s.Turns)
            {
                minion.DamageTriggeredTurn = _s.Turns;
                Buff(minion, 1, 0);
            }
            if (actual > 0)
                Log(minion.Name + " получает " + actual + " урона.", "damage", owner, minion.CardId, actual);
            if (poisoned)
                minion.Health = Math.Min(0, minion.Health);
            if (!batch)
                RemoveDead();
            return actual;
        }

        private void AreaDamage(IEnumerable<(int Owner, Minion Minion)> targets, int amount)
        {
            Together(() =>
            {
                foreach (var (owner, minion) in targets)
                    DamageMinion(owner, minion.Uid, amount, true);
            });
            RemoveDead();
        }

        private void GainArmor(int owner, int amount)
        {
            P(owner).Armor += amount;
            Record(BattleStepKind.Buff, owner, target: Target.Hero(owner), amount: amount);
        }

        private bool IsTaunting(Minion minion)
        {
            return minion.Taunt || minion.CardId == "CHR-022" && !minion.Silenced && IsLocallyBright(minion);
        }

        private void Destroy(int owner, string uid)
        {
            var minion = FindMinion(owner, uid);
            if (minion == null)
                return;
            minion.Health = 0;
            RemoveDead();
        }

        // Deaths: the active side first, left to right; triggers of a wave are queued.
        private void RemoveDead()
        {
            DropLostRitualTargets();
            if (_deaths != null)
            {
                CollectDeaths(_deaths);
                return;
            }
            var context = new DeathContext();
            _deaths = context;
            try
            {
                CollectDeaths(context);
                while (context.Queue.Count > 0 && context.Waves < MaxDeathWaves)
                {
                    var (owner, minion, next) = context.Queue.Dequeue();
                    OnFriendlyDeath(owner, minion);
                    OnDeathrattle(owner, minion, next);
                    CollectDeaths(context);
                }
                if (context.Waves >= MaxDeathWaves)
                    Log("Защитное ограничение цепочки смертей.");
            }
            finally
            {
                _deaths = null;
            }
            DropLostRitualTargets();
            CheckEnd();
        }

        private void DropLostRitualTargets()
        {
            _s.ScheduledList = _s.ScheduledList
                .Where(task => !task.IsRitual || task.TargetUid == null || FindMinion(task.Owner, task.TargetUid) != null)
                .ToList();
        }

        private void CollectDeaths(DeathContext context)
        {
            while (context.Waves < MaxDeathWaves)
            {
                SyncAuras();
                var dying = Side(_s.Turn, minion => minion.Health <= 0)
                    .Concat(Side(Other(_s.Turn), minion => minion.Health <= 0))
                    .ToList();
                if (dying.Count == 0)
                    return;
                context.Waves++;
                var nextLiving = dying.Where(entry => IsDragonEgg(entry.Minion)).ToDictionary(entry => entry.Minion,
                    entry => P(entry.Owner).BoardList.Skip(P(entry.Owner).BoardList.IndexOf(entry.Minion) + 1)
                        .FirstOrDefault(other => other.Health > 0 || other.Reborn));
                // Remove departing creatures before death effects. Reborn creatures keep their places.
                foreach (var (owner, minion) in dying)
                {
                    if (!minion.Reborn)
                        P(owner).BoardList.Remove(minion);
                }
                var departed = new List<Target>();
                var reborn = new List<(int Owner, Minion Minion)>();
                foreach (var (owner, minion) in dying)
                {
                    if (minion.Reborn)
                    {
                        minion.Reborn = false;
                        minion.TimedList.RemoveAll(effect => effect.Kind == TimedKind.Frozen);
                        minion.Health = minion.MaxHealth;
                        minion.Ready = false;
                        minion.Attacked = true;
                        Log(minion.Name + ": Перараджэнне — восстановлено здоровье.");
                        reborn.Add((owner, minion));
                        continue;
                    }
                    if (!minion.WasResurrected)
                        RecordDeath(owner, minion);
                    if (!minion.SummonedWithCorpses && !minion.WasResurrected)
                        AdjustCorpses(owner, 1, "Гибель " + minion.CardId);
                    Log(minion.Name + " погибает.", "death", owner, minion.CardId);
                    nextLiving.TryGetValue(minion, out var next);
                    context.Queue.Enqueue((owner, minion, next));
                    departed.Add(Target.Minion(owner, minion.Uid));
                }
                if (departed.Count > 0)
                    Record(BattleStepKind.Death, _s.Turn, dead: departed);
                foreach (var (owner, minion) in reborn)
                    Record(BattleStepKind.Rebirth, owner, minion.Uid, minion.CardId);
            }
        }

        // Graveyard and corpses.
        private void RecordDeath(int owner, Minion minion)
        {
            var player = P(owner);
            var entry = new GraveEntry
            {
                Uid = minion.Uid,
                CardId = minion.CardId,
                Name = minion.Name,
                Token = minion.Token,
                SummonedWithCorpses = minion.SummonedWithCorpses,
                Turn = _s.Turns,
                Hour = _s.Time,
                Attack = minion.Attack,
                Health = minion.MaxHealth,
                DeathId = "g" + ++_s.GraveSerial
            };
            player.GraveyardList.Add(entry);
            player.GraveyardHistoryList.Add(new GraveHistoryEntry
            {
                EventId = entry.DeathId,
                DeathId = entry.DeathId,
                CardId = entry.CardId,
                Uid = entry.Uid,
                Name = entry.Name,
                Turn = entry.Turn,
                Hour = entry.Hour
            });
            Log(minion.Name + " → личное кладбище.", "graveyard", owner, minion.CardId);
        }

        private void TakeFromGrave(int owner, string uid, string source)
        {
            var player = P(owner);
            var index = player.GraveyardList.FindIndex(grave => grave.Uid == uid);
            if (index < 0)
                return;
            var entry = player.GraveyardList[index];
            player.GraveyardList.RemoveAt(index);
            player.GraveyardHistoryList.Add(new GraveHistoryEntry
            {
                EventId = "g" + ++_s.GraveSerial,
                Removed = true,
                DeathId = entry.DeathId,
                CardId = entry.CardId,
                Uid = entry.Uid,
                Name = entry.Name,
                Turn = _s.Turns,
                Hour = _s.Time,
                Source = source
            });
            Log(entry.Name + " удалена из кладбища: " + source + ".", "graveyard", owner, entry.CardId);
        }

        private void AdjustCorpses(int owner, int delta, string source)
        {
            var player = P(owner);
            if (delta < 0 && player.Corpses < -delta)
                return;
            player.Corpses += delta;
            player.CorpseLedgerList.Add(new CorpseEntry
            {
                EventId = "c" + ++_s.GraveSerial,
                Turn = _s.Turns,
                Hour = _s.Time,
                Amount = delta,
                Balance = player.Corpses,
                Source = source
            });
            Log(source + ": " + (delta > 0 ? "+" : "") + delta + " трупы (всего " + player.Corpses + ").", "resource", owner, null, delta);
        }

        private bool IsEligibleForResurrection(GraveEntry entry)
            => entry != null && !entry.Token && !entry.SummonedWithCorpses && _s.Card(entry.CardId)?.Type == CardType.Creature;

        private List<GraveEntry> ResurrectionPool(int owner, int minCost = 0)
            => P(owner).GraveyardList.Where(entry => IsEligibleForResurrection(entry) &&
                (minCost == 0 || _s.Card(entry.CardId).CostType == CostType.Mana && (_s.Card(entry.CardId).CostValue ?? 0) >= minCost)).ToList();

        private bool ResurrectRandom(int owner, int minCost, string source)
        {
            if (P(owner).BoardList.Count >= MaxBoard)
                return false;
            var entry = Pick(ResurrectionPool(owner, minCost));
            if (entry == null || Summon(owner, _s.Card(entry.CardId), resurrected: true) == null)
                return false;
            TakeFromGrave(owner, entry.Uid, source);
            return true;
        }

        // Attacks.
        public IReadOnlyList<Target> EligibleAttackTargets(int owner, string attackerUid = null)
        {
            var enemy = Other(owner);
            var visible = P(enemy).BoardList.Where(minion => !IsStealthed(minion)).ToList();
            var ignoresTaunt = P(owner).ForestIgnoresTaunt &&
                (attackerUid == null || FindMinion(owner, attackerUid)?.CreatureType == CreatureType.Beast);
            var taunts = ignoresTaunt ? new List<Minion>() : visible.Where(IsTaunting).ToList();
            var targets = (taunts.Count > 0 ? taunts : visible).Select(minion => Target.Minion(enemy, minion.Uid)).ToList();
            if (taunts.Count == 0 && !P(enemy).HeroProtectedFromAttacks)
                targets.Add(Target.Hero(enemy));
            return targets;
        }

        public int HeroAttackValue(int owner)
        {
            var player = P(owner);
            return (player.Weapon?.Attack ?? 0) + player.PermanentHeroAttack + player.TemporaryHeroAttack;
        }

        // A null attacker means the hero.
        public ActionResult AttackStatus(int owner, string attackerUid, Target target)
        {
            if (_s.Phase != BattlePhase.Battle || _s.Turn != owner)
                return ActionResult.Fail("Сейчас не ваш ход.");
            var player = P(owner);
            if (target == null || !EligibleAttackTargets(owner, attackerUid).Any(allowed =>
                allowed.Kind == target.Kind && allowed.Owner == target.Owner && (target.IsHero || allowed.Uid == target.Uid)))
                return ActionResult.Fail("Недопустимая цель: проверьте Правакацыю и Маскіроўку.");
            if (attackerUid == null)
                return player.HeroAttacked || player.FrozenThroughTurn.HasValue || HeroAttackValue(owner) <= 0
                    ? ActionResult.Fail("Герой не готов атаковать.")
                    : ActionResult.Success;
            var attacker = FindMinion(owner, attackerUid);
            if (attacker == null || !attacker.Ready || attacker.Attacked || attacker.Has(TimedKind.Frozen) || attacker.Has(TimedKind.Tethered))
                return ActionResult.Fail("Существо не готово атаковать.");
            if ((HasPrintedRush(attacker) || HasKasnaRush(owner, attacker)) && attacker.SummonedTurn == _s.Turns && target.IsHero)
                return ActionResult.Fail("Націск в ход появления разрешает атаковать только существ.");
            if (EffectiveAttack(attacker) <= 0)
                return ActionResult.Fail("Атака равна 0.");
            return ActionResult.Success;
        }

        public ActionResult Attack(int owner, string attackerUid, Target target)
        {
            return Resolve(() => AttackResolved(owner, attackerUid, target));
        }

        private bool HasBlackCat() => P(0).BoardList.Concat(P(1).BoardList)
            .Any(minion => minion.CardId == "NEU-024" && minion.Health > 0 && !minion.Silenced);

        private static bool HasCleave(Minion attacker, Weapon weapon) =>
            attacker == null ? weapon?.CardId is "ARC-019" or "NCR-029"
                : !attacker.Silenced && attacker.CardId is "KNZ-040" or "ROG-005";

        private IEnumerable<Minion> CleaveNeighbors(int defendingOwner, Minion defender, Minion attacker)
        {
            var board = P(defendingOwner).BoardList;
            var at = board.IndexOf(defender);
            if (at < 0) yield break;
            if (at > 0 && board[at - 1] != attacker) yield return board[at - 1];
            if (at + 1 < board.Count && board[at + 1] != attacker) yield return board[at + 1];
        }

        private ActionResult AttackResolved(int owner, string attackerUid, Target target, bool forced = false, bool spendAttack = true)
        {
            var status = forced ? ActionResult.Success : AttackStatus(owner, attackerUid, target);
            if (!status.Ok)
                return status;
            var player = P(owner);
            Target declaredTarget = null;
            if (!forced && HasBlackCat())
            {
                var targets = AllMinions(minion => minion.Health > 0 && minion.Uid != attackerUid)
                    .Select(entry => Target.Minion(entry.Owner, entry.Minion.Uid)).ToList();
                targets.Add(Target.Hero(Other(owner)));
                if (attackerUid != null)
                    targets.Add(Target.Hero(owner));
                var redirected = Pick(targets);
                if (redirected.Owner != target.Owner || redirected.Kind != target.Kind || redirected.Uid != target.Uid)
                    declaredTarget = target;
                target = redirected;
            }
            else if (!forced && attackerUid != null && (P(0).LakeMist || P(1).LakeMist))
            {
                var targets = AllMinions().Where(entry => entry.Minion.Uid != attackerUid &&
                    (entry.Owner == owner || !IsStealthed(entry.Minion)) && entry.Minion.CardId is not ("TKN-010" or "TKN-016"))
                    .Select(entry => Target.Minion(entry.Owner, entry.Minion.Uid)).ToList();
                targets.Add(Target.Hero(0));
                targets.Add(Target.Hero(1));
                target = Pick(targets);
            }
            var enemy = target.Owner;
            var attacker = attackerUid == null ? null : FindMinion(owner, attackerUid);
            var weapon = player.Weapon;
            var damage = attacker == null ? HeroAttackValue(owner) : EffectiveAttack(attacker);
            var died = false;
            var cleaveKills = 0;
            var counterDealt = 0;
            var dealt = 0;
            Minion defender = null;
            if (!forced && target.IsHero && enemy != owner)
                target = ResolveHeroAttackTraps(enemy, target);
            Record(BattleStepKind.Attack, owner, attackerUid, attacker?.CardId ?? weapon?.CardId, target,
                declaredTarget: declaredTarget);
            if (target.IsHero)
                dealt = DamageHero(enemy, damage);
            else
            {
                defender = FindMinion(enemy, target.Uid);
                var counter = EffectiveAttack(defender);
                var before = defender.Health;
                var bogatyrCleave = attacker?.CardId == "KNZ-040" && !attacker.Silenced;
                var neighbors = HasCleave(attacker, weapon)
                    ? CleaveNeighbors(enemy, defender, attacker).ToArray() : Array.Empty<Minion>();
                Together(() =>
                {
                    dealt = DamageMinion(enemy, defender.Uid, damage, true, source: attacker);
                    counterDealt = attacker == null ? DamageHero(owner, counter) : DamageMinion(owner, attacker.Uid, counter, true, source: defender);
                    foreach (var neighbor in neighbors)
                    {
                        var wasAlive = neighbor.Health > 0;
                        DamageMinion(enemy, neighbor.Uid, damage, true, source: attacker);
                        if (wasAlive && neighbor.Health <= 0)
                            cleaveKills++;
                    }
                });
                died = before > 0 && defender.Health <= 0;
                if (bogatyrCleave && attacker.Health > 0 && (died || cleaveKills > 0))
                {
                    var kills = cleaveKills + (died ? 1 : 0);
                    Buff(attacker, kills, kills);
                }
            }
            Lifesteal(owner, attacker, dealt);
            Lifesteal(enemy, defender, counterDealt);
            if (IsHungryKasna(attacker) && died && attacker.Health > 0 && HasSwarm(owner, attacker))
                Buff(attacker, 1, 1);
            if (IsHungryKasna(defender) && attacker != null && attacker.Health <= 0 && defender.Health > 0 && HasSwarm(enemy, defender))
                Buff(defender, 1, 1);
            if (!target.IsHero)
                RemoveDead();
            if (attacker == null)
            {
                player.HeroAttacked = true;
                if (weapon != null)
                {
                    OnWeaponAttack(owner, died, !target.IsHero);
                    // The weapon might have been replaced by an effect.
                    if (player.Weapon == weapon)
                        SpendDurability(owner);
                }
            }
            else
            {
                if (spendAttack)
                    attacker.Attacked = true;
                attacker.Stealth = false;
                if (attacker.CardId == "ZAV-003" && died)
                    Buff(attacker, 0, 1);
                if (attacker.CardId == "CHR-013" && dealt > 0)
                    HealHero(owner, 2);
            }
            Log(Who(owner) + " атакует " + (target.IsHero ? "героя" : "существо") + ".", "attack", owner);
            CheckEnd();
            return ActionResult.Success;
        }

        private Target ResolveHeroAttackTraps(int owner, Target target)
        {
            var player = P(owner);
            foreach (var id in player.Traps.ToList())
            {
                if (!target.IsHero)
                    break;
                if (id == "ARC-022" && player.BoardList.Count >= MaxBoard)
                    continue;
                var slot = player.Traps.IndexOf(id);
                player.Traps.RemoveAt(slot);
                Log(CardName(id) + ": ловушка раскрывается.", "trap-reveal", owner, id);
                Record(BattleStepKind.TrapReveal, owner, cardId: id, target: Target.Hero(owner), amount: slot);
                if (id == "ARC-021")
                    GainArmor(owner, 8);
                else if (id == "ARC-022")
                {
                    var guard = Summon(owner, _tokens["TKN-020"]);
                    target = Target.Minion(owner, guard.Uid);
                }
            }
            return target;
        }

        private void Lifesteal(int owner, Minion source, int actual)
        {
            if (actual > 0 && HasLifesteal(source))
                HealHero(owner, actual);
        }

        private bool HasPoison(Minion source)
        {
            if (source == null || source.Silenced)
                return false;
            var keywords = _s.Card(source.CardId)?.Keywords;
            return keywords != null && keywords.Split(';').Any(keyword =>
                string.Equals(keyword.Trim(), "Яд", StringComparison.OrdinalIgnoreCase));
        }

        private static bool HasLifesteal(Minion minion)
            => minion != null && !minion.Silenced && (minion.CardId is "CHR-040" or "NCR-007" or "NCR-010");

        private static bool IsHungryKasna(Minion minion)
        {
            return minion != null && !minion.Silenced && minion.CardId == "CHR-040";
        }

        private void SpendDurability(int owner)
        {
            var player = P(owner);
            player.Weapon.Durability--;
            if (player.Weapon.Durability <= 0)
                RemoveWeapon(owner);
        }

        private void RemoveWeapon(int owner)
        {
            var player = P(owner);
            var weapon = player.Weapon;
            player.Weapon = null;
            if (weapon?.CardId == "KNZ-045" && _tokens.ContainsKey("TKN-021"))
                CreateHandCard(owner, "TKN-021", "KNZ-045");
        }

        // Hero powers.
        public HeroPowerStatus HeroPower(int owner)
        {
            var player = P(owner);
            var bright = IsDay;
            var status = new HeroPowerStatus { Cost = 2, Used = player.HeroPowerUsed };
            if (player.HeroProfile is YaromirProfile or YaromirStarterProfile)
            {
                status.Id = bright ? HeroPowerId.YaromirSword : HeroPowerId.YaromirShield;
                status.Name = bright ? "Удар мечом" : "Закрыться щитом";
                status.Cost = bright && player.HeroProfile == YaromirProfile ? 1 : 2;
            }
            else if (player.HeroProfile == ShishProfile)
            {
                status.Id = bright ? HeroPowerId.ShishBlade : HeroPowerId.ShishLasso;
                status.Name = bright ? "Клинок" : "Лассо";
            }
            else if (player.HeroProfile == ForgeProfile)
            {
                status.Id = bright ? HeroPowerId.ForgeWeapon : HeroPowerId.ForgeArmor;
                status.Name = bright ? "Гартаванне зброі" : "Гартаванне";
            }
            else if (player.HeroProfile == PakaciharoshakProfile)
            {
                status.Id = bright ? HeroPowerId.PakRecruit : HeroPowerId.PakBarricade;
                status.Name = bright ? "Призыв Апалчэнца" : "Призыв Барыкады";
            }
            else if (player.HeroProfile == PeasantsProfile)
            {
                status.Id = bright ? HeroPowerId.PeasantCall : HeroPowerId.AncestorCall;
                status.Name = bright ? "Усім мірам!" : "Покліч продкаў";
            }
            else if (player.HeroProfile == MeneskProfile)
            {
                status.Id = bright ? HeroPowerId.MeneskMillstone : HeroPowerId.MeneskNightHarvest;
                status.Name = bright ? "Каменны жарон" : "Начны збор";
            }
            else if (player.HeroProfile == TrainingProfile)
            {
                status.Id = bright ? HeroPowerId.TrainingFormation : HeroPowerId.TrainingNightWatch;
                status.Name = bright ? "Трымай строй!" : "Начная варта";
            }
            else if (player.HeroProfile == VarginProfile)
            {
                status.Id = bright ? HeroPowerId.VarginStealth : HeroPowerId.VarginClaw;
                status.Name = bright ? "Маскіроўка" : "Кіпцюр";
                status.Cost = bright ? 2 : 1;
            }
            else if (player.HeroProfile == DemoProfile || player.HeroProfile == ApprovedProfile ||
                player.HeroProfile == Hero(player.Class)?.Id)
            {
                SetClassPower(player.Class, bright, status);
            }
            if (status.Name == null)
                status.Name = "Сила героя";
            status.Targeted = status.Id is HeroPowerId.WarriorTorch or HeroPowerId.WarlockStrike or HeroPowerId.WarlockDrain or HeroPowerId.VarginStealth
                or HeroPowerId.TrainingFormation or HeroPowerId.TrainingNightWatch or HeroPowerId.MeneskMillstone or HeroPowerId.ShishLasso;
            status.Reason = HeroPowerProblem(owner, status);
            status.Ok = status.Reason == null;
            return status;
        }

        private static void SetClassPower(CardClass heroClass, bool bright, HeroPowerStatus status)
        {
            switch (heroClass)
            {
                case CardClass.Warrior:
                    status.Id = bright ? HeroPowerId.WarriorRecruit : HeroPowerId.WarriorTorch;
                    status.Name = bright ? "Призыв рекрута" : "ФАКЕЛ";
                    break;
                case CardClass.Necromancer:
                    status.Id = bright ? HeroPowerId.NecroIdol : HeroPowerId.NecroUndead;
                    status.Name = bright ? "Призыв идола" : "Призыв мертвеца";
                    break;
                case CardClass.Sorcerer:
                    status.Id = HeroPowerId.DragonEgg;
                    status.Name = "Прызваць яйка";
                    break;
                case CardClass.Warlock:
                    status.Id = bright ? HeroPowerId.WarlockStrike : HeroPowerId.WarlockDrain;
                    status.Name = bright ? "Светлы ўдар Веліміра" : "Тёмный удар Веліміра";
                    status.Cost = bright ? 3 : 1;
                    break;
            }
        }

        private string HeroPowerProblem(int owner, HeroPowerStatus status)
        {
            var player = P(owner);
            if (status.Id == HeroPowerId.Unavailable)
                return "Сила героя для класса «" + player.ClassId + "» не утверждена.";
            if (status.Id == HeroPowerId.ForgeWeapon && (player.Weapon == null || player.Weapon.CardId == "TKN-021"))
                return "Нужно экипировать оружие.";
            if ((status.Id is HeroPowerId.TrainingFormation or HeroPowerId.TrainingNightWatch) &&
                !player.BoardList.Any(minion => minion.IsDruzhina))
                return "Нет своего Дружынніка.";
            if (status.Id == HeroPowerId.VarginStealth && player.BoardList.Count == 0)
                return "Нет дружелюбного существа.";
            if (_s.Phase != BattlePhase.Battle || _s.Turn != owner)
                return "Сейчас не ваш ход.";
            if (player.HeroPowerUsed)
                return "Сила героя уже использована в этом ходу.";
            if (player.Mana < status.Cost)
                return "Недостаточно маны.";
            if (IsSummonPower(status.Id) && player.BoardList.Count >= MaxBoard)
                return "Нет свободного места на поле.";
            if (status.Id is (HeroPowerId.MeneskMillstone or HeroPowerId.ShishLasso) && !P(Other(owner)).BoardList.Any(minion => !IsStealthed(minion)))
                return "Нет доступного вражеского существа.";
            if (status.Id == HeroPowerId.WarriorTorch && !player.BoardList.Any(minion => minion.IsHuman))
                return "Нет дружелюбного существа «Чалавек» для ФАКЕЛА.";
            return null;
        }

        private static bool IsSummonPower(HeroPowerId id)
        {
            return id is HeroPowerId.WarriorRecruit or HeroPowerId.NecroIdol or HeroPowerId.NecroUndead
                or HeroPowerId.PeasantCall or HeroPowerId.AncestorCall or HeroPowerId.PakRecruit or HeroPowerId.PakBarricade or HeroPowerId.MeneskNightHarvest or HeroPowerId.DragonEgg;
        }

        public bool IsHeroPowerTarget(int owner, Target target)
        {
            if (target == null || !target.HasOwner)
                return false;
            var minion = target.IsHero ? null : FindMinion(target.Owner, target.Uid);
            return HeroPower(owner).Id switch
            {
                HeroPowerId.MeneskMillstone or HeroPowerId.ShishLasso => target.Owner == Other(owner) && minion != null && !IsStealthed(minion),
                HeroPowerId.WarlockStrike or HeroPowerId.WarlockDrain => target.IsHero ? target.Owner == Other(owner) : minion != null && (target.Owner == owner || !IsStealthed(minion)),
                HeroPowerId.WarriorTorch => target.Owner == owner && minion != null && minion.IsHuman,
                HeroPowerId.VarginStealth => target.Owner == owner && minion != null,
                HeroPowerId.TrainingFormation or HeroPowerId.TrainingNightWatch => target.Owner == owner && minion != null && minion.IsDruzhina,
                _ => false
            };
        }

        public ActionResult UseHeroPower(int owner, Target target = null)
        {
            return Resolve(() => UseHeroPowerResolved(owner, target));
        }

        private ActionResult UseHeroPowerResolved(int owner, Target target)
        {
            var status = HeroPower(owner);
            if (!status.Ok)
                return ActionResult.Fail(status.Reason);
            if (status.Targeted && !IsHeroPowerTarget(owner, target))
                return ActionResult.Fail("Выберите допустимую цель силы героя.", true);
            var player = P(owner);
            player.Mana -= status.Cost;
            player.HeroPowerUsed = true;
            Record(BattleStepKind.HeroPower, owner, target: target, source: status.Name);
            switch (status.Id)
            {
                case HeroPowerId.MeneskMillstone:
                    DamageMinion(target.Owner, target.Uid, 1);
                    break;
                case HeroPowerId.DragonEgg:
                    SummonTokens(owner, "TKN-017", 1);
                    break;
                case HeroPowerId.MeneskNightHarvest:
                    SummonTokens(owner, "TKN-002", 1);
                    break;
                case HeroPowerId.WarriorRecruit:
                    Summon(owner, _tokens["TKN-001"]);
                    break;
                case HeroPowerId.WarriorTorch:
                    AddTimed(FindMinion(owner, target.Uid), TimedKind.Day, 0, owner);
                    break;
                case HeroPowerId.ForgeWeapon:
                    player.Weapon.Attack++;
                    player.Weapon.Durability++;
                    Record(BattleStepKind.Buff, owner, target: Target.Hero(owner), amount: 1);
                    break;
                case HeroPowerId.PakRecruit:
                    Summon(owner, _tokens["TKN-015"]);
                    break;
                case HeroPowerId.PakBarricade:
                    Summon(owner, _tokens["TKN-016"], taunt: true);
                    break;
                case HeroPowerId.PeasantCall:
                    Summon(owner, _tokens["TKN-004"]);
                    break;
                case HeroPowerId.AncestorCall:
                    Summon(owner, _tokens["TKN-005"]);
                    break;
                case HeroPowerId.TrainingFormation:
                    Buff(FindMinion(owner, target.Uid), 1, 1);
                    break;
                case HeroPowerId.TrainingNightWatch:
                    Buff(FindMinion(owner, target.Uid), 0, 2);
                    break;
                case HeroPowerId.ShishBlade:
                    PlayWeapon(owner, _tokens["TKN-024"]);
                    break;
                case HeroPowerId.ShishLasso:
                    AddTimed(FindMinion(target.Owner, target.Uid), TimedKind.Tethered, 0, target.Owner);
                    break;
                case HeroPowerId.YaromirSword:
                    player.TemporaryHeroAttack++;
                    break;
                case HeroPowerId.YaromirShield:
                    GainArmor(owner, 2);
                    break;
                case HeroPowerId.VarginClaw:
                    player.TemporaryHeroAttack = 1;
                    Record(BattleStepKind.Buff, owner, target: Target.Hero(owner), amount: 1);
                    break;
                case HeroPowerId.VarginStealth:
                    FindMinion(owner, target.Uid).Stealth = true;
                    Record(BattleStepKind.Buff, owner, target: target);
                    break;
                case HeroPowerId.NecroIdol:
                    Summon(owner, _tokens["TKN-010"], taunt: true).HeroPowerToken = HeroPowerToken.Idol;
                    break;
                case HeroPowerId.NecroUndead:
                    var undead = Summon(owner, _tokens["TKN-011"], charge: true);
                    undead.HeroPowerToken = HeroPowerToken.Undead;
                    undead.ExpiresEndTurn = owner;
                    break;
            }
            if (status.Id == HeroPowerId.ForgeArmor)
                GainArmor(owner, 2);
            if (status.Id is HeroPowerId.WarlockStrike or HeroPowerId.WarlockDrain)
            {
                var done = target.IsHero ? DamageHero(target.Owner, 1) : DamageMinion(target.Owner, target.Uid, 1);
                if (done > 0 && status.Id == HeroPowerId.WarlockDrain)
                    HealHero(owner, 1);
            }
            Log(Who(owner) + " использует силу героя «" + status.Name + "» (" + status.Cost + " маны).", "hero-power", owner);
            return ActionResult.Success;
        }
    }
}
