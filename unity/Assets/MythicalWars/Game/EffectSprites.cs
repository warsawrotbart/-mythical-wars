using System;
using UnityEngine;

namespace MythicalWars.Game
{
    // Soft shapes of the effects, drawn once at run time.
    internal static class EffectSprites
    {
        private static Sprite _dot;
        private static Sprite _ring;
        private static Sprite _line;
        private static Sprite _shade;

        public static Sprite Dot => _dot != null ? _dot : _dot = Draw(64, distance => Mathf.Pow(1 - distance, 2));

        public static Sprite Ring => _ring != null ? _ring : _ring = Draw(256, distance => Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(distance - .82f) / .16f), 2));

        // Opaque in the middle, clear at both ends.
        public static Sprite Line => _line != null ? _line : _line = Strip(share => Mathf.Pow(Mathf.Sin(Mathf.PI * share), .7f));

        // Opaque on the left, clear on the right.
        public static Sprite Shade => _shade != null ? _shade : _shade = Strip(share => Mathf.SmoothStep(1, 0, share));

        private static Sprite Strip(Func<float, float> opacity)
        {
            const int size = 256;
            var texture = new Texture2D(size, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            for (var x = 0; x < size; x++)
                texture.SetPixel(x, 0, new Color(1, 1, 1, opacity(x / (size - 1f))));
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, 1), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect);
        }

        // The shape answers the opacity for the distance from the center (1 is the edge).
        private static Sprite Draw(int size, Func<float, float> shape)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
            var pixels = new Color32[size * size];
            var half = (size - 1) / 2f;
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var point = new Vector2(x - half, y - half) / half;
                    var alpha = point.magnitude >= 1 ? 0 : Mathf.Clamp01(shape(point.magnitude));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect);
        }
    }
}
