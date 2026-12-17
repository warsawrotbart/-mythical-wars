using System.Collections.Generic;

namespace MythicalWars.Engine.Cards
{
    public sealed class DeckDefinition
    {
        internal DeckDefinition(string deckId, string name, string classId, CardClass deckClass, string source,
            IReadOnlyList<DeckEntry> cards, string heroName = null, string questId = null)
        {
            DeckId = deckId;
            Name = name;
            ClassId = classId;
            Class = deckClass;
            Source = source;
            Cards = cards;
            HeroName = heroName;
            QuestId = questId;
        }

        public DeckDefinition WithCards(IReadOnlyList<DeckEntry> cards) =>
            new DeckDefinition(DeckId, Name, ClassId, Class, Source, cards, HeroName, QuestId);

        public string DeckId { get; }
        public string Name { get; }
        public string ClassId { get; }
        public CardClass Class { get; }
        public string Source { get; }
        public IReadOnlyList<DeckEntry> Cards { get; }

        // Null when the deck has no such field in the data (only quest decks have them).
        public string HeroName { get; }
        public string QuestId { get; }
    }

    public readonly struct DeckEntry
    {
        public DeckEntry(string cardId, int count)
        {
            CardId = cardId;
            Count = count;
        }

        public string CardId { get; }
        public int Count { get; }
    }
}
