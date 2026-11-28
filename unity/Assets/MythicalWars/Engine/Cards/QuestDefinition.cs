using System.Collections.Generic;

namespace MythicalWars.Engine.Cards
{
    // Fixed conditions of a quest battle, as in mw-q010-data.js and mw-q010-training.js.
    public sealed class QuestDefinition
    {
        internal QuestDefinition(string questId, int hour, int timerMs, string opponentProfile,
            IReadOnlyList<string> heroProfiles, DeckDefinition playerDeck, DeckDefinition enemyDeck, string enemyHeroName,
            string enemyClassId, CardClass enemyClass, int enemyHealth, int enemyArmor)
        {
            QuestId = questId;
            Hour = hour;
            TimerMs = timerMs;
            OpponentProfile = opponentProfile;
            HeroProfiles = heroProfiles;
            PlayerDeck = playerDeck;
            EnemyDeck = enemyDeck;
            EnemyHeroName = enemyHeroName;
            EnemyClassId = enemyClassId;
            EnemyClass = enemyClass;
            EnemyHealth = enemyHealth;
            EnemyArmor = enemyArmor;
        }

        public string QuestId { get; }
        public int Hour { get; }
        public int TimerMs { get; }
        public string OpponentProfile { get; }

        // [player, opponent].
        public IReadOnlyList<string> HeroProfiles { get; }
        public DeckDefinition PlayerDeck { get; }
        public DeckDefinition EnemyDeck { get; }
        public string EnemyHeroName { get; }
        public string EnemyClassId { get; }
        public CardClass EnemyClass { get; }
        public int EnemyHealth { get; }
        public int EnemyArmor { get; }
    }
}
