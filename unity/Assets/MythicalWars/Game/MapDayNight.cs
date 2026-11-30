using UnityEngine;

namespace MythicalWars.Game
{
    // Day and night of the world map. The cycle is that of the living map prototype; the medallion jumps to the other side of it.
    internal sealed class MapDayNight
    {
        public const float CycleSeconds = 80;

        private const float DayEdge = .35f;
        private const float NightEdge = .85f;

        // Where each plateau of Cycle begins: .5 - .5 cos rises to NightEdge and falls back to DayEdge.
        private static readonly float NightStart = Mathf.Acos(1 - 2 * NightEdge) / (Mathf.PI * 2) * CycleSeconds;
        private static readonly float DayStart = CycleSeconds - Mathf.Acos(1 - 2 * DayEdge) / (Mathf.PI * 2) * CycleSeconds;

        private readonly bool _auto;
        private float _clock;
        private float _from;
        private float _blend;
        private bool _toNight;

        public MapDayNight(bool auto)
        {
            _auto = auto;
        }

        public float Night { get; private set; }

        public bool IsNight => Night >= .5f;

        public void Advance(float seconds)
        {
            if (!_auto)
                return;
            _clock = (_clock + seconds) % CycleSeconds;
            _blend = Mathf.Max(0, _blend - seconds);
            Refresh();
        }

        // With the cycle the change takes Motion.DayNightToggle and the cycle goes on from the start of the chosen side's plateau,
        // so the side holds as long as the cycle allows. A toggle during the change turns back from where the change is heading.
        public void Toggle()
        {
            var night = _blend > 0 ? _toNight : IsNight;
            if (!_auto)
            {
                Night = night ? 0 : 1;
                return;
            }
            _toNight = !night;
            _from = Night;
            _clock = night ? DayStart : NightStart;
            _blend = Motion.DayNightToggle;
            Refresh();
        }

        private void Refresh()
        {
            var cycle = Cycle(_clock);
            Night = _blend > 0 ? Mathf.Lerp(_from, cycle, Mathf.SmoothStep(0, 1, 1 - _blend / Motion.DayNightToggle)) : cycle;
        }

        // LivingMap.cs:122: day at 0, night at half the cycle, with a plateau on each side.
        private static float Cycle(float t)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(DayEdge, NightEdge, .5f - .5f * Mathf.Cos(t / CycleSeconds * Mathf.PI * 2)));
        }
    }
}
