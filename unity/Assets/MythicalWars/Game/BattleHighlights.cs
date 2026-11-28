using System.Collections.Generic;
using UnityEngine;

namespace MythicalWars.Game
{
    // What the player can do now and what is selected.
    internal sealed class BattleHighlights
    {
        public static readonly BattleHighlights None = new BattleHighlights();

        public readonly Dictionary<string, Color> Cards = new Dictionary<string, Color>();
        public readonly Dictionary<string, Color> Minions = new Dictionary<string, Color>();
        public readonly Color?[] Heroes = new Color?[2];

        public Color? Power { get; set; }
        public string RaisedCard { get; set; }
        public bool RaisedLow { get; set; }
        public bool CanAct { get; set; }
        public bool HasMoves { get; set; }

        public static Color? Of(Dictionary<string, Color> colors, string uid)
        {
            return colors.TryGetValue(uid, out var color) ? color : (Color?)null;
        }
    }
}
