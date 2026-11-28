using System;
using System.Collections.Generic;
using UnityEngine;

namespace MythicalWars.Game
{
    // Clips of Assets/MythicalWars/Sound by group ("Hit-2.ogg" is the second clip of "Hit"); rebuilt by Mythical Wars > Rebuild sound.
    public sealed class SoundBank : ScriptableObject
    {
        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();

        private Dictionary<string, AudioClip[]> _groups;

        public IEnumerable<string> Groups => Lookup().Keys;

        public IReadOnlyList<AudioClip> Clips(string group)
        {
            return group != null && Lookup().TryGetValue(group, out var clips) ? clips : Array.Empty<AudioClip>();
        }

        public void SetEntries(IEnumerable<KeyValuePair<string, AudioClip[]>> groups)
        {
            var entries = new List<Entry>();
            foreach (var pair in groups)
                entries.Add(new Entry { Name = pair.Key, Clips = pair.Value });
            _entries = entries.ToArray();
            _groups = null;
        }

        private Dictionary<string, AudioClip[]> Lookup()
        {
            if (_groups == null)
            {
                _groups = new Dictionary<string, AudioClip[]>();
                foreach (var entry in _entries)
                    _groups[entry.Name] = entry.Clips ?? Array.Empty<AudioClip>();
            }
            return _groups;
        }

        [Serializable]
        private struct Entry
        {
            public string Name;
            public AudioClip[] Clips;
        }
    }
}
