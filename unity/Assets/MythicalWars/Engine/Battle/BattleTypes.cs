using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Cards;

namespace MythicalWars.Engine.Battle
{
    public enum TargetKind
    {
        Hero,
        Minion
    }

    public sealed class Target
    {
        private Target(TargetKind kind, int owner, string uid)
        {
            Kind = kind;
            Owner = owner;
            Uid = uid;
        }

        public TargetKind Kind { get; }
        public int Owner { get; }
        public string Uid { get; }
        public bool IsHero => Kind == TargetKind.Hero;
        internal bool HasOwner => Owner == 0 || Owner == 1;

        public static Target Hero(int owner)
        {
            return new Target(TargetKind.Hero, owner, null);
        }

        public static Target Minion(int owner, string uid)
        {
            return new Target(TargetKind.Minion, owner, uid);
        }
    }

    public enum TargetMode
    {
        None,
        Any,
        AnyMinion,
        AnyHuman,
        OwnHuman,
        OwnMinion,
        OwnPeasant,
        EnemyMinion,
        EnemyWeak,
        EnemyAttackAtMostThree
    }

    public enum AbilitySupport
    {
        Unavailable,
        Partial,
        Complete
    }

    public sealed class BattleOptions
    {
        public uint? Seed { get; set; }
        public int? FirstPlayer { get; set; }
        public int? Hour { get; set; }
        public TimeMode TimeMode { get; set; }
        public string[] HeroProfiles { get; set; } = { BattleEngine.CampaignProfile, BattleEngine.CampaignProfile };
        public string[] HeroNames { get; set; } = { null, null };

        // Start options of a quest battle as deckgame.js builds them: the fixed hour, the "floor" time mode of the
        // battle screen, the quest hero profiles and the opponent name from its deck. Seed and first player stay random.
        public static BattleOptions ForQuest(QuestDefinition quest)
        {
            return new BattleOptions
            {
                Hour = quest.Hour,
                TimeMode = TimeMode.Floor,
                HeroProfiles = quest.HeroProfiles.ToArray(),
                HeroNames = new[] { null, quest.EnemyDeck.HeroName }
            };
        }
    }

    public sealed class ChoiceOption
    {
        internal ChoiceOption(string id, string cardId, string name, int cost, string detail)
        {
            Id = id;
            CardId = cardId;
            Name = name;
            Cost = cost;
            Detail = detail;
        }

        public string Id { get; }
        public string CardId { get; }
        public string Name { get; }
        public int Cost { get; }
        public string Detail { get; }
    }

    public sealed class ChoiceStep
    {
        internal ChoiceStep(string key, string title, IReadOnlyList<ChoiceOption> options, int min, int max, bool distinctCardIds)
        {
            Key = key;
            Title = title;
            Options = options;
            Min = min;
            Max = max;
            DistinctCardIds = distinctCardIds;
        }

        public string Key { get; }
        public string Title { get; }
        public IReadOnlyList<ChoiceOption> Options { get; }
        public int Min { get; }
        public int Max { get; }
        public bool DistinctCardIds { get; }
    }

    public sealed class ChoiceSpec
    {
        internal ChoiceSpec(string cardId, string title, IReadOnlyList<ChoiceStep> steps, string blockedReason)
        {
            CardId = cardId;
            Title = title;
            Steps = steps;
            BlockedReason = blockedReason;
        }

        public string CardId { get; }
        public string Title { get; }
        public IReadOnlyList<ChoiceStep> Steps { get; }
        public string BlockedReason { get; }
        public bool Blocked => BlockedReason != null;
    }

    public sealed class ActionResult
    {
        internal static readonly ActionResult Success = new ActionResult(true, null);

        private ActionResult(bool ok, string reason)
        {
            Ok = ok;
            Reason = reason;
        }

        public bool Ok { get; }
        public string Reason { get; }
        public bool RequiresTarget { get; private set; }
        public ChoiceSpec RequiredChoice { get; private set; }

        internal static ActionResult Fail(string reason, bool requiresTarget = false, ChoiceSpec choice = null)
        {
            return new ActionResult(false, reason) { RequiresTarget = requiresTarget, RequiredChoice = choice };
        }
    }

    public sealed class CardStatus
    {
        public bool Ok { get; internal set; }
        public string Reason { get; internal set; }
        public TargetMode TargetMode { get; internal set; }
        public int Cost { get; internal set; }
        public AbilitySupport Support { get; internal set; }
        public ChoiceSpec Choice { get; internal set; }
    }

    public enum HeroPowerId
    {
        Unavailable,
        WarriorRecruit,
        WarriorTorch,
        NecroIdol,
        NecroUndead,
        WarlockStrike,
        WarlockDrain,
        ForgeWeapon,
        ForgeArmor,
        VarginStealth,
        PeasantCall,
        AncestorCall,
        TrainingFormation,
        TrainingNightWatch,
        MeneskMillstone,
        MeneskNightHarvest,
        DragonEgg,
        VarginClaw,
        PakRecruit,
        PakBarricade,
        YaromirSword,
        YaromirShield,
        ShishBlade,
        ShishLasso
    }

    public sealed class HeroPowerStatus
    {
        public bool Ok { get; internal set; }
        public string Reason { get; internal set; }
        public HeroPowerId Id { get; internal set; }
        public string Name { get; internal set; }
        public int Cost { get; internal set; }
        public bool Targeted { get; internal set; }
        public bool Used { get; internal set; }
    }

    public enum BotActionKind
    {
        Play,
        Attack,
        HeroPower
    }

    public sealed class BotAction
    {
        internal BotAction(BotActionKind kind, string cardId, string attackerUid, Target target)
        {
            Kind = kind;
            CardId = cardId;
            AttackerUid = attackerUid;
            Target = target;
        }

        public BotActionKind Kind { get; }
        public string CardId { get; }
        public string AttackerUid { get; }
        public Target Target { get; }
    }
}
