using NUnit.Framework;
using UnityEngine;

namespace MythicalWars.Game.Tests
{
    public sealed class EffectSpritesTests
    {
        private static Sprite[] Shapes()
        {
            return new[]
            {
                EffectSprites.Bevel, EffectSprites.Inset, EffectSprites.Forged, EffectSprites.Corner, EffectSprites.Rivet, EffectSprites.Gem,
                EffectSprites.MedallionFace, EffectSprites.MetalRing, EffectSprites.Ribbon, EffectSprites.Pennant, EffectSprites.Lock,
                EffectSprites.Halo, EffectSprites.Shadow
            };
        }

        [Test]
        public void ShapesShareOneAtlas()
        {
            var shapes = Shapes();
            var atlas = shapes[0].texture;

            Assert.That(atlas.width, Is.EqualTo(512));
            Assert.That(atlas.height, Is.EqualTo(512));
            Assert.That(atlas.mipmapCount, Is.EqualTo(1));
            Assert.That(atlas.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
            foreach (var shape in shapes)
                Assert.That(shape.texture, Is.SameAs(atlas), shape.name);
        }

        [Test]
        public void ShapesDoNotOverlap()
        {
            var shapes = Shapes();
            for (var i = 0; i < shapes.Length; i++)
                for (var j = i + 1; j < shapes.Length; j++)
                    Assert.That(shapes[i].rect.Overlaps(shapes[j].rect), Is.False, $"{i} and {j}");
        }

        [Test]
        public void BordersAreLessThanHalfTheShape()
        {
            foreach (var shape in Shapes())
            {
                var size = shape.rect.size;
                var border = shape.border;
                Assert.That(border.x * 2 < size.x && border.z * 2 < size.x && border.y * 2 < size.y && border.w * 2 < size.y, Is.True,
                    $"{border} of {size}");
            }
        }

        [Test]
        public void SlicedShapesKeepTheirBorders()
        {
            Assert.That(EffectSprites.Halo.rect.size, Is.EqualTo(new Vector2(48, 48)));
            Assert.That(EffectSprites.Halo.border, Is.EqualTo(Vector4.one * 20));
            Assert.That(EffectSprites.Ribbon.border, Is.EqualTo(new Vector4(48, 0, 48, 0)));
            Assert.That(EffectSprites.Pennant.border, Is.EqualTo(new Vector4(24, 72, 24, 24)));
        }

        [Test]
        public void GrainRepeats()
        {
            var grain = EffectSprites.Grain;

            Assert.That(grain.texture.wrapMode, Is.EqualTo(TextureWrapMode.Repeat));
            Assert.That(grain.texture.width, Is.EqualTo(64));
            Assert.That(grain.texture, Is.Not.SameAs(EffectSprites.Bevel.texture));
        }
    }
}
