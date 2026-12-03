using System;
using System.Collections.Generic;
using System.Globalization;

namespace MythicalWars.Engine.Cards
{
    // Deck building rules of the web (deck-model.js); reasons keep its texts and order word for word.
    public static class DeckRules
    {
        public const int DeckSize = 30;

        private const string Neutral = "Нейтральная";

        private const string Warning =
            "Фракционные ограничения и требования ключевых карт без структурированного поля в исходной таблице не проверяются.";

        // Belarusian alphabet of the collection sort; other characters go by code before the letters.
        private const string Alphabet = "абвгдеёжзійклмнопрстуўфхцчшыьэюя";

        private const int MissingCost = 100;

        // CLASSES of deck-model.js:9, in its order.
        public static IReadOnlyList<string> Classes { get; } = Array.AsReadOnly(new[]
        {
            "Воин", "Чернокнижник", "Некромант", "Чародей", "Ведун", "Заклинатель", "Разбойник", "Хранитель леса"
        });

        public static IComparer<CardDefinition> Order { get; } = new CollectionOrder();

        // deck-model.js:38 allowedForClass: the source class string of the card, trimmed.
        public static bool AllowedForClass(CardDefinition card, string classId)
        {
            if (card == null || string.IsNullOrEmpty(classId))
                return false;
            var cls = SourceClass(card).Trim();
            return cls == Neutral || cls == classId.Trim();
        }

        // deck-model.js:43 cardCopyLimit.
        public static int CopyLimit(CardDefinition card)
        {
            if (card == null || card.MaxCopies == 0)
                return 0;
            return card.Rarity == CardRarity.Legendary ? 1 : Math.Min(2, Math.Max(0, card.MaxCopies));
        }

        public static int Total(IReadOnlyList<DeckEntry> cards)
        {
            var total = 0;
            foreach (var entry in cards)
                total += Math.Max(0, entry.Count);
            return total;
        }

        public static DeckCheck Check(DeckDefinition deck, CardData data)
        {
            return Check(deck.ClassId, deck.Cards, data);
        }

        // deck-model.js:51-77 validateDeck. Not ported: fractional counts, unknown card types (CardType is an enum),
        // requiresCardId (no such field in the data) and local cards (none in Unity).
        public static DeckCheck Check(string classId, IReadOnlyList<DeckEntry> cards, CardData data)
        {
            var errors = new List<string>();
            if (classId == null || !Contains(Classes, classId))
                errors.Add("Выберите утверждённый класс героя.");
            var total = Total(cards);
            if (total != DeckSize)
                errors.Add("В колоде должно быть ровно 30 карт. Сейчас: " + Text(total) + ".");
            foreach (var entry in cards)
            {
                var id = entry.CardId;
                var qty = entry.Count;
                if (qty < 0)
                {
                    errors.Add("Некорректное количество: " + id);
                    continue;
                }
                if (qty == 0)
                    continue;
                if (id == null || !data.CardsById.TryGetValue(id, out var card))
                {
                    errors.Add("Карта " + id + " отсутствует в библиотеке.");
                    continue;
                }
                if (!AllowedForClass(card, classId))
                    errors.Add(card.Name + " (" + id + "): карта другого класса.");
                var max = CopyLimit(card);
                if (qty > max)
                    errors.Add(card.Name + ": " + Text(qty) + " шт., допустимо " + Text(max) + ".");
                if (card.Type == CardType.Creature && (card.Attack == null || card.Health == null))
                    errors.Add(card.Name + ": не заполнены атака или здоровье.");
                if (card.Type == CardType.Weapon && (card.Attack == null || card.Durability == null))
                    errors.Add(card.Name + ": не заполнены атака или прочность.");
                if (card.CostValue == null)
                    errors.Add(card.Name + ": отсутствует стоимость.");
            }
            return new DeckCheck(errors.Count == 0, total, errors.AsReadOnly(), Array.AsReadOnly(new[] { Warning }));
        }

