using System;
using System.Collections.Generic;
using MythicalWars.Engine.Cards;
using UnityEngine;

namespace MythicalWars.Game
{
    internal static class CardBacks
    {
        private const string Preference = "MythicalWars.CardBack";
        private static readonly string[] Names =
        {
            "Board/card_back", "Board/card_back_blue", "Board/card_back_green", "Board/card_back_red"
        };

        public static int Selected
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(Preference), 0, Names.Length - 1);
            set
            {
                PlayerPrefs.SetInt(Preference, value);
                PlayerPrefs.Save();
            }
        }

        public static Sprite Sprite(BattleArt art, int index) => art.Find(Names[index]) ?? art[Names[0]];

        public static Sprite ForOwner(BattleArt art, int owner) => Sprite(art, owner == 0 ? Selected : 0);

        private static readonly System.Random CosmeticRandom = new System.Random();
        private static Sprite _lastOpponent;

        internal static Sprite PickOpponent(BattleArt art)
        {
            var choices = new List<Sprite>(Names.Length);
            foreach (var name in Names)
            {
                var sprite = art.Find(name);
                if (sprite != null && !choices.Contains(sprite))
                    choices.Add(sprite);
            }
            if (choices.Count > 1)
                choices.Remove(_lastOpponent);
            if (choices.Count == 0)
                return Sprite(art, 0);
            _lastOpponent = choices[CosmeticRandom.Next(choices.Count)];
            return _lastOpponent;
        }
    }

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
            if (_sprites.TryGetValue(name, out var sprite))
                return sprite;
            // Q015 art is shipped with Shish so it does not depend on rebuilding the shared art asset.
            var shishCard = name.StartsWith("Illustrations/", StringComparison.Ordinal) ? name.Substring(14)
                : name.StartsWith("BoardIllustrations/", StringComparison.Ordinal) ? name.Substring(19) : null;
            if (shishCard != null && (shishCard.StartsWith("ROG-", StringComparison.Ordinal) || shishCard is "TKN-023" or "TKN-024"))
            {
                var texture = Resources.Load<Texture2D>("Shish/CardArt/" + shishCard);
                if (texture != null)
                {
                    sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
                    sprite.name = shishCard;
                    _sprites["Illustrations/" + shishCard] = sprite;
                    _sprites["BoardIllustrations/" + shishCard] = sprite;
                    return sprite;
                }
            }
            // Each lesson uses its father's illustration until its own art is available.
            if (name is "Illustrations/TKN-025" or "Illustrations/TKN-026" or "Illustrations/TKN-027"
                or "Illustrations/TKN-028" or "Illustrations/TKN-029" or "Illustrations/TKN-030" or "Illustrations/TKN-031")
                return Find("Illustrations/KNZ-060");
            return null;
        }

        // Full-resolution art for cards and previews only; battle portraits use their own sources.
        public Sprite CardIllustration(string cardId)
            => Find("CardIllustrations/" + cardId) ?? Find("Illustrations/" + cardId);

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
