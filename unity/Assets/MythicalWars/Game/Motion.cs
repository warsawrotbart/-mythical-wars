namespace MythicalWars.Game
{
    // Scaled seconds. Shared by the playback queue and the views.
    internal static class Motion
    {
        public static float AttackPrepare => BattleAnimationSettings.Current.attackPrepare;
        public static float AttackLunge => BattleAnimationSettings.Current.attackLunge;
        public static float AttackReturn => BattleAnimationSettings.Current.attackReturn;
        public static float Hit => BattleAnimationSettings.Current.hit;
        public static float Numbers => BattleAnimationSettings.Current.numbers;
        public static float Heal => BattleAnimationSettings.Current.heal;
        public static float Buff => BattleAnimationSettings.Current.buff;
        public static float Wave => BattleAnimationSettings.Current.wave;
        public static float Summon => BattleAnimationSettings.Current.summon;
        public static float Death => BattleAnimationSettings.Current.death;
        public static float DrawReveal => BattleAnimationSettings.Current.drawReveal;
        public static float DrawHold => BattleAnimationSettings.Current.drawHold;
        public static float DrawTravel => BattleAnimationSettings.Current.drawTravel;
        public static float PlayTravel => BattleAnimationSettings.Current.playTravel;
        public static float PlayHold => BattleAnimationSettings.Current.playHold;
        public static float OpponentReveal => BattleAnimationSettings.Current.opponentReveal;
        public const float Bolt = .3f;
        public const float TurnBanner = .85f;
        public const float HourStep = .52f;
        public const float Window = .35f;
        public const float Layout = .25f;
    }
}