        // deck-model.js:78-85 canAddCard; "" means the card can be added.
        public static string AddRefusal(string classId, IReadOnlyList<DeckEntry> cards, string cardId, CardData data)
        {
            if (cardId == null || !data.CardsById.TryGetValue(cardId, out var card))
                return "Карта не найдена.";
            if (!AllowedForClass(card, classId))
                return "Карта другого класса.";
            if (CountOf(cards, cardId) >= CopyLimit(card))
                return "Достигнут предел копий.";
            if (Total(cards) >= DeckSize)
                return "В колоде уже 30 карт.";
            return "";
        }

        // deckgame.js:506-511 addCard: +1 in place, or a new entry at the end.
        public static IReadOnlyList<DeckEntry> WithAdded(IReadOnlyList<DeckEntry> cards, string cardId)
        {
            var result = new List<DeckEntry>(cards);
            var index = IndexOf(result, cardId);
            if (index < 0)
                result.Add(new DeckEntry(cardId, 1));
            else
                result[index] = new DeckEntry(cardId, result[index].Count + 1);
            return result.AsReadOnly();
        }

        // deckgame.js:513-516 removeCard: −1 in place, the entry is dropped at zero; no entry or zero — unchanged.
        public static IReadOnlyList<DeckEntry> WithRemoved(IReadOnlyList<DeckEntry> cards, string cardId)
        {
            var result = new List<DeckEntry>(cards);
            var index = IndexOf(result, cardId);
            if (index < 0 || result[index].Count == 0)
                return result.AsReadOnly();
            var count = result[index].Count - 1;
            if (count == 0)
                result.RemoveAt(index);
            else
                result[index] = new DeckEntry(cardId, count);
            return result.AsReadOnly();
        }

        private static string SourceClass(CardDefinition card)
        {
            foreach (var field in card.Fields)
                if (field.Name == "classId")
                    return field.Text ?? "";
            return "";
        }

        private static int CountOf(IReadOnlyList<DeckEntry> cards, string cardId)
        {
            foreach (var entry in cards)
                if (entry.CardId == cardId)
                    return entry.Count;
            return 0;
        }

        private static int IndexOf(List<DeckEntry> cards, string cardId)
        {
            for (var i = 0; i < cards.Count; i++)
                if (cards[i].CardId == cardId)
                    return i;
            return -1;
        }

        private static bool Contains(IReadOnlyList<string> list, string value)
        {
            foreach (var item in list)
                if (item == value)
                    return true;
            return false;
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        // deckgame.js:446: cost (missing — 100), then name in the alphabet, case-insensitive; CardId ordinal breaks ties.
        private sealed class CollectionOrder : IComparer<CardDefinition>
        {
            public int Compare(CardDefinition a, CardDefinition b)
            {
                if (ReferenceEquals(a, b))
                    return 0;
                if (a == null)
                    return -1;
                if (b == null)
                    return 1;
                var byCost = (a.CostValue ?? MissingCost).CompareTo(b.CostValue ?? MissingCost);
                if (byCost != 0)
                    return byCost;
                var byName = CompareNames(a.Name ?? "", b.Name ?? "");
                return byName != 0 ? byName : string.CompareOrdinal(a.CardId, b.CardId);
            }

            private static int CompareNames(string a, string b)
            {
                var length = Math.Min(a.Length, b.Length);
                for (var i = 0; i < length; i++)
                {
                    var byChar = Key(a[i]).CompareTo(Key(b[i]));
                    if (byChar != 0)
                        return byChar;
                }
                return a.Length.CompareTo(b.Length);
            }

            // Non-letters keep their code below 0x10000; letters follow them in alphabet order.
            private static int Key(char c)
            {
                var lower = char.ToLowerInvariant(c);
                var letter = Alphabet.IndexOf(lower);
                return letter < 0 ? lower : 0x10000 + letter;
            }
        }
    }

    public sealed class DeckCheck
    {
        internal DeckCheck(bool ok, int total, IReadOnlyList<string> errors, IReadOnlyList<string> warnings)
        {
            Ok = ok;
            Total = total;
            Errors = errors;
            Warnings = warnings;
        }

        public bool Ok { get; }
        public int Total { get; }
        public IReadOnlyList<string> Errors { get; }
        public IReadOnlyList<string> Warnings { get; }
    }
}
