using MythicalWars.Engine.Cards;
using UnityEngine;

namespace MythicalWars.Game
{
    internal static class HeroArt
    {
        public static Sprite Portrait(BattleArt art, CardClass heroClass, bool day)
        {
            switch (heroClass)
            {
                case CardClass.Warlock:
                    return art["Heroes/warlock"];
                case CardClass.Necromancer:
                    return art["Heroes/necromancer"];
                default:
                    return art[day ? "Heroes/warrior_day" : "Heroes/warrior_night"];
            }
        }

        public static Sprite Power(BattleArt art, CardClass heroClass, bool day)
        {
            switch (heroClass)
            {
                case CardClass.Warlock:
                    return art["Heroes/power_warlock"];
                case CardClass.Necromancer:
                    return art[day ? "Heroes/power_necromancer_day" : "Heroes/power_necromancer_night"];
                default:
                    return art[day ? "Heroes/power_warrior_day" : "Heroes/power_warrior_night"];
            }
        }
    }
}
