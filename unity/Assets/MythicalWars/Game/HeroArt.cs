using MythicalWars.Engine.Cards;
using MythicalWars.Engine.Battle;
using UnityEngine;

namespace MythicalWars.Game
{
    internal static class HeroArt
    {
        private static Sprite _shishPortrait, _shishBlade, _shishLasso;
        private static Sprite _yaromirPortrait;
        private static Sprite _yaromirDay;
        private static Sprite _yaromirNight;
        private static Sprite _triznaPortrait;
        internal const string TriznaHeroName = "Предводитель навцев";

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
            if (heroName == TriznaHeroName && heroClass == CardClass.Necromancer)
                return TriznaPortrait(art);
            if (heroName == "Шиш")
                return ResourceSprite("Shish/Portrait", ref _shishPortrait) ?? Portrait(art, heroClass, day);
            if (heroName == "Яромир")
                return YaromirSprite("Yaromir_portrait_v02", ref _yaromirPortrait);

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

        private static Sprite TriznaPortrait(BattleArt art)
        {
            var original = art.CardIllustration("NCR-014");
            if (original == null)
                return art.Portrait("NCR-014");
            if (_triznaPortrait != null && _triznaPortrait.texture == original.texture)
                return _triznaPortrait;
            // Top half of the full illustration: eyes and face stay readable in the small deck medallion.
            var source = original.rect;
            var size = Mathf.Round(Mathf.Min(source.width, source.height) * .49f);
            var x = source.xMin + Mathf.Round(source.width * .53f - size * .5f);
            var y = source.yMax - Mathf.Round(source.height * .135f) - size;
            _triznaPortrait = Sprite.Create(original.texture, new Rect(x, y, size, size),
                new Vector2(.5f, .5f), original.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            _triznaPortrait.name = "Trizna - leader of the Nawcy";
            _triznaPortrait.hideFlags = HideFlags.DontSave;
            return _triznaPortrait;
        }

        public static Sprite BattlePower(BattleArt art, HeroPowerId power, CardClass heroClass, bool day)
        {
            return power switch
            {
                HeroPowerId.Unavailable => null,
                HeroPowerId.ShishBlade => ResourceSprite("Shish/Blade", ref _shishBlade),
                HeroPowerId.ShishLasso => ResourceSprite("Shish/Lasso", ref _shishLasso),
                HeroPowerId.YaromirSword => YaromirSprite("Yaromir_power_day_v03", ref _yaromirDay),
                HeroPowerId.ForgeWeapon => art.Find("AbilityIcons/A-08"),
                HeroPowerId.YaromirShield => YaromirSprite("Yaromir_power_night_v01", ref _yaromirNight),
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

        private static Sprite YaromirSprite(string name, ref Sprite sprite) => ResourceSprite("Story/Yaromir/" + name, ref sprite);

        private static Sprite ResourceSprite(string name, ref Sprite sprite)
        {
            if (sprite != null)
                return sprite;

            var texture = Resources.Load<Texture2D>(name);
            if (texture != null)
            {
                sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
                sprite.name = name;
            }
            return sprite;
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
