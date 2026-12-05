using System;
using System.Collections.Generic;
using UnityEngine;

namespace MythicalWars.Game
{
    // Plays the sounds of the bank on a fixed set of voices; a missing bank or clip is silence, not an error.
    internal static class Sound
    {
        public const int BattleVoices = 10, UiVoices = 4;

        private static readonly int SfxCount = Enum.GetValues(typeof(Sfx)).Length;
        private static readonly int[] PlayedCounts = new int[SfxCount];
        private static readonly int[] ThrottledCounts = new int[SfxCount];

        private static SoundBank _bank;
        private static GameObject _root;
        private static AudioSource _music;
        private static SoundThrottle _throttle = new SoundThrottle();
        private static readonly AudioSource[][] Sources = new AudioSource[2][];
        private static readonly VoiceState[][] Voices = new VoiceState[2][];
        private static readonly Dictionary<string, int> LastVariant = new Dictionary<string, int>();

        // Once at the start: the voices live under the host for the whole game.
        public static void Use(SoundBank bank, Transform host)
        {
            if (_root != null)
            {
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(_root);
                else
                    UnityEngine.Object.DestroyImmediate(_root);
            }
            _bank = bank;
            _throttle = new SoundThrottle();
            LastVariant.Clear();
            _root = new GameObject("Sound");
            _root.transform.SetParent(host, false);
            _music = _root.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.ignoreListenerPause = true;
            Sources[(int)SoundChannel.Ui] = CreateVoices(SoundChannel.Ui, UiVoices);
            Sources[(int)SoundChannel.Battle] = CreateVoices(SoundChannel.Battle, BattleVoices);
        }

        public static void PlayMusic(bool battle, bool restart = false)
        {
            var track = Resources.Load<AudioClip>(battle ? "music_battle" : "music_menu");
            if (_music == null || (!restart && _music.clip == track && _music.isPlaying))
                return;
            _music.Stop();
            _music.clip = track;
            if (track != null)
                _music.Play();
        }

        public static void SetMusic(bool enabled, int volume)
        {
            if (_music == null)
                return;
            _music.mute = !enabled;
            _music.volume = volume / 100f;
        }

        public static bool Play(Sfx sfx)
        {
            var cue = SoundCues.Of(sfx);
            var sources = Sources[(int)cue.Channel];
            if (_bank == null || sources == null)
                return false;
            var clips = _bank.Clips(cue.Group);
            if (clips.Count == 0)
                return false;
            // A clip lost from the bank is silence, not a play.
            var clip = clips[Variant(cue.Group, clips.Count)];
            if (clip == null)
                return false;
            var now = Time.unscaledTime;
            if (!_throttle.Allow(sfx, now))
            {
                ThrottledCounts[(int)sfx]++;
                return false;
            }
            var voices = Voices[(int)cue.Channel];
            for (var i = 0; i < sources.Length; i++)
                voices[i].Busy = sources[i] != null && sources[i].isPlaying;
            var index = SoundThrottle.Pick(voices, cue.Group);
            var source = index >= 0 ? sources[index] : null;
            if (source == null)
                return false;
            source.Stop();
            source.clip = clip;
            source.volume = cue.Volume;
            source.pitch = cue.Channel == SoundChannel.Battle ? cue.Pitch * UnityEngine.Random.Range(.96f, 1.04f) : cue.Pitch;
            source.Play();
            voices[index] = new VoiceState { Busy = true, Group = cue.Group, Started = now };
            PlayedCounts[(int)sfx]++;
            return true;
        }

        public static void Stop(SoundChannel channel)
        {
            var sources = Sources[(int)channel];
            if (sources == null)
                return;
            for (var i = 0; i < sources.Length; i++)
            {
                if (sources[i] != null)
                    sources[i].Stop();
                Voices[(int)channel][i] = default;
            }
        }

        public static int Played(Sfx sfx)
        {
            return PlayedCounts[(int)sfx];
        }

        public static int Throttled(Sfx sfx)
        {
            return ThrottledCounts[(int)sfx];
        }

        public static void ResetCounts()
        {
            Array.Clear(PlayedCounts, 0, PlayedCounts.Length);
            Array.Clear(ThrottledCounts, 0, ThrottledCounts.Length);
        }

        private static AudioSource[] CreateVoices(SoundChannel channel, int count)
        {
            var sources = new AudioSource[count];
            for (var i = 0; i < count; i++)
            {
                var source = _root.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0;
                source.ignoreListenerPause = channel == SoundChannel.Ui;
                sources[i] = source;
            }
            Voices[(int)channel] = new VoiceState[count];
            return sources;
        }

        // Another variant than the last one of the group, when there is a choice.
        private static int Variant(string group, int count)
        {
            if (count == 1)
                return 0;
            int variant;
            if (LastVariant.TryGetValue(group, out var last))
            {
                variant = UnityEngine.Random.Range(0, count - 1);
                if (variant >= last)
                    variant++;
            }
            else
                variant = UnityEngine.Random.Range(0, count);
            LastVariant[group] = variant;
            return variant;
        }
    }
}
