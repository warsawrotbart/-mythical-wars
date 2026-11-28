using System;
using System.Linq;
using NUnit.Framework;

namespace MythicalWars.Game.Tests
{
    public sealed class SoundCuesTests
    {
        internal static readonly Sfx[] AllSfx = (Sfx[])Enum.GetValues(typeof(Sfx));

        [Test]
        public void EverySoundHasAGroupOfTheBankAndSaneLevels()
        {
            var bank = SoundBankTests.LoadBank();
            foreach (var sfx in AllSfx)
            {
                var cue = SoundCues.Of(sfx);
                Assert.That(bank.Clips(cue.Group), Is.Not.Empty, sfx + ": " + cue.Group);
                Assert.That(cue.Volume, Is.InRange(0f, 1f), sfx.ToString());
                Assert.That(cue.Pitch, Is.InRange(.5f, 1.5f), sfx.ToString());
                Assert.That(cue.MinInterval, Is.GreaterThan(0f), sfx.ToString());
            }
        }

        [Test]
        public void ButtonsAndWindowsAreTheInterfaceChannel()
        {
            var ui = AllSfx.Where(sfx => SoundCues.Of(sfx).Channel == SoundChannel.Ui);

            Assert.That(ui, Is.EquivalentTo(new[] { Sfx.Hover, Sfx.Click, Sfx.Denied, Sfx.Open }));
        }

        [TestCase(0, "HitLight")]
        [TestCase(1, "HitLight")]
        [TestCase(2, "HitLight")]
        [TestCase(3, "HitHeavy")]
        [TestCase(5, "HitHeavy")]
        [TestCase(6, "HitCrushing")]
        [TestCase(20, "HitCrushing")]
        public void BlowFollowsTheStrongestDamage(int strongest, string expected)
        {
            Assert.That(SoundCues.Hit(strongest).ToString(), Is.EqualTo(expected));
        }

        [TestCase(100, 70)]
        [TestCase(70, 40)]
        [TestCase(40, 0)]
        [TestCase(0, 100)]
        [TestCase(55, 40)]
        public void VolumeGoesDownTheStepsAndWrapsAround(int volume, int expected)
        {
            Assert.That(SoundCues.NextVolume(volume), Is.EqualTo(expected));
        }

        [TestCase(100, "Звук: 100%")]
        [TestCase(70, "Звук: 70%")]
        [TestCase(40, "Звук: 40%")]
        [TestCase(0, "Звук: выкл")]
        public void VolumeLabel(int volume, string expected)
        {
            Assert.That(SoundCues.VolumeLabel(volume), Is.EqualTo(expected));
        }
    }
}
