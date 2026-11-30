using NUnit.Framework;

namespace MythicalWars.Game.Tests
{
    public sealed class UiRulesTests
    {
        [TestCase(0, 0f)]
        [TestCase(15, .5f)]
        [TestCase(30, 1f)]
        [TestCase(34, 1f)]
        public void FillShareIsTheFilledPartOfTheDeck(int total, float share)
        {
            Assert.That(DeckEditor.FillShare(total, 30), Is.EqualTo(share).Within(.0001f));
        }
    }
}
