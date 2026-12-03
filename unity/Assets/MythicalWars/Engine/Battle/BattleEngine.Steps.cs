using System;
using System.Collections.Generic;
using System.Linq;

namespace MythicalWars.Engine.Battle
{
    // Steps for the screen, as combatEvent of battle-engine.js: they never touch the state and the random numbers.
    public sealed partial class BattleEngine
    {
        private const int Viewer = 0;
        private const int JournalLines = 9;

        private readonly List<BattleStep> _steps = new List<BattleStep>();
        private bool _together;
        private bool _batchStarted;

        public bool RecordsSteps { get; set; }

        public IReadOnlyList<BattleStep> TakeSteps()
        {
            var steps = _steps.ToList();
            if (steps.Count > 0)
                steps[steps.Count - 1].After = Snapshot();
            _steps.Clear();
            return steps;
        }

        private void Record(BattleStepKind kind, int owner, string uid = null, string cardId = null, Target target = null, int amount = 0,
            string source = null, IReadOnlyList<Target> dead = null)
        {
            if (!RecordsSteps)
                return;
            _steps.Add(new BattleStep
            {
                Kind = kind,
                Owner = owner,
                Uid = uid,
                CardId = cardId,
                Target = target,
                Amount = amount,
                Source = source,
                Together = _together && _batchStarted,
                Dead = dead ?? Array.Empty<Target>(),
                After = Snapshot()
            });
            _batchStarted = true;
        }

        private void RecordHidden(BattleStepKind kind, int owner, string uid, string cardId, string source)
        {
            Record(kind, owner, owner == Viewer ? uid : null, owner == Viewer ? cardId : null, source: source);
        }

        // Steps of the action are shown at the same moment.
        private void Together(Action action)
        {
            if (_together)
            {
                action();
                return;
            }
            _together = true;
            _batchStarted = false;
            try
            {
                action();
            }
            finally
            {
                _together = false;
            }
        }

        public BattleSnapshot Snapshot()
        {
            return new BattleSnapshot
            {
                Time = _s.Time,
                Turn = _s.Turn,
                Phase = _s.Phase,
                Sides = new[] { SnapshotSide(0), SnapshotSide(1) },
                Journal = _s.LogList.Skip(Math.Max(0, _s.LogList.Count - JournalLines)).ToList()
            };
        }

        private SideSnapshot SnapshotSide(int owner)
        {
            var player = P(owner);
            var power = HeroPower(owner);
            return new SideSnapshot
            {
                Class = player.Class,
                Health = player.Health,
                Armor = player.Armor,
                Mana = player.Mana,
                MaxMana = player.MaxMana,
                Deck = player.DeckList.Count,
                HandCount = player.HandList.Count,
                Graveyard = player.GraveyardList.Count,
                Corpses = player.Corpses,
                HeroName = player.HeroName,
                PowerId = power.Id,
                PowerCost = power.Cost,
                PowerUsed = power.Used,
                HeroAttacked = player.HeroAttacked,
                TemporaryHeroAttack = player.TemporaryHeroAttack,
                WeaponCardId = player.Weapon?.CardId,
                WeaponAttack = player.Weapon?.Attack ?? 0,
                WeaponDurability = player.Weapon?.Durability ?? 0,
                Hand = owner == Viewer ? player.HandList.Select(card => SnapshotCard(owner, card)).ToList() : (IReadOnlyList<CardSnapshot>)Array.Empty<CardSnapshot>(),
                Board = player.BoardList.Select(SnapshotMinion).ToList()
            };
        }

        private int SpellPower(int owner) =>
            2 * P(owner).BoardList.Count(ally => ally.CardId == "NEU-022" && !ally.Silenced && ally.Health > 0);

        private CardSnapshot SnapshotCard(int owner, HandCard card)
        {
            return new CardSnapshot
            {
                Uid = card.Uid,
                CardId = card.CardId,
                Cost = CurrentCost(owner, card),
                BaseCost = _s.Card(card.CardId)?.CostValue ?? 0,
                Burns = card.BurnTurnsLeft != null,
                SpellDamageBonus = card.CardId is "NEU-023" or "CHR-038" or "KNZ-014" or "KNZ-038" or "CHR-001" or
                    "CHR-010" or "NCR-019" or "NCR-020" or "NCR-022" ? SpellPower(owner) : 0
            };
        }

        private MinionSnapshot SnapshotMinion(Minion minion)
        {
            var card = _s.Card(minion.CardId);
            return new MinionSnapshot
            {
                Uid = minion.Uid,
                CardId = minion.CardId,
                Attack = EffectiveAttack(minion),
                BaseAttack = card?.Attack ?? minion.Attack,
                Health = minion.Health,
                MaxHealth = minion.MaxHealth,
                BaseHealth = card?.Health ?? minion.MaxHealth,
                Affinity = minion.Affinity,
                Vulnerable = IncomingMultiplier(minion) > 1,
                Taunt = IsTaunting(minion),
                Stealth = minion.Stealth,
                Frozen = minion.Has(TimedKind.Frozen),
                Infected = minion.Infected,
                Reborn = minion.Reborn,
                Deathrattle = HasDeathrattle(minion),
                Lifesteal = HasLifesteal(minion)
            };
        }
    }
}
