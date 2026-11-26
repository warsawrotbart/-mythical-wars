using NUnit.Framework;

namespace MythicalWars.Game.Tests
{
    public sealed class SoundThrottleTests
    {
        [Test]
        public void SameSoundWaitsForItsInterval()
        {
            var throttle = new SoundThrottle();
            var interval = SoundCues.Of(Sfx.Denied).MinInterval;

            Assert.That(throttle.Allow(Sfx.Denied, 10), Is.True);
            Assert.That(throttle.Allow(Sfx.Denied, 10 + interval * .5f), Is.False);
            Assert.That(throttle.Allow(Sfx.Denied, 10 + interval + .001f), Is.True);
        }

        [Test]
        public void RefusalDoesNotMoveTheInterval()
        {
            var throttle = new SoundThrottle();
            var interval = SoundCues.Of(Sfx.TurnMine).MinInterval;

            throttle.Allow(Sfx.TurnMine, 0);
            throttle.Allow(Sfx.TurnMine, interval * .9f);

            Assert.That(throttle.Allow(Sfx.TurnMine, interval + .001f), Is.True);
        }

        [Test]
        public void DifferentSoundsDoNotHinderEachOther()
        {
            var throttle = new SoundThrottle();

            Assert.That(throttle.Allow(Sfx.HitLight, 5), Is.True);
            Assert.That(throttle.Allow(Sfx.HitHeavy, 5), Is.True);
            Assert.That(throttle.Allow(Sfx.Death, 5), Is.True);
            Assert.That(throttle.Allow(Sfx.HitLight, 5), Is.False);
        }

        [Test]
        public void PickTakesAFreeVoice()
        {
            var voices = new[]
            {
                Busy("HitLight", 1),
                new VoiceState(),
                new VoiceState(),
            };

            Assert.That(SoundThrottle.Pick(voices, "HitLight"), Is.EqualTo(1));
        }

        [Test]
        public void PickReplacesTheOldestOfAFullGroup()
        {
            var voices = new[]
            {
                Busy("Death", 0),
                Busy("HitLight", 3),
                Busy("HitLight", 1),
                new VoiceState(),
                Busy("HitLight", 2),
            };

            Assert.That(SoundThrottle.Pick(voices, "HitLight"), Is.EqualTo(2));
        }

        [Test]
        public void PickReplacesTheOldestWhenAllAreBusy()
        {
            var voices = new[]
            {
                Busy("Death", 4),
                Busy("Summon", 2),
                Busy("HitLight", 3),
            };

            Assert.That(SoundThrottle.Pick(voices, "HitLight"), Is.EqualTo(1));
        }

        private static VoiceState Busy(string group, float started)
        {
            return new VoiceState { Busy = true, Group = group, Started = started };
        }
    }
}
