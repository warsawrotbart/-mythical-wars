using NUnit.Framework;

namespace MythicalWars.Game.Tests
{
    public sealed class BattleExitsTests
    {
        [Test]
        public void ABattleFromTheMenuLeadsToTheMenu()
        {
            Assert.That(BattleExits.PauseLabel(BattleExit.Menu), Is.EqualTo("Выйти в меню"));
            Assert.That(BattleExits.ResultLabel(BattleExit.Menu), Is.EqualTo("В меню"));
        }

        [Test]
        public void ABattleFromTheMapLeadsToTheMap()
        {
            Assert.That(BattleExits.PauseLabel(BattleExit.Map), Is.EqualTo("Выйти на карту"));
            Assert.That(BattleExits.ResultLabel(BattleExit.Map), Is.EqualTo("На карту"));
        }
    }
}
