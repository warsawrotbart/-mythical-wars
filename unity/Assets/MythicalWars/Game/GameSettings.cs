using UnityEngine;

namespace MythicalWars.Game
{
    // Kept until the game is closed: where settings are saved is not decided yet.
    internal static class GameSettings
    {
        private const float FastScale = 1.8f;

        private static bool _fast;
        private static bool _paused;

        public static bool ReducedMotion { get; set; }

        public static bool Fast
        {
            get => _fast;
            set
            {
                _fast = value;
                Apply();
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

        // The pace and the pause are the scale of the game time; windows and buttons use the real time.
        private static void Apply()
        {
            Time.timeScale = _paused ? 0 : _fast ? FastScale : 1;
        }
    }
}
