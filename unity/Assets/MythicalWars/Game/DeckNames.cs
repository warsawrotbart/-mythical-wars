using System;
using System.Collections.Generic;
using System.Linq;

namespace MythicalWars.Game
{
    // Decks of the player by name, as the web list sorts them: localeCompare(…, "ru") (deckgame.js:414).
    // Not CultureInfo: the culture of a build may be invariant.
    internal static class DeckNames
    {
        // Equal names keep the order they came in.
        public static List<T> Sorted<T>(IEnumerable<T> items, Func<T, string> name)
        {
            return items.Select((item, index) => (item, index)).OrderBy(pair => name(pair.item) ?? "", Order.Instance)
                .ThenBy(pair => pair.index).Select(pair => pair.item).ToList();
        }

        // First the letters, where ё is е and ў is у, and і stands between и and й; then ё and ў after е and у;
        // then lower case before upper case. Spaces and signs, then digits, go before the letters; Latin after Cyrillic.
        private sealed class Order : IComparer<string>
        {
            public static readonly Order Instance = new Order();

            private const string Cyrillic = "абвгдежзиійклмнопрстуфхцчшщъыьэюя";

            public int Compare(string a, string b)
            {
                var byLetters = Compare(a, b, Primary);
                if (byLetters != 0)
                    return byLetters;
                var byVariant = Compare(a, b, Variant);
                if (byVariant != 0)
                    return byVariant;
                var byCase = Compare(a, b, Case);
                return byCase != 0 ? byCase : string.CompareOrdinal(a, b);
            }

            private static int Compare(string a, string b, Func<char, int> key)
            {
                var length = Math.Min(a.Length, b.Length);
                for (var i = 0; i < length; i++)
                {
                    var byChar = key(a[i]).CompareTo(key(b[i]));
                    if (byChar != 0)
                        return byChar;
                }
                return a.Length.CompareTo(b.Length);
            }

            private static int Primary(char c)
            {
                var lower = char.ToLowerInvariant(c);
                if (lower == 'ё')
                    lower = 'е';
                else if (lower == 'ў')
                    lower = 'у';
                var letter = Cyrillic.IndexOf(lower);
                if (letter >= 0)
                    return 0x20000 + letter;
                if (lower >= 'a' && lower <= 'z')
                    return 0x30000 + lower;
                // Spaces and signs first, then digits.
                return char.IsDigit(lower) ? 0x10000 + lower : lower;
            }

            private static int Variant(char c)
            {
                var lower = char.ToLowerInvariant(c);
                return lower == 'ё' || lower == 'ў' ? 1 : 0;
            }

            private static int Case(char c)
            {
                return char.IsUpper(c) ? 1 : 0;
            }
        }
    }
}
