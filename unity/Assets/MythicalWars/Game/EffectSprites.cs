using System;
using UnityEngine;

namespace MythicalWars.Game
{
    // Soft shapes of the effects, drawn once at run time. Points go from -1 to 1, the top is +1.
    internal static class EffectSprites
    {
        private static Sprite _dot;
        private static Sprite _ring;
        private static Sprite _rope;
        public static Sprite Rope => _rope != null ? _rope : _rope = Draw(256, 256, point =>
        {
            var radius = point.magnitude;
            var phase = Mathf.Atan2(point.y, point.x) * 54 + (radius - .88f) * 50;
            var twist = .72f + .28f * Mathf.Cos(phase);
            return Mathf.Clamp01((.046f - Mathf.Abs(radius - .88f)) * 150) * twist;
        });
        private static Sprite _line;
        private static Sprite _shade;
        private static Sprite _disc;
        private static Sprite _gravestone;
        private static Sprite _rim;
        private static Sprite _portraitRim;
        private static Sprite _venom;
        private static Sprite _blight;

        public static Sprite Venom => _venom != null ? _venom : _venom = Draw(256, 256, p =>
        {
            float angle = Mathf.Atan2(p.y, p.x);
            float d = p.magnitude - .885f - .013f * Mathf.Sin(13 * angle);
            float haze = Mathf.Clamp01(1 - Mathf.Abs(d) * 9);
            return haze * haze + .4f * Mathf.Clamp01(1 - Mathf.Abs(d) * 42);
        });

        public static Sprite Blight => _blight != null ? _blight : _blight = Draw(256, 256, p =>
        {
            float angle = Mathf.Atan2(p.y, p.x);
            float d = p.magnitude - .765f + .018f * Mathf.Sin(19 * angle + Mathf.Sin(7 * angle));
            float haze = Mathf.Clamp01(1 - Mathf.Abs(d) * 7);
            return haze * haze * (.85f + .25f * Mathf.Cos(17 * angle)) +
                .55f * Mathf.Clamp01(1 - Mathf.Abs(d) * 48);
        });
        private static Sprite _star;
        private static Sprite _streak;
        private static Sprite _smoke;
        private static Sprite _crescent;
        private static Sprite _arrowhead;
        private static Sprite _edge;
        private static Sprite _rune;
        private static Sprite[] _iceDebris;

        // JMO / Cartoon FX 3 Remaster: cfxr debris ice 2x2.
        // Split the original texture for the existing Canvas renderer; no third-party scripts or shader.
        internal static Sprite[] IceDebris => _iceDebris ??= LoadIceDebris();

        private static Sprite[] LoadIceDebris()
        {
            var atlas = Resources.Load<Texture2D>("IceHitDebris");
            if (atlas == null)
                return Array.Empty<Sprite>();
            var width = atlas.width / 2;
            var height = atlas.height / 2;
            var shards = new Sprite[4];
            for (var i = 0; i < shards.Length; i++)
            {
                var cell = new Rect(i % 2 * width, i / 2 * height, width, height);
                shards[i] = Sprite.Create(atlas, cell, Vector2.one / 2, 100, 0, SpriteMeshType.FullRect);
                shards[i].hideFlags = HideFlags.DontSave;
            }
            return shards;
        }

        public static Sprite Dot => _dot != null ? _dot : _dot = Round(64, distance => Mathf.Pow(1 - distance, 2));

