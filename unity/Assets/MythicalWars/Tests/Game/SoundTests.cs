using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace MythicalWars.Game.Tests
{
    public sealed class SoundTests
    {
        private GameObject _host;
        private SoundBank _bank;

        [SetUp]
        public void CreateVoices()
        {
            _host = new GameObject("SoundTestHost");
            _bank = ScriptableObject.CreateInstance<SoundBank>();
        }

        [TearDown]
        public void DeleteVoices()
        {
            Object.DestroyImmediate(_host);
            Object.DestroyImmediate(_bank);
            Sound.ResetCounts();
        }

        [Test]
        public void ALostClipIsSilenceAndNotCounted()
        {
            _bank.SetEntries(new[] { new KeyValuePair<string, AudioClip[]>("Click", new AudioClip[] { null }) });
            Sound.Use(_bank, _host.transform);
            Sound.ResetCounts();

            Assert.That(Sound.Play(Sfx.Click), Is.False);
            Assert.That(Sound.Played(Sfx.Click), Is.Zero);
            Assert.That(Sound.Throttled(Sfx.Click), Is.Zero);
        }

        [Test]
        public void AMissingGroupIsSilence()
        {
            Sound.Use(_bank, _host.transform);
            Sound.ResetCounts();

            Assert.That(Sound.Play(Sfx.Victory), Is.False);
            Assert.That(Sound.Played(Sfx.Victory), Is.Zero);
        }

        [Test]
        public void VoicesAreFlatAndQuiet()
        {
            Sound.Use(_bank, _host.transform);

            var sources = _host.GetComponentsInChildren<AudioSource>();
            Assert.That(sources, Has.Length.EqualTo(Sound.BattleVoices + Sound.UiVoices + 1));
            Assert.That(sources, Has.All.Matches<AudioSource>(source => !source.playOnAwake && source.spatialBlend == 0));
            Assert.That(sources, Has.Exactly(1).Matches<AudioSource>(source => source.loop));
            Assert.That(sources.Single(source => source.loop).ignoreListenerPause, Is.True);
            Assert.That(sources.Where(source => !source.loop), Has.Exactly(Sound.UiVoices).Matches<AudioSource>(source => source.ignoreListenerPause));
        }
    }
}
