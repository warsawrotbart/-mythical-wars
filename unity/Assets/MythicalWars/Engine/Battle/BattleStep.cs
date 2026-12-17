using System;
using System.Collections.Generic;
using MythicalWars.Engine.Cards;

namespace MythicalWars.Engine.Battle
{
    public enum BattleStepKind
    {
        CardPlayed,
        HeroPower,
        Attack,
        Damage,
        Heal,
        Buff,
        Summon,
        Death,
        Rebirth,
        Draw,
        Discard,
        Fatigue,
        Turn,
        Clock,
        TrapSet,
        TrapReveal
    }

    public enum DamageVisual { Default, Fire, Infection, Poison, Ice }

    // One event of an action as player 0 sees it: what happened and how the table looks right after it.
    public sealed class BattleStep
    {
        public BattleStepKind Kind { get; internal set; }
        public int Owner { get; internal set; }
        // A card or a creature. The bot's drawn and discarded cards have neither an id nor a uid.
        public string Uid { get; internal set; }
        public string CardId { get; internal set; }
        public Target Target { get; internal set; }
        public Target DeclaredTarget { get; internal set; }
        public DamageVisual DamageVisual { get; internal set; }
        public int Amount { get; internal set; }
        public CardSnapshot PlayedCard { get; internal set; }
        // Where a drawn or discarded card comes from; the name of a hero power.
        public string Source { get; internal set; }
        // Happens at the same moment as the step before it.
        public bool Together { get; internal set; }
        public IReadOnlyList<Target> Dead { get; internal set; } = Array.Empty<Target>();
        public BattleSnapshot After { get; internal set; }
    }

    // The table as player 0 sees it: no cards of the bot's hand and of the decks.
    public sealed class BattleSnapshot
    {
        public bool LakeMist { get; internal set; }
        public int Time { get; internal set; }
        public int Turn { get; internal set; }
        public BattlePhase Phase { get; internal set; }
        public IReadOnlyList<SideSnapshot> Sides { get; internal set; }
        public IReadOnlyList<string> Journal { get; internal set; }
    }

    public sealed class SideSnapshot
    {
        public CardClass Class { get; internal set; }
        public int Health { get; internal set; }
        public int Armor { get; internal set; }
        public int Mana { get; internal set; }
        public int MaxMana { get; internal set; }
        public int Deck { get; internal set; }
        public int TrapCount { get; internal set; }
        public IReadOnlyList<string> PublicRituals { get; internal set; } = Array.Empty<string>();
        public IReadOnlyList<string> OwnTraps { get; internal set; } = Array.Empty<string>();
        public int HandCount { get; internal set; }
        public int Graveyard { get; internal set; }
        public int Corpses { get; internal set; }
        public string HeroName { get; internal set; }
        public HeroPowerId PowerId { get; internal set; }
        public int PowerCost { get; internal set; }
        public bool HeroFrozen { get; internal set; }
        public bool HeroProtectedFromAttacks { get; internal set; }
        public bool PowerUsed { get; internal set; }
        public bool HeroAttacked { get; internal set; }
        public int PermanentHeroAttack { get; internal set; }
        public bool HeroImmune { get; internal set; }
        public int TemporaryHeroAttack { get; internal set; }
        // Null when the hero has no weapon.
        public string WeaponCardId { get; internal set; }
        public int WeaponAttack { get; internal set; }
        public int WeaponDurability { get; internal set; }
        public IReadOnlyList<CardSnapshot> Hand { get; internal set; }
        public IReadOnlyList<MinionSnapshot> Board { get; internal set; }
    }

    public sealed class CardSnapshot
    {
        public string Uid { get; internal set; }
        public string CardId { get; internal set; }
        public int Cost { get; internal set; }
        public int BaseCost { get; internal set; }
        public bool Burns => BurnTurnsLeft.HasValue;
        public int? BurnTurnsLeft { get; internal set; }
        public int SpellDamageBonus { get; internal set; }
    }

    public sealed class MinionSnapshot
    {
        public string Uid { get; internal set; }
        public string CardId { get; internal set; }
        // With auras, temporary effects and the time of day.
        public int Attack { get; internal set; }
        public int BaseAttack { get; internal set; }
        public int Health { get; internal set; }
        public int MaxHealth { get; internal set; }
        public int BaseHealth { get; internal set; }
        public TimeAffinity Affinity { get; internal set; }
        public bool Vulnerable { get; internal set; }
        public bool Taunt { get; internal set; }
        public bool Stealth { get; internal set; }
        public bool Legendary { get; internal set; }
        public bool Tethered { get; internal set; }
        public bool Frozen { get; internal set; }
        public bool EndOfTurn { get; internal set; }
        public bool CurseSource { get; internal set; }
        public bool Poison { get; internal set; }
        public bool Cursed { get; internal set; }
        public bool Infected { get; internal set; }
        public bool Reborn { get; internal set; }
        public bool Deathrattle { get; internal set; }
        public bool Lifesteal { get; internal set; }
    }
}
