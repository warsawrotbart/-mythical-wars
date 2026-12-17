using System.Collections.Generic;
using MythicalWars.Engine.Cards;

namespace MythicalWars.Engine.Battle
{
    public enum BattlePhase
    {
        Mulligan,
        Battle,
        Ended
    }

    public enum BattleWinner
    {
        None,
        Player,
        Opponent,
        Draw
    }

    public enum TimeMode
    {
        Off,
        Floor,
        Ceil
    }

    public enum TimedKind
    {
        Day,
        Night,
        Attack,
        Frozen,
        ZeroAttack,
        Tethered
    }

    public enum HeroPowerToken
    {
        None,
        Idol,
        Undead
    }

    public sealed class TimedEffect
    {
        internal TimedEffect(TimedKind kind, int amount, int untilOwner, int remaining)
        {
            Kind = kind;
            Amount = amount;
            UntilOwner = untilOwner;
            Remaining = remaining;
        }

        public TimedKind Kind { get; }
        public int Amount { get; }
        public int UntilOwner { get; }
        public int Remaining { get; internal set; }
        public string Source { get; internal set; }
    }

    public sealed class Minion
    {
        internal List<TimedEffect> TimedList = new List<TimedEffect>();
        internal List<(int Owner, Minion Minion)> Swallowed;

        public string Uid { get; internal set; }
        public string CardId { get; internal set; }
        public string Name { get; internal set; }
        public int Attack { get; internal set; }
        public int Health { get; internal set; }
        public int MaxHealth { get; internal set; }
        public TimeAffinity Affinity { get; internal set; }
        public CreatureType CreatureType { get; internal set; }
        public CardSubtype Subtype { get; internal set; }
        public bool Taunt { get; internal set; }
        public bool Charge { get; internal set; }
        public bool Stealth { get; internal set; }
        public bool Silenced { get; internal set; }
        public bool Reborn { get; internal set; }
        public bool Ready { get; internal set; }
        public bool Attacked { get; internal set; }
        public bool Infected { get; internal set; }
        public bool Cursed { get; internal set; }
        public bool NoDeathrattle { get; internal set; }
        public bool Unsupported { get; internal set; }
        public bool Token { get; internal set; }
        public bool SummonedWithCorpses { get; internal set; }
        public bool WasResurrected { get; internal set; }
        public int AuraHealth { get; internal set; }
        public int SummonedTurn { get; internal set; }
        public int HealTriggeredTurn { get; internal set; } = -1;
        public int? DamageTriggeredTurn { get; internal set; }
        public HeroPowerToken HeroPowerToken { get; internal set; }
        public int? ExpiresEndTurn { get; internal set; }
        public IReadOnlyList<TimedEffect> Timed => TimedList;

        public bool IsHuman => CreatureType == CreatureType.Human;
        public bool IsSpirit => CreatureType == CreatureType.Spirit;
        public bool IsUndead => CreatureType == CreatureType.Undead;
        public bool IsPeasant => IsHuman && Subtype == CardSubtype.Peasant;
        public bool IsDruzhina => Subtype == CardSubtype.Druzhina || Subtype == CardSubtype.Druzhynnik;
        public bool IsCat => Subtype == CardSubtype.Cat;
        public bool IsKasna => Subtype == CardSubtype.Kasna;

        public bool Has(TimedKind kind)
        {
            foreach (var effect in TimedList)
                if (effect.Kind == kind)
                    return true;
            return false;
        }
    }

    public sealed class HandCard
    {
        internal HandCard(string uid, string cardId, int costAdjustment = 0)
        {
            Uid = uid;
            CardId = cardId;
            CostAdjustment = costAdjustment;
        }

        public string Uid { get; }
        public string CardId { get; }
        public int CostAdjustment { get; internal set; }
        public int? BurnTurnsLeft { get; internal set; }
        public int BurnStartedAt { get; internal set; }
        public int? BlockedThroughTurn { get; internal set; }
        public bool WasResurrected { get; internal set; }
        public bool IsCoin => CardId == BattleEngine.CoinId;
    }

    public sealed class Weapon
    {
        internal Weapon(string cardId, string name, int attack, int durability)
        {
            CardId = cardId;
            Name = name;
            Attack = attack;
            Durability = durability;
        }

        public string CardId { get; }
        public string Name { get; }
        public int Attack { get; internal set; }
        public int Durability { get; internal set; }
        public int LastTriggerTurn { get; internal set; } = -1;
    }

    public sealed class GraveEntry
    {
        public bool SummonedWithCorpses { get; internal set; }
        public string Uid { get; internal set; }
        public string CardId { get; internal set; }
        public string Name { get; internal set; }
        public bool Token { get; internal set; }
        public int Turn { get; internal set; }
        public int Hour { get; internal set; }
        public int Attack { get; internal set; }
        public int Health { get; internal set; }
        public string DeathId { get; internal set; }
    }

    public sealed class GraveHistoryEntry
    {
        public string EventId { get; internal set; }
        public bool Removed { get; internal set; }
        public string DeathId { get; internal set; }
        public string CardId { get; internal set; }
        public string Uid { get; internal set; }
        public string Name { get; internal set; }
        public int Turn { get; internal set; }
        public int Hour { get; internal set; }
        public string Source { get; internal set; }
    }

    public sealed class CorpseEntry
    {
        public string EventId { get; internal set; }
        public int Turn { get; internal set; }
        public int Hour { get; internal set; }
        public int Amount { get; internal set; }
        public int Balance { get; internal set; }
        public string Source { get; internal set; }
    }

