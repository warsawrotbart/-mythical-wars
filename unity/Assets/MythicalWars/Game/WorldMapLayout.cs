using UnityEngine;

namespace MythicalWars.Game
{
    // The world map picture is fitted to the width of the stage: ×1.5 from the source pixels, with bands of 26.25 above and below.
    internal static class WorldMapLayout
    {
        public const float SourceWidth = 1280, SourceHeight = 685, Scale = 1.5f, Top = 26.25f;

        // The rectangles are measured on the source picture, the numbers are those of export_unity_world_map.py.
        public static readonly Rect Medallion = Source(27, 14, 131, 117);
        public static readonly Rect Portrait = Source(20, 570, 129, 671);
        public static readonly Rect Cards = Source(147, 596, 234, 664);
        public static readonly Rect Book = Source(239, 600, 345, 671);
        public static readonly Rect Panel = Source(377, 588, 857, 673);
        public static readonly Rect CampThumbnail = Source(409, 591, 529, 671);
        public static readonly Rect Calendar = Source(889, 597, 949, 670);
        public static readonly Rect Hourglass = Source(967, 600, 1009, 662);
        public static readonly Rect Help = Source(1188, 603, 1246, 661);

        private const int MaxWidth = 1920, MaxHeight = 1028;

        public static Rect ToStage(Rect source)
        {
            return new Rect(source.x * Scale, source.y * Scale + Top, source.width * Scale, source.height * Scale);
        }

        // The size of the map on the screen; a bigger texture than the stage at its own size would only cost.
        public static Vector2Int TextureSize(float canvasScale)
        {
            var scale = Mathf.Min(canvasScale, 1);
            var width = Mathf.RoundToInt(SourceWidth * Scale * scale);
            var height = Mathf.RoundToInt(SourceHeight * Scale * scale);
            return new Vector2Int(Mathf.Clamp(width, 1, MaxWidth), Mathf.Clamp(height, 1, MaxHeight));
        }

        private static Rect Source(float x0, float y0, float x1, float y1)
        {
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }
    }
}
