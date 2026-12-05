using MythicalWars.Engine.Cards;
using MythicalWars.Engine.Battle;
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
                case CardClass.ForestKeeper:
                    return art["HeroPortraits/Vargin"];
                default:
                    return art[day ? "Heroes/warrior_day" : "Heroes/warrior_night"];
            }
        }

        public static Sprite BattlePortrait(BattleArt art, string heroName, CardClass heroClass, bool day)
        {
            var key = heroName switch
            {
                "Пакацігарошак" => "HeroPortraits/H-06",
                "Іван-Дараган" => "HeroPortraits/H-01",
                "Кузьма-Каваль" => "HeroPortraits/H-02",
                "Азёрны Цмок" => "HeroPortraits/HERO-DRAGON",
                "Менеск" => "HeroPortraits/H-04",
                "Іван-Прастачок" => "HeroPortraits/H-03",
                "Варгін" => "HeroPortraits/Vargin",
                _ => null
            };
            return (key == null ? null : art.Find(key)) ?? Portrait(art, heroClass, day);
        }

        public static Sprite BattlePower(BattleArt art, HeroPowerId power, CardClass heroClass, bool day)
        {
            return power switch
            {
                HeroPowerId.Unavailable => null,
                HeroPowerId.ForgeWeapon => art.Find("AbilityIcons/A-08"),
                HeroPowerId.ForgeArmor => art.Find("AbilityIcons/A-09"),
                HeroPowerId.DragonEgg => art.Find("AbilityIcons/HP-DRAGON-EGG"),
                HeroPowerId.MeneskMillstone => art.Find("AbilityIcons/A-05"),
                HeroPowerId.MeneskNightHarvest => art.Find("AbilityIcons/A-12"),
                HeroPowerId.VarginStealth => art.Find("AbilityIcons/Vargin-day"),
                HeroPowerId.VarginClaw => art.Find("AbilityIcons/Vargin-night"),
                HeroPowerId.PakRecruit => art.Find("AbilityIcons/A-01"),
                HeroPowerId.PakBarricade => art.Find("AbilityIcons/A-02"),
                HeroPowerId.PeasantCall => art.Find("AbilityIcons/A-04"),
                HeroPowerId.AncestorCall => art.Find("AbilityIcons/A-11"),
                HeroPowerId.TrainingFormation => art.Find("AbilityIcons/A-03"),
                HeroPowerId.TrainingNightWatch => art.Find("AbilityIcons/A-10"),
                _ => Power(art, heroClass, day)
            };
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
