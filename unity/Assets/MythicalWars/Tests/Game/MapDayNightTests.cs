using NUnit.Framework;
using UnityEngine;

namespace MythicalWars.Game.Tests
{
    public sealed class MapDayNightTests
    {
        [Test]
        public void TheCycleStartsWithDayAndReachesNightAtItsMiddle()
        {
            var dayNight = new MapDayNight(true);

            Assert.That(dayNight.Night, Is.EqualTo(0).Within(.001f));
            Assert.That(dayNight.IsNight, Is.False);

            dayNight.Advance(40);

            Assert.That(dayNight.Night, Is.EqualTo(1).Within(.001f));
            Assert.That(dayNight.IsNight, Is.True);

            dayNight.Advance(40);

            Assert.That(dayNight.Night, Is.EqualTo(0).Within(.001f));
        }

        [Test]
        public void ToggleByDayTurnsToNightInItsTimeAndTheCycleGoesOn()
        {
            var dayNight = new MapDayNight(true);

            dayNight.Toggle();

            Assert.That(dayNight.Night, Is.EqualTo(0).Within(.001f));

            dayNight.Advance(Motion.DayNightToggle / 2);

            Assert.That(dayNight.Night, Is.GreaterThan(.1f).And.LessThan(.9f));

            dayNight.Advance(Motion.DayNightToggle / 2);

            Assert.That(dayNight.Night, Is.EqualTo(1).Within(.001f));
            Assert.That(dayNight.IsNight, Is.True);

            dayNight.Advance(MapDayNight.CycleSeconds / 2);

            Assert.That(dayNight.Night, Is.EqualTo(0).Within(.001f));
        }

        [Test]
        public void ToggleByNightTurnsToDay()
        {
            var dayNight = new MapDayNight(true);
            dayNight.Advance(40);

            dayNight.Toggle();
            dayNight.Advance(Motion.DayNightToggle);

            Assert.That(dayNight.Night, Is.EqualTo(0).Within(.001f));
            Assert.That(dayNight.IsNight, Is.False);
        }

        [Test]
        public void ADoubleToggleDuringTheChangeReturnsToDay()
        {
            var dayNight = new MapDayNight(true);

            dayNight.Toggle();
            dayNight.Advance(Motion.DayNightToggle * .7f);

            Assert.That(dayNight.IsNight, Is.True);

            dayNight.Toggle();
            dayNight.Advance(Motion.DayNightToggle);

            Assert.That(dayNight.Night, Is.EqualTo(0).Within(.001f));
            Assert.That(dayNight.IsNight, Is.False);
        }

        // The plateaus of the cycle: .5 - .5 cos stays at or above .85 for night and at or below .35 for day.
        [TestCase(true, .85f)]
        [TestCase(false, .35f)]
        public void TheChosenSideHoldsForItsWholePlateau(bool toNight, float edge)
        {
            var arc = Mathf.Acos(1 - 2 * edge) / Mathf.PI * MapDayNight.CycleSeconds;
            var plateau = toNight ? MapDayNight.CycleSeconds - arc : arc;
            var dayNight = new MapDayNight(true);
            if (!toNight)
            {
                dayNight.Advance(MapDayNight.CycleSeconds / 2);
            }

            dayNight.Toggle();
            dayNight.Advance(Motion.DayNightToggle);

            Assert.That(plateau, Is.GreaterThan(20));
            for (var held = Motion.DayNightToggle; held < plateau - .05f; held += .1f)
            {
                Assert.That(dayNight.Night, Is.EqualTo(toNight ? 1 : 0).Within(.001f), $"{held} s");
                dayNight.Advance(.1f);
            }
        }

        [Test]
        public void WithoutTheCycleToggleIsAtOnceAndTimeChangesNothing()
        {
            var dayNight = new MapDayNight(false);

            dayNight.Advance(40);

            Assert.That(dayNight.Night, Is.EqualTo(0));

            dayNight.Toggle();

            Assert.That(dayNight.Night, Is.EqualTo(1));

            dayNight.Advance(40);

            Assert.That(dayNight.Night, Is.EqualTo(1));

            dayNight.Toggle();

            Assert.That(dayNight.Night, Is.EqualTo(0));
        }
    }
}
