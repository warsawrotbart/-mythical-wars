using NUnit.Framework;
using UnityEngine;

namespace MythicalWars.Game.Tests
{
    public sealed class WorldMapLayoutTests
    {
        [Test]
        public void ToStageTakesTheCornersToTheStage()
        {
            var whole = WorldMapLayout.ToStage(new Rect(0, 0, WorldMapLayout.SourceWidth, WorldMapLayout.SourceHeight));

            Assert.That(whole.xMin, Is.EqualTo(0).Within(.001f));
            Assert.That(whole.yMin, Is.EqualTo(26.25f).Within(.001f));
            Assert.That(whole.xMax, Is.EqualTo(Ui.Width).Within(.001f));
            Assert.That(whole.yMax, Is.EqualTo(Ui.Height - 26.25f).Within(.001f));
        }

        [Test]
        public void ToStageScalesARectangle()
        {
            var help = WorldMapLayout.ToStage(new Rect(1188, 603, 58, 58));

            Assert.That(help.x, Is.EqualTo(1782).Within(.001f));
            Assert.That(help.y, Is.EqualTo(930.75f).Within(.001f));
            Assert.That(help.width, Is.EqualTo(87).Within(.001f));
            Assert.That(help.height, Is.EqualTo(87).Within(.001f));
        }

        [TestCase(1f, 1920, 1028)]
        [TestCase(2f / 3, 1280, 685)]
        [TestCase(.5333333f, 1024, 548)]
        [TestCase(2f, 1920, 1028)]
        [TestCase(0f, 1, 1)]
        public void TextureSizeFollowsTheScreen(float canvasScale, int width, int height)
        {
            Assert.That(WorldMapLayout.TextureSize(canvasScale), Is.EqualTo(new Vector2Int(width, height)));
        }
    }
}
