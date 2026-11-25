using System.Collections.Generic;

namespace MythicalWars.Engine.Cards
{
    public sealed class DeckDefinition
    {
        internal DeckDefinition(string deckId, string name, string classId, CardClass deckClass, string source,
            IReadOnlyList<DeckEntry> cards)
        {
            DeckId = deckId;
            Name = name;
            ClassId = classId;
            Class = deckClass;
            Source = source;
            Cards = cards;
        }

        public string DeckId { get; }
        public string Name { get; }
        public string ClassId { get; }
        public CardClass Class { get; }
        public string Source { get; }
        public IReadOnlyList<DeckEntry> Cards { get; }
    }

    public readonly struct DeckEntry
    {
        internal DeckEntry(string cardId, int count)
        {
            CardId = cardId;
            Count = count;
        }

        public string CardId { get; }
        public int Count { get; }
    }
}
