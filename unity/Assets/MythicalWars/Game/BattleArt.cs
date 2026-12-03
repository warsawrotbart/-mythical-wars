using System;
using System.Collections.Generic;
using MythicalWars.Engine.Cards;
using UnityEngine;

namespace MythicalWars.Game
{
    // Sprites of Assets/MythicalWars/Art by "Folder/Name"; the list is rebuilt by Mythical Wars > Rebuild art.
    public sealed class BattleArt : ScriptableObject
    {
        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();

        private Dictionary<string, Sprite> _sprites;
        private readonly Dictionary<string, CardDefinition> _cards = new Dictionary<string, CardDefinition>();

        internal void BindCards(CardData data)
        {
            _cards.Clear();
            foreach (var card in data.Cards)
                _cards.Add(card.CardId, card);
            foreach (var token in data.Tokens)
                _cards.Add(token.CardId, token);
        }

        internal CardDefinition Card(string id)
            => id != null && _cards.TryGetValue(id, out var card) ? card : null;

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
            return Find("BoardIllustrations/" + cardId) ?? Find("Portraits/" + cardId);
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
