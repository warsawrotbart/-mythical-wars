using System;
using System.Collections.Generic;

namespace MythicalWars.Game
{
    internal struct VoiceState
    {
        public bool Busy;
        public string Group;
        public float Started;
    }

    // Keeps a mass blow or the fast pace from crackling: the same sound not too often, not too many of a kind at once.
    internal sealed class SoundThrottle
    {
        public const int SameGroupLimit = 3;

        private readonly float[] _last;

        public SoundThrottle()
        {
            _last = new float[Enum.GetValues(typeof(Sfx)).Length];
            for (var i = 0; i < _last.Length; i++)
                _last[i] = float.NegativeInfinity;
        }

        public bool Allow(Sfx sfx, float now)
        {
            if (now - _last[(int)sfx] < SoundCues.Of(sfx).MinInterval)
                return false;
            _last[(int)sfx] = now;
            return true;
        }

        // The voice for a new clip of the group: the oldest of its own when the group is full, else a free one, else the oldest.
        public static int Pick(IReadOnlyList<VoiceState> voices, string group)
        {
            int same = 0, oldestSame = -1, free = -1, oldest = -1;
            for (var i = 0; i < voices.Count; i++)
            {
                var voice = voices[i];
                if (!voice.Busy)
                {
                    if (free < 0)
                        free = i;
                    continue;
                }
                if (oldest < 0 || voice.Started < voices[oldest].Started)
                    oldest = i;
                if (voice.Group != group)
                    continue;
                same++;
                if (oldestSame < 0 || voice.Started < voices[oldestSame].Started)
                    oldestSame = i;
            }
            if (same >= SameGroupLimit)
                return oldestSame;
            return free >= 0 ? free : oldest;
        }
    }
}
