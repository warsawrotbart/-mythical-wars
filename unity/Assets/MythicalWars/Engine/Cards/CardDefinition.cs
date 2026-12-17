using System.Collections.Generic;

namespace MythicalWars.Engine.Cards
{
    // Text and Number are both null when the source value is JSON null.
    public readonly struct CardField
    {
        internal CardField(string name, string text, int? number)
        {
            Name = name;
            Text = text;
            Number = number;
        }

        public string Name { get; }
        public string Text { get; }
        public int? Number { get; }
    }

    // Every property is derived from Fields: they keep the source strings, order and absence for replay checksums.
    public sealed class CardDefinition
    {
        internal CardDefinition(IReadOnlyList<CardField> fields)
        {
            Fields = fields;
            CardId = Find("cardId")?.Text;
            Name = Find("name")?.Text;
            Type = Required("cardType", CardVocabulary.Types);
            Class = Optional("classId", CardVocabulary.Classes);
            Rarity = Optional("rarityId", CardVocabulary.Rarities);
            CostType = Required("costType", CardVocabulary.CostTypes);
            CostValue = Find("costValue")?.Number;
            Attack = Find("attack")?.Number;
            Health = Find("health")?.Number;
            Durability = Find("durability")?.Number;
            TimeAffinity = Required("timeAffinityId", CardVocabulary.TimeAffinities);
            CreatureType = Required("creatureTypeId", CardVocabulary.CreatureTypes);
            Subtype = Required("subtype", CardVocabulary.Subtypes);
            Ability = Find("ability")?.Text;
            Keywords = Find("keywords")?.Text;
            School = Optional("schoolId", CardVocabulary.Schools);
            Form = Optional("spellForm", CardVocabulary.Forms);
            MaxCopies = Find("maxCopies")?.Number ?? throw new CardDataException($"{CardId}: maxCopies: field is missing");
            Status = Find("status")?.Text;
            Origin = Find("origin")?.Text;
        }

        public IReadOnlyList<CardField> Fields { get; }
        public string CardId { get; }
        public string Name { get; }
        public CardType Type { get; }
        public CardClass? Class { get; }
        public CardRarity? Rarity { get; }
        public CostType CostType { get; }
        public int? CostValue { get; }
        public int AdditionalCorpseCost => CardId == "NCR-025" ? 3 : 0;
        public int? Attack { get; }
        public int? Health { get; }
        public int? Durability { get; }
        public TimeAffinity TimeAffinity { get; }
        public CreatureType CreatureType { get; }
        public CardSubtype Subtype { get; }
        public string Ability { get; }
        public string Keywords { get; }
        public SpellSchool? School { get; }
        public SpellForm? Form { get; }
        public int MaxCopies { get; }
        public string Status { get; }
        public string Origin { get; }

        private CardField? Find(string name)
        {
            foreach (var field in Fields)
                if (field.Name == name)
                    return field;
            return null;
        }

        private T Required<T>(string name, IReadOnlyDictionary<string, T> table) where T : struct
        {
            return Optional(name, table) ?? throw new CardDataException($"{CardId}: {name}: field is missing");
        }

        private T? Optional<T>(string name, IReadOnlyDictionary<string, T> table) where T : struct
        {
            var field = Find(name);
            if (field == null)
                return null;
            if (table.TryGetValue(field.Value.Text, out var value))
                return value;
            throw new CardDataException($"{CardId}: {name}: unknown value \"{field.Value.Text}\"");
        }
    }
}
