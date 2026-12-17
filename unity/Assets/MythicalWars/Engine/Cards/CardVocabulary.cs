using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace MythicalWars.Engine.Cards
{
    public enum CardType
    {
        Creature,
        Spell,
        Weapon
    }

    public enum CardClass
    {
        Warrior,
        Warlock,
        Necromancer,
        Neutral,
        ForestKeeper,
        Sorcerer,
        Rogue
    }

    public enum CardRarity
    {
        Common,
        Standard,
        Rare,
        Epic,
        Legendary
    }

    public enum CostType
    {
        Mana,
        Corpses
    }

    public enum TimeAffinity
    {
        None,
        Day,
        Night,
        DayAndNight
    }

    public enum CreatureType
    {
        None,
        Human,
        Spirit,
        Undead,
        Myartsvyak,
        Beast,
        Dragon,
        Nechysts,
        Nyachystsik,
        Mermaid,
        Construct
    }

    public enum CardSubtype
    {
        None,
        Druzhina,
        Druzhynnik,
        Guard,
        Zlydzen,
        Nachnitsa,
        Mara,
        Monster,
        Vupyr,
        Collector,
        Khapun,
        Ghost,
        Bird,
        Shapeshifter,
        Element,
        Peasant,
        Cat,
        Beast,
        Kasna,
        Shadow,
        Wolf, Bear, Plant, Bandit
    }

    public enum SpellSchool
    {
        None,
        Dash,
        Order,
        Life,
        Water,
        Fire,
        Darkness,
        Nature,
        Light
    }

    public enum SpellForm
    {
        None,
        Ritual,
        Summon,
        Trap
    }

    // The only place where source strings of the card library turn into values of the engine.
    internal static class CardVocabulary
    {
        internal static readonly IReadOnlyDictionary<string, CardType> Types = Table(
            ("creature", CardType.Creature),
            ("spell", CardType.Spell),
            ("weapon", CardType.Weapon));

        internal static readonly IReadOnlyDictionary<string, CardClass> Classes = Table(
            ("Воин", CardClass.Warrior),
            ("Чернокнижник", CardClass.Warlock),
            ("Некромант", CardClass.Necromancer),
            ("Нейтральная", CardClass.Neutral),
            ("Хранитель леса", CardClass.ForestKeeper),
            ("Чародей", CardClass.Sorcerer),
            ("Разбойник", CardClass.Rogue));

        internal static readonly IReadOnlyDictionary<string, CardRarity> Rarities = Table(
            ("common", CardRarity.Common),
            ("standard", CardRarity.Standard),
            ("rare", CardRarity.Rare),
            ("epic", CardRarity.Epic),
            ("legendary", CardRarity.Legendary));

        internal static readonly IReadOnlyDictionary<string, CostType> CostTypes = Table(
            ("mana", CostType.Mana),
            ("corpses", CostType.Corpses));

        internal static readonly IReadOnlyDictionary<string, TimeAffinity> TimeAffinities = Table(
            ("", TimeAffinity.None),
            ("Дзень", TimeAffinity.Day),
            ("Ноч", TimeAffinity.Night),
            ("Дзень і Ноч", TimeAffinity.DayAndNight));

        internal static readonly IReadOnlyDictionary<string, CreatureType> CreatureTypes = Table(
            ("", CreatureType.None),
            ("Чалавек", CreatureType.Human),
            ("Дух", CreatureType.Spirit),
            ("Нежыць", CreatureType.Undead),
            ("Мярцвяк", CreatureType.Myartsvyak),
            ("Звер", CreatureType.Beast),
            ("Дракон", CreatureType.Dragon),
            ("Нечысць", CreatureType.Nechysts),
            ("Нячысьцік", CreatureType.Nyachystsik),
            ("Русалка", CreatureType.Mermaid),
            ("Конструкт", CreatureType.Construct));

        internal static readonly IReadOnlyDictionary<string, CardSubtype> Subtypes = Table(
            ("", CardSubtype.None),
            ("Дружына", CardSubtype.Druzhina),
            ("Дружыннік", CardSubtype.Druzhynnik),
            ("Ахоўнік", CardSubtype.Guard),
            ("Злыдзень", CardSubtype.Zlydzen),
            ("Начніца", CardSubtype.Nachnitsa),
            ("Мара", CardSubtype.Mara),
            ("Пачвара", CardSubtype.Monster),
            ("Вупыр", CardSubtype.Vupyr),
            ("Збіральнік", CardSubtype.Collector),
            ("Хапун", CardSubtype.Khapun),
            ("Прывід", CardSubtype.Ghost),
            ("Птушка", CardSubtype.Bird),
            ("Абаротні", CardSubtype.Shapeshifter),
            ("Стыхія", CardSubtype.Element),
            ("Селянін", CardSubtype.Peasant),
            ("Кот", CardSubtype.Cat),
            ("Звер", CardSubtype.Beast),
            ("Касны", CardSubtype.Kasna),
            ("Цень", CardSubtype.Shadow),
            ("Воўк", CardSubtype.Wolf), ("Мядзведзь", CardSubtype.Bear), ("Расліна", CardSubtype.Plant),
            ("Разбойнік", CardSubtype.Bandit));

        internal static readonly IReadOnlyDictionary<string, SpellSchool> Schools = Table(
            ("", SpellSchool.None),
            ("—", SpellSchool.Dash),
            ("Парадак", SpellSchool.Order),
            ("Жыццё", SpellSchool.Life),
            ("Вада", SpellSchool.Water),
            ("Агонь", SpellSchool.Fire),
            ("Цемра", SpellSchool.Darkness),
            ("Прырода", SpellSchool.Nature),
            ("Свет", SpellSchool.Light));

        internal static readonly IReadOnlyDictionary<string, SpellForm> Forms = Table(
            ("", SpellForm.None),
            ("Ритуал", SpellForm.Ritual),
            ("Призыв", SpellForm.Summon),
            ("Ловушка", SpellForm.Trap));

        private static IReadOnlyDictionary<string, T> Table<T>(params (string Source, T Target)[] entries)
        {
            var table = new Dictionary<string, T>(StringComparer.Ordinal);
            foreach (var (source, target) in entries)
                table.Add(source, target);
            return new ReadOnlyDictionary<string, T>(table);
        }
    }
}
