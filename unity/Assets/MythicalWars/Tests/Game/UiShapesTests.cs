using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MythicalWars.Game.Tests
{
    public sealed class UiShapesTests
    {
        private static readonly Vector2 Half = new Vector2(30, 20);

        [Test]
        public void RoundedBoxIsBelowZeroInside()
        {
            Assert.That(UiShapes.RoundedBox(Vector2.zero, Half, 6), Is.EqualTo(-20).Within(.001f));
            Assert.That(UiShapes.RoundedBox(new Vector2(25, -15), Half, 6), Is.LessThan(0));
        }

        [Test]
        public void RoundedBoxIsZeroOnTheEdge()
        {
            Assert.That(UiShapes.RoundedBox(new Vector2(30, 0), Half, 6), Is.EqualTo(0).Within(.001f));
            Assert.That(UiShapes.RoundedBox(new Vector2(-10, -20), Half, 6), Is.EqualTo(0).Within(.001f));
            // The middle of a rounded corner.
            var corner = new Vector2(24, 14) + new Vector2(1, 1).normalized * 6;
            Assert.That(UiShapes.RoundedBox(corner, Half, 6), Is.EqualTo(0).Within(.001f));
        }

        [Test]
        public void RoundedBoxIsAboveZeroOutside()
        {
            Assert.That(UiShapes.RoundedBox(new Vector2(35, 0), Half, 6), Is.EqualTo(5).Within(.001f));
            // The sharp corner of the box lies outside the rounded one.
            Assert.That(UiShapes.RoundedBox(new Vector2(30, 20), Half, 6), Is.GreaterThan(0));
        }

        [Test]
        public void BorderIsInTheOrderOfUnity()
        {
            Assert.That(UiShapes.Border(128, 192, 24, 72, 24, 24), Is.EqualTo(new Vector4(24, 72, 24, 24)));
            Assert.That(UiShapes.Border(48, 48, 0, 0, 0, 0), Is.EqualTo(Vector4.zero));
        }

        [TestCase(64, 64, 32, 0, 0, 0)]
        [TestCase(64, 64, 0, 0, 40, 0)]
        [TestCase(128, 64, 0, 32, 0, 0)]
        [TestCase(128, 64, 0, 0, 0, 33)]
        [TestCase(64, 64, -1, 0, 0, 0)]
        public void BorderOfHalfTheSideThrows(int width, int height, int left, int bottom, int right, int top)
        {
            Assert.That(() => UiShapes.Border(width, height, left, bottom, right, top), Throws.InstanceOf<ArgumentException>());
        }

        [Test]
        public void PackKeepsShapesApartAndInTheAtlas()
        {
            var sizes = new List<Vector2Int>
            {
                new Vector2Int(64, 64), new Vector2Int(64, 64), new Vector2Int(96, 96), new Vector2Int(48, 48), new Vector2Int(24, 24),
                new Vector2Int(32, 32), new Vector2Int(128, 128), new Vector2Int(128, 128), new Vector2Int(128, 64), new Vector2Int(128, 192),
                new Vector2Int(64, 64), new Vector2Int(48, 48), new Vector2Int(64, 64), new Vector2Int(200, 10), new Vector2Int(7, 300)
            };
            const int width = 512, padding = 2;

            var places = UiShapes.Pack(sizes, width, padding, out var used);

            Assert.That(places.Length, Is.EqualTo(sizes.Count));
            for (var i = 0; i < places.Length; i++)
            {
                Assert.That(places[i].size, Is.EqualTo(sizes[i]), $"size of {i}");
                Assert.That(places[i].xMin, Is.GreaterThanOrEqualTo(padding), $"left of {i}");
                Assert.That(places[i].yMin, Is.GreaterThanOrEqualTo(padding), $"bottom of {i}");
                Assert.That(places[i].xMax, Is.LessThanOrEqualTo(width - padding), $"right of {i}");
                Assert.That(places[i].yMax, Is.LessThanOrEqualTo(used - padding), $"top of {i}");
                for (var j = i + 1; j < places.Length; j++)
                {
                    var apart = places[i].xMax + padding <= places[j].xMin || places[j].xMax + padding <= places[i].xMin ||
                                places[i].yMax + padding <= places[j].yMin || places[j].yMax + padding <= places[i].yMin;
                    Assert.That(apart, Is.True, $"{i} and {j}");
                }
            }
        }

        [Test]
        public void PackRefusesAShapeWiderThanTheAtlas()
        {
            Assert.That(() => UiShapes.Pack(new[] { new Vector2Int(510, 8) }, 512, 2, out _), Throws.ArgumentException);
        }

        [TestCase(240, 160, true)]
        [TestCase(640, 920, true)]
        [TestCase(239, 160, false)]
        [TestCase(240, 159, false)]
        [TestCase(130, 44, false)]
        public void OrnateFromTwoHundredFortyByOneHundredSixty(float width, float height, bool ornate)
        {
            Assert.That(UiShapes.Ornate(width, height), Is.EqualTo(ornate));
        }
    }
}
