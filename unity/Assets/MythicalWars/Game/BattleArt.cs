using System;
using System.Collections.Generic;
using UnityEngine;

namespace MythicalWars.Game
{
    // Sprites of Assets/MythicalWars/Art by "Folder/Name"; the list is rebuilt by Mythical Wars > Rebuild art.
    public sealed class BattleArt : ScriptableObject
    {
        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();

        private Dictionary<string, Sprite> _sprites;

        public Sprite this[string name] => Find(name) ?? throw new KeyNotFoundException("Нет арта " + name);

        public Sprite Find(string name)
        {
            if (_sprites == null)
            {
                _sprites = new Dictionary<string, Sprite>();
                foreach (var entry in _entries)
                    _sprites[entry.Name] = entry.Sprite;
            }
            return _sprites.TryGetValue(name, out var sprite) ? sprite : null;
        }

        public Sprite Face(string cardId)
        {
            return Find("Cards/" + cardId);
        }

        public Sprite Portrait(string cardId)
        {
            return Find("Portraits/" + cardId);
        }

        public void SetEntries(IEnumerable<KeyValuePair<string, Sprite>> sprites)
        {
            var entries = new List<Entry>();
            foreach (var pair in sprites)
                entries.Add(new Entry { Name = pair.Key, Sprite = pair.Value });
            _entries = entries.ToArray();
            _sprites = null;
        }

        [Serializable]
        private struct Entry
        {
            public string Name;
            public Sprite Sprite;
        }
    }
}
