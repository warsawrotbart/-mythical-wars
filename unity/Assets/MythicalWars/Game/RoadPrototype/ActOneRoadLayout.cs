using UnityEngine;

namespace MythicalWars.Game
{
    // One coordinate space. Corridor and spur rectangles are shared by navigation and the editor greybox.
    public static class ActOneRoadLayout
    {
        public static readonly RectInt[] Road =
        {
            new RectInt(29,8,7,3), new RectInt(34,8,4,8),
            new RectInt(35,13,18,3), new RectInt(51,13,4,7),
            new RectInt(53,17,19,3), new RectInt(69,16,12,6)
        };
        public static readonly RectInt CampPath = new RectInt(42,8,3,7);
        public static readonly RectInt Clearing = new RectInt(40,5,9,5);
        public static readonly Vector2Int Forest = new Vector2Int(38,14);
        public static readonly Vector2Int Camp = new Vector2Int(44,7);
        public static readonly Vector2Int Bandits = new Vector2Int(60,18);
        public static readonly Vector2Int Gate = new Vector2Int(72,18);
        public static readonly Vector2Int Street = new Vector2Int(78,18);

        public static bool Walkable(Vector2Int p)
        {
            foreach (var area in Road)
                if (area.Contains(p)) return true;
            return CampPath.Contains(p) || Clearing.Contains(p);
        }
    }
}
