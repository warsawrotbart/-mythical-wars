using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace MythicalWars.Game
{
    // Soft shapes of the effects, drawn once at run time. Points go from -1 to 1, the top is +1.
    internal static class EffectSprites
    {
        private static Sprite _dot;
        private static Sprite _ring;
        private static Sprite _line;
        private static Sprite _shade;
        private static Sprite _disc;
        private static Sprite _star;
        private static Sprite _streak;
        private static Sprite _smoke;
        private static Sprite _crescent;
        private static Sprite _arrowhead;
        private static Sprite _edge;
        private static Sprite _rune;

        public static Sprite Dot => _dot != null ? _dot : _dot = Round(64, distance => Mathf.Pow(1 - distance, 2));

        public static Sprite Ring => _ring != null ? _ring : _ring = Round(256, distance => Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(distance - .82f) / .16f), 2));

        // Opaque in the middle, clear at both ends.
        public static Sprite Line => _line != null ? _line : _line = Strip(share => Mathf.Pow(Mathf.Sin(Mathf.PI * share), .7f));

        // Opaque on the left, clear on the right.
        public static Sprite Shade => _shade != null ? _shade : _shade = Strip(share => Mathf.SmoothStep(1, 0, share));

        // A round mask: the portrait of a creature drawn from its illustration.
        public static Sprite Disc => _disc != null ? _disc : _disc = Round(128, distance => Mathf.Clamp01((1 - distance) * 40));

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
            return Draw(width, height, point => new Color(1, 1, 1, shape(point)), Vector4.zero, TextureWrapMode.Clamp);
        }

        // RGB is the light, A the shape; the border slices the sprite.
        private static Sprite Draw(int width, int height, Func<Vector2, Color> paint, Vector4 border, TextureWrapMode wrap)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = wrap };
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var point = new Vector2(width == 1 ? 0 : x / (width - 1f) * 2 - 1, height == 1 ? 0 : y / (height - 1f) * 2 - 1);
                    pixels[y * width + x] = Pixel(paint(point));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect, border);
        }

        private static Color32 Pixel(Color color)
        {
            return new Color32((byte)(Mathf.Clamp01(color.r) * 255), (byte)(Mathf.Clamp01(color.g) * 255), (byte)(Mathf.Clamp01(color.b) * 255),
                (byte)(Mathf.Clamp01(color.a) * 255));
        }

        // ---- The shapes of the interface: one atlas, RGB is the light of the metal, A the shape; the colour comes from the Image.
        // Points are in pixels from the middle of a shape, the top is +y. Light falls from the top left.

        private const int AtlasSize = 512;
        private const int AtlasPadding = 2;
        private static readonly Vector3 LightFrom = new Vector3(-.4f, .7f, .6f).normalized;
        private static readonly Vector3 HalfWay = (LightFrom + Vector3.forward).normalized;

        private static Texture2D _atlas;
        private static Sprite[] _shapes;
        private static Sprite _grain;
        private static Sprite _rays;

        private readonly struct ShapeDraft
        {
            public readonly Vector2Int Size;
            public readonly Vector4 Border;
            public readonly Func<Vector2, Color> Paint;

            public ShapeDraft(int width, int height, Func<Vector2, Color> paint, int left = 0, int bottom = 0, int right = 0, int top = 0)
            {
                Size = new Vector2Int(width, height);
                Border = UiShapes.Border(width, height, left, bottom, right, top);
                Paint = paint;
            }
        }

        // In the order of the sprites below.
        private static readonly ShapeDraft[] Drafts =
        {
            new ShapeDraft(64, 64, BevelAt, 24, 24, 24, 24),
            new ShapeDraft(64, 64, InsetAt, 20, 20, 20, 20),
            new ShapeDraft(96, 96, ForgedAt, 32, 32, 32, 32),
            new ShapeDraft(48, 48, CornerAt),
            new ShapeDraft(24, 24, RivetAt),
            new ShapeDraft(32, 32, GemAt),
            new ShapeDraft(128, 128, MedallionFaceAt),
            new ShapeDraft(128, 128, MetalRingAt),
            new ShapeDraft(128, 64, RibbonAt, 48, 0, 48, 0),
            new ShapeDraft(128, 192, PennantAt, 24, 72, 24, 24),
            new ShapeDraft(64, 64, LockAt),
            new ShapeDraft(48, 48, HaloAt, 20, 20, 20, 20),
            new ShapeDraft(64, 64, ShadowAt, 28, 28, 28, 28)
        };

        // The facet of a plate: light along the top, shade along the bottom and inside the edge. Lies over the plate.
        public static Sprite Bevel => Shape(0);

        // A plate pressed in: dark, its top edge casts the shade inside.
        public static Sprite Inset => Shape(1);

        // A forged border: a rail along the edge, a groove and a hammered strip.
        public static Sprite Forged => Shape(2);

        // A forged corner piece of a window, for the top left corner.
        public static Sprite Corner => Shape(3);

        public static Sprite Rivet => Shape(4);

        // A cut stone, a rhombus.
        public static Sprite Gem => Shape(5);

        // A low dome under a number.
        public static Sprite MedallionFace => Shape(6);

        public static Sprite MetalRing => Shape(7);

        // A cloth band with cut ends, stretched along.
        public static Sprite Ribbon => Shape(8);

        // A hanging banner with a cut tail at the bottom.
        public static Sprite Pennant => Shape(9);

        public static Sprite Lock => Shape(10);

        // Light around a sign, sliced to its size: bright at the edge of the sign, gone a few pixels inside it,
        // so the painted name stays as it is, and fading out over the margin.
        public static Sprite Halo => Shape(11);

        // The soft shade under a window, sliced.
        public static Sprite Shadow => Shape(12);

        // Noise to tile over a plate.
        public static Sprite Grain
        {
            get
            {
                Warm();
                return _grain;
            }
        }

        // Twelve rays from the middle; only the result of a battle needs them.
        public static Sprite Rays => _rays != null ? _rays : _rays = Draw(256, 256, point =>
        {
            var distance = point.magnitude;
            var rays = Mathf.Pow(.5f + .5f * Mathf.Cos(Mathf.Atan2(point.y, point.x) * 12), 4);
            // The rays meet in the middle: there they melt into a glow.
            return Mathf.Lerp(.5f, rays, Mathf.Clamp01(distance / .15f)) * Mathf.Pow(Mathf.Clamp01(1 - distance), 1.5f);
        });

        public static void Warm()
        {
            // The sprites live as long as the atlas: a scene change or the end of play does not take them.
            if (_atlas != null && _shapes[0] != null && _grain != null)
                return;
            var sizes = new Vector2Int[Drafts.Length];
            for (var i = 0; i < Drafts.Length; i++)
                sizes[i] = Drafts[i].Size;
            var places = UiShapes.Pack(sizes, AtlasSize, AtlasPadding, out var used);
            if (used > AtlasSize)
                throw new InvalidOperationException($"The shapes take {used} rows of the atlas of {AtlasSize}.");

            var pixels = new Color32[AtlasSize * AtlasSize];
            // A shape spills its light into half the padding: the clear pixels at its edge keep its colour, without a dark seam.
            const int spill = AtlasPadding / 2;
            var rows = new List<Vector2Int>();
            for (var i = 0; i < Drafts.Length; i++)
                for (var y = places[i].yMin - spill; y < places[i].yMax + spill; y++)
                    rows.Add(new Vector2Int(i, y));
            // The painters are plain arithmetic; rows go to all cores to stay within the start of the game.
            Parallel.For(0, rows.Count, row =>
            {
                var i = rows[row].x;
                var y = rows[row].y;
                var place = places[i];
                var paint = Drafts[i].Paint;
                var half = new Vector2(place.width, place.height) / 2;
                for (var x = place.xMin - spill; x < place.xMax + spill; x++)
                    pixels[y * AtlasSize + x] = Pixel(paint(new Vector2(x - place.x + .5f, y - place.y + .5f) - half));
            });
            _atlas = new Texture2D(AtlasSize, AtlasSize, TextureFormat.RGBA32, false)
            {
                name = "Interface shapes",
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp
            };
            _atlas.SetPixels32(pixels);
            _atlas.Apply(false, true);
            _shapes = new Sprite[Drafts.Length];
            for (var i = 0; i < Drafts.Length; i++)
            {
                var place = places[i];
                _shapes[i] = Sprite.Create(_atlas, new Rect(place.x, place.y, place.width, place.height), Vector2.one / 2, 100, 0,
                    SpriteMeshType.FullRect, Drafts[i].Border);
                _shapes[i].hideFlags = HideFlags.DontSave;
            }

            _grain = Draw(64, 64, point =>
            {
                var noise = Mathf.Repeat(Mathf.Sin(point.x * 63 * 12.9898f + point.y * 63 * 78.233f) * 43758.5453f, 1);
                return new Color(noise, noise, noise, 1);
            }, Vector4.zero, TextureWrapMode.Repeat);
            _grain.hideFlags = HideFlags.DontSave;
        }

        private static Sprite Shape(int index)
        {
            Warm();
            return _shapes[index];
        }

        // Over a plate: lighter at the top and darker at the bottom, a lit top edge, a dark bottom edge and a shade inside the edge.
        private static Color BevelAt(Vector2 point)
        {
            var height = point.y / 32;
            var tone = height > 0 ? Gray(1, .1f * height) : Gray(0, .3f * -height);
            var inside = -BevelEdge(point);
            if (inside > 12)
                return tone;
            var outward = BoxOutward(point, new Vector2(32, 32), 4);
            var shade = .55f * Square(1 - Mathf.Clamp01(inside / 12));
            var low = .85f * Mathf.Clamp01(2.5f - inside) * Mathf.Clamp01(-outward.y);
            var lit = (.45f * Mathf.Clamp01(1.5f - inside) + .18f * Mathf.Clamp01(2.5f - inside) * Mathf.Clamp01(inside - .5f)) * Mathf.Clamp01(outward.y);
            return Cover(Over(Over(Over(tone, Gray(0, shade)), Gray(0, low)), Gray(1, lit)), inside);
        }

        private static float BevelEdge(Vector2 point)
        {
            return UiShapes.RoundedBox(point, new Vector2(32, 32), 4);
        }

        private static Color InsetAt(Vector2 point)
        {
            var inside = -BevelEdge(point);
            if (inside > 13)
                return Gray(0, .5f);
            var outward = BoxOutward(point, new Vector2(32, 32), 4);
            // The edge moved down: the top of the hollow casts the shade.
            var drop = -BevelEdge(point + new Vector2(0, 3));
            var shade = .7f * Square(1 - Mathf.Clamp01(drop / 9));
            var rim = .75f * Mathf.Clamp01(1.5f - inside) * (1 - Mathf.Clamp01(-outward.y));
            var lip = .3f * Mathf.Clamp01(1.5f - inside) * Mathf.Clamp01(-outward.y);
            return Cover(Over(Over(Over(Gray(0, .5f), Gray(0, shade)), Gray(0, rim)), Gray(1, lip)), inside);
        }

        // The band starts 3 px in: outside it lies its shade on the plate around.
        private const float ForgedRail = 5, ForgedGroove = 1, ForgedBand = 13, ForgedHalf = 45, ForgedCorner = 9;

        private static float ForgedEdge(Vector2 point)
        {
            return UiShapes.RoundedBox(point, Vector2.one * ForgedHalf, ForgedCorner);
        }

        private static Color ForgedAt(Vector2 point)
        {
            var inside = -ForgedEdge(point);
            if (inside > ForgedBand + 6)
                return Gray(0, 0);
            var outward = BoxOutward(point, Vector2.one * ForgedHalf, ForgedCorner);
            // The rail is round across with a bright ridge; the strip is flat with rounded edges.
            const float rail = ForgedRail / 2, strip = (ForgedRail + ForgedGroove + ForgedBand) / 2, half = (ForgedBand - ForgedRail - ForgedGroove) / 2;
            float light;
            if (inside < ForgedRail + ForgedGroove / 2)
                light = Metal(rail - Mathf.Abs(inside - rail), inside < rail ? outward : -outward, rail, Vector2.zero, 1.3f);
            else
            {
                // Hammer marks: the strip bends a little here and there.
                var dent = new Vector2(Mathf.PerlinNoise(point.x * .16f + 11, point.y * .16f + 3), Mathf.PerlinNoise(point.x * .16f + 5, point.y * .16f + 17))
                    - Vector2.one * .5f;
                light = Metal(half - Mathf.Abs(inside - strip), inside < strip ? outward : -outward, 1.8f, dent * .3f, .8f);
            }
            var band = Warm(light, Mathf.Clamp01(inside + .5f) * Mathf.Clamp01(ForgedBand + .5f - inside));
            if (inside > ForgedBand)
                // The strip lies on the plate: a short shade inside it.
                return Over(Gray(0, .55f * Square(1 - Mathf.Clamp01((inside - ForgedBand) / 6))), band);
            // Outside: the shade falls a little lower than the band.
            var below = UiShapes.RoundedBox(point + new Vector2(0, 1.2f), Vector2.one * ForgedHalf, ForgedCorner);
            return Over(Gray(0, .7f * Square(1 - Mathf.Clamp01(below / 3.2f))), band);
        }

        // A corner piece: (u, v) from the top left corner of the sprite, v goes down. Laid 9 px out of a window of 34 px,
        // the window edge is 13 px in: the boss stands over the corner, the arms lie along the border.
        private static readonly Func<Vector2, float> CornerFunc = point =>
        {
            var u = point.x + 24;
            var v = 24 - point.y;
            var boss = UiShapes.RoundedBox(new Vector2(u - 15, v - 15), new Vector2(11, 11), 4);
            return Mathf.Min(boss, Mathf.Min(Arm(u, v), Arm(v, u)));
        };

        // An arm along the border with a pointed leaf at its end.
        private static float Arm(float along, float across)
        {
            var bar = Mathf.Max(Mathf.Abs(across - 19) - 5, Mathf.Max(10 - along, along - 34));
            var leaf = (Mathf.Abs(along - 38) / 9 + Mathf.Abs(across - 19) / 7.5f - 1) * 5.6f;
            return Mathf.Min(bar, leaf);
        }

        private static Color CornerAt(Vector2 point)
        {
            var inside = -CornerFunc(point);
            var plate = Warm(Metal(CornerFunc, point, inside, 2.6f, 1.1f), Mathf.Clamp01(inside + .5f));
            // Its shade on the window, a little lower.
            var shade = Gray(0, .6f * Square(1 - Mathf.Clamp01(CornerFunc(point + new Vector2(-.8f, 1.6f)) / 2.5f)));
            return Over(Over(shade, plate), Dome(point - new Vector2(-9, 9), 5.5f));
        }

        private static Color RivetAt(Vector2 point)
        {
            const float radius = 8;
            var below = (point - new Vector2(.6f, -1.2f)).magnitude - radius;
            var shade = .7f * Square(1 - Mathf.Clamp01(below / 2.6f));
            return Over(Gray(0, shade), Dome(point, radius));
        }

        // A ball cap: lit at the top left, dark at its rim.
        private static Color Dome(Vector2 point, float radius)
        {
            var distance = point.magnitude;
            var share = Mathf.Min(distance / radius, 1);
            var normal = new Vector3(point.x / Mathf.Max(distance, radius) * share, point.y / Mathf.Max(distance, radius) * share,
                Mathf.Sqrt(1 - share * share * .92f)).normalized;
            var light = Lit(normal, 1.2f, 24) * Mathf.Lerp(.25f, 1, Mathf.Clamp01(radius - distance - .2f));
            return Warm(light, Mathf.Clamp01(radius + .5f - distance));
        }

        private static Color GemAt(Vector2 point)
        {
            const float size = 14.5f, table = 6;
            var taxi = Mathf.Abs(point.x) + Mathf.Abs(point.y);
            var distance = (taxi - size) * .7071f;
            // Four facets around a flat table; the ridges between them are a pixel soft.
            var side = new Vector3(Mathf.Clamp(point.x * 1.4f, -1, 1) * 1.1f, Mathf.Clamp(point.y * 1.4f, -1, 1) * 1.1f, 1).normalized;
            var normal = Vector3.Lerp(Vector3.forward, side, Mathf.Clamp01((taxi - table) * .7071f + .5f)).normalized;
            // Dark facets away from the light, a glint on the table.
            var light = Mathf.Pow(Lit(normal, 1.4f, 14), 1.6f) * Mathf.Lerp(.25f, 1, Mathf.Clamp01(-distance - .2f));
            light = Mathf.Max(light, Square(Mathf.Clamp01(1 - (point - new Vector2(-3, 3)).magnitude / 2.6f)));
            return Gray(light, Mathf.Clamp01(.5f - distance));
        }

        private static Color MedallionFaceAt(Vector2 point)
        {
            const float radius = 62;
            var distance = point.magnitude;
            var share = Mathf.Min(distance / radius, 1);
            var normal = new Vector3(point.x / radius * .55f, point.y / radius * .55f, Mathf.Sqrt(1 - Square(share * .55f))).normalized;
            var light = Lit(normal, .45f, 10) * Mathf.Lerp(.6f, 1, Mathf.Clamp01((radius - distance) / 8));
            return Gray(light, Mathf.Clamp01(radius + .5f - distance));
        }

        private static Color MetalRingAt(Vector2 point)
        {
            const float middle = 57.5f, half = 6;
            var distance = point.magnitude;
            if (distance < 45)
                return Gray(0, 0);
            var inside = half - Mathf.Abs(distance - middle);
            var outward = point / Mathf.Max(distance, .001f) * (distance > middle ? 1 : -1);
            var ring = Warm(Metal(inside, outward, half, Vector2.zero, 1.2f), Mathf.Clamp01(inside + .5f));
            // The ring lies on the face: a short shade inside it.
            var shade = .5f * Square(1 - Mathf.Clamp01((51.5f - distance) / 5));
            return Over(Gray(0, distance < 51.5f ? shade : 0), ring);
        }

        private static Color RibbonAt(Vector2 point)
        {
            const float cut = 18;
            var x = Mathf.Abs(point.x);
            var y = point.y / 32;
            var distance = (x - (64 - cut * (1 - Mathf.Abs(y)))) * .87f;
            // A band bent across: light at the top, shade at the bottom, a raised seam along both edges.
            var light = Lit(new Vector3(0, y * 1.1f, 1).normalized, .35f, 8);
            light += .2f * Bump((Mathf.Abs(point.y) - 25.5f) / 1.3f) - .22f * Bump((Mathf.Abs(point.y) - 23) / 1.3f);
            light *= Mathf.Lerp(.45f, 1, Mathf.Clamp01(32 - Mathf.Abs(point.y) - .2f));
            // Darker towards the ends; the ends fold back behind the band.
            light *= 1 - .25f * Square(Mathf.Clamp01((x - 20) / 26));
            light *= 1 - .55f * Bump((x - 45) / 2.4f);
            if (x > 46)
                light *= .7f;
            return Gray(light, Mathf.Clamp01(.5f - distance));
        }

        private static Color PennantAt(Vector2 point)
        {
            const float tail = 50, middle = 40;
            var x = Mathf.Abs(point.x);
            // The tail is cut in the stretched middle, so it keeps its shape at any width.
            var bottom = x < middle ? (-96 + tail * (1 - x / middle) - point.y) * .625f : -96 - point.y;
            var distance = Mathf.Max(x - 64, bottom);
            var inside = -distance;
            // Folds across, lit on their left; they meet the hems flat.
            var fold = .85f * Mathf.Sin(point.x * Mathf.PI / 20) * (x < middle ? 1 : 0);
            var light = Lit(new Vector3(fold, 0, 1).normalized, .3f, 8);
            // Darker to the sides; a raised hem along the sides and the tail.
            light *= 1 - .3f * Square(Mathf.Clamp01((x - 30) / 34));
            light += .24f * Bump((inside - 4) / 1.4f) - .22f * Bump((inside - 6.8f) / 1.4f);
            light *= Mathf.Lerp(.35f, 1, Mathf.Clamp01(inside - .3f));
            // The shade of the pole at the top.
            light *= 1 - .6f * Square(Mathf.Clamp01(1 - (96 - point.y) / 16));
            return Gray(light, Mathf.Clamp01(.5f - distance));
        }

        // Drawn for 26×30 on the screen: x is squeezed back from the square.
        private const float LockSqueeze = 26f / 30;
        private static readonly Func<Vector2, float> LockBodyFunc = point => UiShapes.RoundedBox(point - new Vector2(0, -11), new Vector2(25, 19.5f), 5);
        private static readonly Func<Vector2, float> LockShackleFunc = point => point.y >= 10
            ? Mathf.Abs((point - new Vector2(0, 10)).magnitude - 15) - 3.8f
            : Mathf.Max(Mathf.Abs(Mathf.Abs(point.x) - 15) - 3.8f, -12 - point.y);

        private static Color LockAt(Vector2 point)
        {
            var at = new Vector2(point.x * LockSqueeze, point.y);
            var body = -LockBodyFunc(at);
            if (body > .5f)
            {
                var keyhole = Mathf.Min((at - new Vector2(0, -6)).magnitude - 4.2f, UiShapes.RoundedBox(at - new Vector2(0, -14), new Vector2(1.8f, 6), .8f));
                return Warm(Metal(LockBodyFunc, at, body, 3, .9f) * Mathf.Lerp(1, .08f, Mathf.Clamp01(.5f - keyhole)), 1);
            }
            var shackleInside = -LockShackleFunc(at);
            var shackle = Warm(Metal(LockShackleFunc, at, shackleInside, 3.8f, 1.1f), Mathf.Clamp01(shackleInside + .5f));
            return Over(shackle, Warm(Metal(LockBodyFunc, at, body, 3, .9f), Mathf.Clamp01(body + .5f)));
        }

        // The light of the map signs: the same numbers as the map had before.
        private static Color HaloAt(Vector2 point)
        {
            const float margin = 8, half = 48 / 2f - margin, corner = 6, inside = 5;
            var distance = UiShapes.RoundedBox(point, Vector2.one * half, corner);
            var share = distance >= 0 ? 1 - distance / margin : 1 + distance / inside;
            return new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(share), 2));
        }

        private static Color ShadowAt(Vector2 point)
        {
            var distance = Mathf.Max(0, UiShapes.RoundedBox(point, new Vector2(4, 4), 0));
            return Gray(0, Mathf.Exp(-Square(distance / 11)));
        }

        // Raised metal: flat inside, rounded over `bevel` pixels to its edge, the outermost pixel dark. Inside is the distance in
        // from the edge; the slope of the edge is found only where the metal bends.
        private static float Metal(Func<Vector2, float> edge, Vector2 point, float inside, float bevel, float shine)
        {
            // Beyond a pixel out nothing of the colour shows.
            if (inside < -1.5f)
                return 0;
            return Metal(inside, inside < bevel ? Outward(edge, point) : Vector2.zero, bevel, Vector2.zero, shine);
        }

        private static float Metal(float inside, Vector2 outward, float bevel, Vector2 dent, float shine)
        {
            var share = Mathf.Clamp01(1 - inside / bevel);
            var tilt = outward * share + dent;
            var normal = new Vector3(tilt.x, tilt.y, Mathf.Sqrt(Mathf.Max(0, 1 - share * share)) + .05f).normalized;
            return Lit(normal, shine, 26) * Mathf.Lerp(.15f, 1, Mathf.Clamp01(inside - .2f));
        }

        private static float Lit(Vector3 normal, float shine, float sharpness)
        {
            var diffuse = Mathf.Max(0, Vector3.Dot(normal, LightFrom));
            var gloss = Mathf.Pow(Mathf.Max(0, Vector3.Dot(normal, HalfWay)), sharpness);
            return Mathf.Clamp01(.15f + diffuse + shine * gloss);
        }

        // The way out of a box of UiShapes.RoundedBox.
        private static Vector2 BoxOutward(Vector2 point, Vector2 half, float radius)
        {
            var q = new Vector2(Mathf.Abs(point.x), Mathf.Abs(point.y)) - half + Vector2.one * radius;
            var way = q.x > 0 && q.y > 0 ? q.normalized : q.x > q.y ? new Vector2(1, 0) : new Vector2(0, 1);
            return new Vector2(point.x < 0 ? -way.x : way.x, point.y < 0 ? -way.y : way.y);
        }

        private static Vector2 Outward(Func<Vector2, float> edge, Vector2 point)
        {
            const float step = .5f;
            var slope = new Vector2(edge(point + new Vector2(step, 0)) - edge(point - new Vector2(step, 0)),
                edge(point + new Vector2(0, step)) - edge(point - new Vector2(0, step)));
            return slope.sqrMagnitude > 1e-8f ? slope.normalized : Vector2.zero;
        }

        // The colour outside the edge stays; only the opacity fades over the outermost pixel.
        private static Color Cover(Color color, float inside)
        {
            return new Color(color.r, color.g, color.b, color.a * Mathf.Clamp01(inside + .5f));
        }

        // Metal light: the shade of bronze and gold goes warmer as it darkens.
        private static Color Warm(float light, float alpha)
        {
            light = Mathf.Clamp01(light);
            return new Color(light, Mathf.Pow(light, 1.12f), Mathf.Pow(light, 1.45f), alpha);
        }

        // A smooth bump: 1 at 0, gone at ±1.
        private static float Bump(float value)
        {
            return Square(Mathf.Max(0, 1 - value * value));
        }

        private static Color Gray(float light, float alpha)
        {
            return new Color(light, light, light, alpha);
        }

        // Straight alpha.
        private static Color Over(Color under, Color over)
        {
            var alpha = over.a + under.a * (1 - over.a);
            if (alpha <= 0)
                return new Color(over.r, over.g, over.b, 0);
            var rest = under.a * (1 - over.a);
            return new Color((over.r * over.a + under.r * rest) / alpha, (over.g * over.a + under.g * rest) / alpha,
                (over.b * over.a + under.b * rest) / alpha, alpha);
        }

        private static float Square(float value)
        {
            return value * value;
        }
    }
}