    public sealed class DiscardedCard
    {
        public string CardId { get; internal set; }
        public string Reason { get; internal set; }
        public string Source { get; internal set; }
    }

    public sealed class Ritual
    {
        public string CardId { get; internal set; }
        public int Owner { get; internal set; }
        public int Progress { get; internal set; }
        internal bool Done;
    }

    public enum ScheduledKind
    {
        RemoveHealth,
        SecondTurn
    }

    public sealed class ScheduledTask
    {
        public ScheduledKind Kind { get; internal set; }
        public string CardId { get; internal set; }
        public bool IsRitual { get; internal set; }
        public int Owner { get; internal set; }
        public string TargetUid { get; internal set; }
        public int Amount { get; internal set; }
        public int RemainingStarts { get; internal set; }
        internal bool Done;
    }

    public sealed class BattleEvent
    {
        public int Id { get; internal set; }
        public int Turn { get; internal set; }
        public int Hour { get; internal set; }
        public int? Actor { get; internal set; }
        public string Kind { get; internal set; }
        public string Message { get; internal set; }
        public string CardId { get; internal set; }
        public int? Amount { get; internal set; }
    }

    public sealed class PlayerState
    {
        internal List<string> DeckList = new List<string>();
        internal readonly List<string> SpellHistory = new List<string>();
        internal bool LakeMist { get; set; }
        internal readonly List<string> Traps = new List<string>();
        internal List<HandCard> HandList = new List<HandCard>();
        internal List<Minion> BoardList = new List<Minion>();
        internal readonly List<DiscardedCard> DiscardedList = new List<DiscardedCard>();
        internal readonly List<GraveEntry> GraveyardList = new List<GraveEntry>();
        internal readonly List<GraveHistoryEntry> GraveyardHistoryList = new List<GraveHistoryEntry>();
        internal readonly List<CorpseEntry> CorpseLedgerList = new List<CorpseEntry>();

        public string ClassId { get; internal set; }
        public CardClass Class { get; internal set; }
        public string DeckName { get; internal set; }
        public string HeroName { get; internal set; }
        public string HeroProfile { get; internal set; }
        public int Health { get; internal set; } = BattleEngine.MaxHeroHealth;
        public int Armor { get; internal set; }
        public bool HeroPowerUsed { get; internal set; }
        public bool HeroAttacked { get; internal set; }
        internal int PermanentHeroAttack { get; set; }
        internal bool HeroImmune { get; set; }
        internal int TemporaryHeroAttack { get; set; }
        internal bool ForestIgnoresTaunt { get; set; }
        internal int? FrozenThroughTurn { get; set; }
        internal bool HeroProtectedFromAttacks { get; set; }
        public Weapon Weapon { get; internal set; }
        public int MaxMana { get; internal set; }
        public int Mana { get; internal set; }
        public int Corpses { get; internal set; }
        public int Fatigue { get; internal set; }
        public int LastDamageTurn { get; internal set; } = -1;
        public int NextSpiritDiscount { get; internal set; }
        public int SpiritDiscountThisTurn { get; internal set; }
        public int NextSpellDiscount { get; internal set; }
        public int EnemySpellTax { get; internal set; }
        public int TurnAttackReduction { get; internal set; }
        internal bool Torchlight { get; set; }
        public int NextTurnAttackReduction { get; internal set; }

        public IReadOnlyList<string> Deck => DeckList;
        public IReadOnlyList<HandCard> Hand => HandList;
        public IReadOnlyList<Minion> Board => BoardList;
        public IReadOnlyList<DiscardedCard> Discarded => DiscardedList;
        public IReadOnlyList<GraveEntry> Graveyard => GraveyardList;
        public IReadOnlyList<GraveHistoryEntry> GraveyardHistory => GraveyardHistoryList;
        public IReadOnlyList<CorpseEntry> CorpseLedger => CorpseLedgerList;
    }

    public sealed class BattleState
    {
        internal readonly Dictionary<string, CardDefinition> CardTable = new Dictionary<string, CardDefinition>();
        internal readonly PlayerState[] PlayerList = new PlayerState[2];
        internal readonly List<string> LogList = new List<string>();
        internal readonly List<BattleEvent> EventList = new List<BattleEvent>();
        internal List<Ritual> RitualList = new List<Ritual>();
        internal List<ScheduledTask> ScheduledList = new List<ScheduledTask>();
        internal readonly Dictionary<string, List<string>> DiscoveryOffers = new Dictionary<string, List<string>>();

        public int Serial { get; internal set; }
        public int GraveSerial { get; internal set; }
        public int EventSerial { get; internal set; }
        public int Turn { get; internal set; }
        public int FirstPlayer { get; internal set; }
        public int Time { get; internal set; }
        public TimeMode TimeMode { get; internal set; }
        public BattlePhase Phase { get; internal set; }
        public BattleWinner Winner { get; internal set; }
        public int Turns { get; internal set; }
        public uint RandomState { get; internal set; }

        public IReadOnlyList<PlayerState> Players => PlayerList;
        public IReadOnlyDictionary<string, CardDefinition> Cards => CardTable;
        public IReadOnlyList<string> Logs => LogList;
        public IReadOnlyList<BattleEvent> Events => EventList;
        public IReadOnlyList<Ritual> Rituals => RitualList;
        public IReadOnlyList<ScheduledTask> Scheduled => ScheduledList;

        internal CardDefinition Card(string cardId)
        {
            return cardId != null && CardTable.TryGetValue(cardId, out var card) ? card : null;
        }
    }
}
