using MythicalWars.Engine.Saves;
using UnityEngine;

namespace MythicalWars.Game
{
    // The pace, the motion and the volume are kept in settings.json; the pause lives only while the game runs.
    internal static class GameSettings
    {
        internal static bool Cinematic { get; private set; }

        private static SaveStore _store;
        private static bool _fast;
        private static bool _reducedMotion;
        private static bool _paused;
        private static int _volume = 100;

        public static bool MusicEnabled { get; private set; } = true;
        public static int MusicVolume { get; private set; } = 65;

        public static void SetMusic(bool enabled, int volume)
        {
            MusicEnabled = enabled;
            MusicVolume = Mathf.Clamp(volume, 0, 100);
            Sound.SetMusic(MusicEnabled, MusicVolume);
            Save();
        }

        public static bool ReducedMotion
        {
            get => _reducedMotion;
            set
            {
                _reducedMotion = value;
                Save();
            }
        }

        public static bool Fast => _fast;

        public static void CyclePace()
        {
            var wasFast = _fast;
            _fast = !_fast && !Cinematic;
            Cinematic = wasFast;
            Apply();
            Save();
        }

        // Percent, one of SoundCues.VolumeSteps.
        public static int Volume
        {
            get => _volume;
            set
            {
                _volume = value;
                Apply();
                Save();
            }
        }

        public static bool Paused
        {
            get => _paused;
            set
            {
                _paused = value;
                Apply();
            }
        }

        // Once at the start, before the menu.
        public static void Load(SaveStore store)
        {
            _store = store;
            var settings = store.LoadSettings();
            _fast = settings.Fast;
            Cinematic = !_fast && settings.Cinematic;
            _reducedMotion = settings.ReducedMotion;
            _volume = settings.Volume;
            MusicEnabled = settings.MusicEnabled;
            MusicVolume = settings.MusicVolume;
            Sound.SetMusic(MusicEnabled, MusicVolume);
            _paused = false;
            Apply();
        }

        // A failed write keeps the choice for this session.
        private static void Save()
        {
            _store?.SaveSettings(new SettingsData { Fast = _fast, Cinematic = Cinematic, ReducedMotion = _reducedMotion, Volume = _volume,
                MusicEnabled = MusicEnabled, MusicVolume = MusicVolume });
        }

        // The pace and the pause are the scale of the game time; windows and buttons use the real time.
        // The pause holds the battle sounds where they are, the buttons ignore it.
        private static void Apply()
        {
            Time.timeScale = _paused ? 0 : _fast ? 1.5f : Cinematic ? .75f : 1f;
            AudioListener.pause = _paused;
            AudioListener.volume = _volume / 100f;
        }
    }
}
