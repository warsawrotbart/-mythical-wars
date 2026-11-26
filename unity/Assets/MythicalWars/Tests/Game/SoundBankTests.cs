using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;

namespace MythicalWars.Game.Tests
{
    public sealed class SoundBankTests
    {
        private const string BankPath = "Assets/MythicalWars/Sound/SoundBank.asset";
        private const long MemoryLimit = 4 * 1024 * 1024;

        internal static SoundBank LoadBank()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            Assert.That(bank, Is.Not.Null, BankPath);
            return bank;
        }

        [Test]
        public void BankHoldsTheGroupsOfTheTable()
        {
            var groups = SoundCuesTests.AllSfx.Select(sfx => SoundCues.Of(sfx).Group).Distinct();

            Assert.That(LoadBank().Groups, Is.EquivalentTo(groups));
        }

        [Test]
        public void MissingGroupIsEmpty()
        {
            Assert.That(LoadBank().Clips("Nothing"), Is.Empty);
        }

        [Test]
        public void ClipsAreShortMonoAndAudible()
        {
            var bank = LoadBank();
            long memory = 0;
            foreach (var group in bank.Groups)
            {
                foreach (var clip in bank.Clips(group))
                {
                    Assert.That(clip, Is.Not.Null, group);
                    Assert.That(clip.channels, Is.EqualTo(1), clip.name);
                    Assert.That(clip.length, Is.InRange(.005f, 2f), clip.name);
                    Assert.That(clip.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad), clip.name);
                    clip.LoadAudioData();
                    var samples = new float[clip.samples * clip.channels];
                    Assert.That(clip.GetData(samples, 0), Is.True, clip.name);
                    var peak = samples.Max(Math.Abs);
                    var rms = Math.Sqrt(samples.Average(sample => (double)sample * sample));
                    TestContext.WriteLine($"{clip.name}: peak {peak:0.000}, RMS {rms:0.000}, {clip.length:0.000} s");
                    Assert.That(peak, Is.InRange(.05f, 1f), clip.name);
                    memory += Profiler.GetRuntimeMemorySizeLong(clip);
                }
            }
            TestContext.WriteLine($"memory {memory} bytes");
            Assert.That(memory, Is.LessThanOrEqualTo(MemoryLimit));
        }
    }
}
