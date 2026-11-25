namespace MythicalWars.Engine.Cards
{
    public sealed class HeroDefinition
    {
        internal HeroDefinition(string classId, CardClass heroClass, string id, string name, int health, int armor)
        {
            ClassId = classId;
            Class = heroClass;
            Id = id;
            Name = name;
            Health = health;
            Armor = armor;
        }

        public string ClassId { get; }
        public CardClass Class { get; }
        public string Id { get; }
        public string Name { get; }
        public int Health { get; }
        public int Armor { get; }
    }
}
