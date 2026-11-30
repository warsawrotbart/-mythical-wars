namespace MythicalWars.Game
{
    // Seconds. The base is battle-motion-config.js of the web version.
    internal static class Motion
    {
        public const float AttackPrepare = .12f;
        public const float AttackLunge = .14f;
        public const float AttackReturn = .24f;
        public const float Hit = .38f;
        public const float Numbers = .9f;
        public const float Heal = .4f;
        public const float Buff = .34f;
        public const float Wave = .12f;
        public const float Summon = .34f;
        public const float Death = .45f;
        public const float DrawReveal = .42f;
        public const float DrawHold = .18f;
        public const float DrawTravel = .24f;
        public const float PlayTravel = .32f;
        public const float PlayHold = .25f;
        public const float OpponentReveal = .85f;
        public const float Bolt = .3f;
        public const float TurnBanner = .85f;
        public const float HourStep = .52f;
        public const float BotPause = .3f;
        public const float Window = .35f;
        public const float Layout = .25f;

        // The world map, not in the web version.
        public const float DayNightToggle = 1.5f;
        public const float MapPulse = 1.6f;

        // The interface, not in the web version. Unscaled time: the pace of the battle and the pause do not change it.
        public const float Hover = .16f;
        public const float Press = .08f;
        public const float Release = .12f;
        public const float Spark = .45f;
        public const float Lift = .2f;
        public const float Seal = .5f;
        public const float Unfurl = .7f;
        // The sheen of the titles passes in 55–85 % of the period.
        public const float SheenPeriod = 5.5f;
        public const float RaysTurn = 60;
    }
}
