using System;
using System.Collections.Generic;
using UnityEngine;

namespace MythicalWars.Game
{
    // Plain geometry of the drawn shapes of the interface: distances, borders of slicing, places in the atlas.
    internal static class UiShapes
    {
        // The distance from a point to the edge of a box with rounded corners around the origin: below 0 inside, 0 on the edge.
        public static float RoundedBox(Vector2 point, Vector2 half, float radius)
        {
            var q = new Vector2(Mathf.Abs(point.x), Mathf.Abs(point.y)) - half + Vector2.one * radius;
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - radius;
        }

        // The border of a sliced sprite in the order of Unity: left, bottom, right, top. A border of half the side or more
        // leaves nothing to stretch.
        public static Vector4 Border(int width, int height, int left, int bottom, int right, int top)
        {
            if (left < 0 || bottom < 0 || right < 0 || top < 0)
                throw new ArgumentOutOfRangeException(nameof(left), "A border is below zero.");
            if (left * 2 >= width || right * 2 >= width || bottom * 2 >= height || top * 2 >= height)
                throw new ArgumentException($"A border of {left},{bottom},{right},{top} does not fit {width}×{height}.");
            return new Vector4(left, bottom, right, top);
        }

        // Shelves from the bottom of the atlas, the tallest first. The rectangles answer the sizes in their order and keep
        // the padding from each other and from the edges.
        public static RectInt[] Pack(IReadOnlyList<Vector2Int> sizes, int atlasWidth, int padding, out int usedHeight)
        {
            var order = new int[sizes.Count];
            for (var i = 0; i < order.Length; i++)
            {
                if (sizes[i].x <= 0 || sizes[i].y <= 0 || sizes[i].x + padding * 2 > atlasWidth)
                    throw new ArgumentException($"A shape of {sizes[i].x}×{sizes[i].y} does not fit the atlas.");
                order[i] = i;
            }
            // Stable: equal heights keep their order.
            Array.Sort(order, (a, b) => sizes[a].y != sizes[b].y ? sizes[b].y.CompareTo(sizes[a].y) : a.CompareTo(b));

            var places = new RectInt[sizes.Count];
            int x = padding, y = padding, shelf = 0;
            foreach (var i in order)
            {
                var size = sizes[i];
                if (x + size.x + padding > atlasWidth)
                {
                    y += shelf + padding;
                    x = padding;
                    shelf = 0;
                }
                places[i] = new RectInt(x, y, size.x, size.y);
                x += size.x + padding;
                shelf = Mathf.Max(shelf, size.y);
            }
            usedHeight = y + shelf + padding;
            return places;
        }

        // A window big enough for the corner pieces and the rivets.
        public static bool Ornate(float width, float height)
        {
            return width >= 240 && height >= 160;
        }
    }
}