        public static Sprite Ring => _ring != null ? _ring : _ring = Round(256, distance => Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(distance - .82f) / .16f), 2));

        // Opaque in the middle, clear at both ends.
        public static Sprite Line => _line != null ? _line : _line = Strip(share => Mathf.Pow(Mathf.Sin(Mathf.PI * share), .7f));

        // Opaque on the left, clear on the right.
        public static Sprite Shade => _shade != null ? _shade : _shade = Strip(share => Mathf.SmoothStep(1, 0, share));

        // A plate under a number.
        public static Sprite Disc => _disc != null ? _disc : _disc = Round(128, distance => Mathf.Clamp01((1 - distance) * 40));

        // Engraved gravestone for the battle HUD, drawn at icon scale.
        public static Sprite Gravestone => _gravestone != null ? _gravestone : _gravestone = Draw(64, 64, point =>
        {
            var x = Mathf.Abs(point.x);
            var y = point.y;
            var arch = new Vector2(point.x, Mathf.Max(0, y - .27f)).magnitude;
            var stone = Mathf.Min(.58f - arch, y + .62f);
            var foot = Mathf.Min(.76f - x, .13f - Mathf.Abs(y + .65f));
            var cut = Mathf.Max(Mathf.Min(.068f - x, .29f - Mathf.Abs(y - .08f)),
                Mathf.Min(.22f - x, .068f - Mathf.Abs(y - .17f)));
            return Mathf.Clamp01(Mathf.Min(Mathf.Max(stone, foot), -cut) * 28);
        });

        // The border of the plate, lit from above.
        public static Sprite Rim => _rim != null ? _rim : _rim = Draw(128, 128, point =>
            Mathf.Clamp01((.105f - Mathf.Abs(point.magnitude - .88f)) * 40) * Mathf.Lerp(.55f, 1, point.y * .5f + .5f));

        private static Material _paleStatusIcon;
        public static Material PaleStatusIcon => _paleStatusIcon != null ? _paleStatusIcon
            : _paleStatusIcon = new Material(Resources.Load<Shader>("PaleStatusIcon"));

        public static Sprite PortraitRim => _portraitRim != null ? _portraitRim : _portraitRim = Draw(256, 256, point =>
        {
            var radius = point.magnitude;
            var edge = Mathf.Clamp01((.010f - Mathf.Abs(radius - .955f)) * 240);
            var light = Mathf.Lerp(.55f, 1, point.y * .5f + .5f);
            return edge * light;
        });

        // A glint with four rays.
        public static Sprite Star => _star != null ? _star : _star = Draw(256, 256, point =>
        {
            var x = Mathf.Abs(point.x);
            var y = Mathf.Abs(point.y);
            var rays = Mathf.Max(Mathf.Exp(-y * 26) * Mathf.Pow(Mathf.Clamp01(1 - x), 2.4f), Mathf.Exp(-x * 26) * Mathf.Pow(Mathf.Clamp01(1 - y), 2.4f));
            return rays + Mathf.Pow(Mathf.Clamp01(1 - point.magnitude * 2.2f), 2);
        });

        // A stroke of light: bright along the middle, thin to both ends.
        public static Sprite Streak => _streak != null ? _streak : _streak = Draw(256, 48, point =>
            Mathf.Pow(Mathf.Clamp01(1 - point.x * point.x), 1.6f) * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(point.y)), 2.2f));

        public static Sprite Smoke => _smoke != null ? _smoke : _smoke = Draw(128, 128, point =>
        {
            var puffs = Mathf.PerlinNoise(point.x * 2.2f + 5.3f, point.y * 2.2f + 1.7f) * .65f + Mathf.PerlinNoise(point.x * 5 + 9, point.y * 5 + 4) * .35f;
            return Mathf.Pow(Mathf.Clamp01(1 - point.magnitude), 1.3f) * Mathf.Clamp01(puffs * 1.9f - .15f);
        });

        // The trace of a blade: an arc that is thick in the middle.
        public static Sprite Crescent => _crescent != null ? _crescent : _crescent = Draw(256, 256, point =>
        {
            var outer = Mathf.Clamp01((.98f - point.magnitude) * 18);
            var inner = Mathf.Clamp01(((point - new Vector2(0, -.3f)).magnitude - 1.04f) * 9);
            return outer * inner;
        });

        // Points to the right.
        public static Sprite Arrowhead => _arrowhead != null ? _arrowhead : _arrowhead = Draw(96, 96, point =>
            Mathf.Clamp01(((1 - point.x) * .46f - Mathf.Abs(point.y)) * 18) * Mathf.Clamp01((point.x + .96f) * 18));

        // Clear in the middle of the screen, opaque at its edges.
        public static Sprite Edge => _edge != null ? _edge : _edge = Draw(128, 72, point =>
            Mathf.SmoothStep(0, 1, Mathf.Clamp01((new Vector2(point.x * .96f, point.y * .9f).magnitude - .74f) / .6f)));

        // A circle of a spell: rings, marks and a six-pointed star.
        public static Sprite Rune => _rune != null ? _rune : _rune = Draw(384, 384, RuneAt);

        private static float RuneAt(Vector2 point)
        {
            var distance = point.magnitude;
            var angle = Mathf.Atan2(point.y, point.x);
            var nearest = Mathf.Min(Mathf.Abs(distance - .95f), Mathf.Abs(distance - .8f) * 1.6f, Mathf.Abs(distance - .44f) * 1.6f);
            // Marks between the outer rings.
            var mark = Mathf.Abs(Mathf.Repeat(angle / (Mathf.PI * 2) * 24, 1) - .5f) * distance * (Mathf.PI * 2) / 24;
            if (distance > .83f && distance < .92f)
                nearest = Mathf.Min(nearest, mark * 1.4f);
            for (var i = 0; i < 6; i++)
            {
                var from = Polar(.78f, 90 + i * 60);
                nearest = Mathf.Min(nearest, ToSegment(point, from, Polar(.78f, 90 + i * 60 + 120)) * 1.3f);
                nearest = Mathf.Min(nearest, Mathf.Abs((point - from).magnitude - .07f) * 1.3f);
            }
            return Mathf.Clamp01(1 - nearest / .012f) + .4f * Mathf.Exp(-nearest * 38) * Mathf.Clamp01((1 - distance) * 12);
        }

        private static Vector2 Polar(float radius, float degrees)
        {
            return new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad)) * radius;
        }

        private static float ToSegment(Vector2 point, Vector2 from, Vector2 to)
        {
            var along = to - from;
            return (point - from - along * Mathf.Clamp01(Vector2.Dot(point - from, along) / along.sqrMagnitude)).magnitude;
        }

        private static Sprite Strip(Func<float, float> opacity)
        {
            return Draw(256, 1, point => opacity(point.x * .5f + .5f));
        }

        // The shape answers the opacity for the distance from the center (1 is the edge).
        private static Sprite Round(int size, Func<float, float> shape)
        {
            return Draw(size, size, point => point.magnitude >= 1 ? 0 : shape(point.magnitude));
        }

        private static Sprite Draw(int width, int height, Func<Vector2, float> shape)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var point = new Vector2(width == 1 ? 0 : x / (width - 1f) * 2 - 1, height == 1 ? 0 : y / (height - 1f) * 2 - 1);
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(shape(point)) * 255));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect);
        }
    }
}
