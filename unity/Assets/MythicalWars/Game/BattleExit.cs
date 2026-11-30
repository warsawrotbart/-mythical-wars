namespace MythicalWars.Game
{
    // Where a battle leads when it is left: a battle started on the world map goes back to it.
    internal enum BattleExit
    {
        Menu,
        Map,
    }

    internal static class BattleExits
    {
        public static string PauseLabel(BattleExit exit)
        {
            return exit == BattleExit.Map ? "Выйти на карту" : "Выйти в меню";
        }

        public static string ResultLabel(BattleExit exit)
        {
            return exit == BattleExit.Map ? "На карту" : "В меню";
        }
    }
}
