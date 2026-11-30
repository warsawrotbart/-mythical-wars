using NUnit.Framework;
using UnityEngine;

namespace MythicalWars.Game.Tests
{
    public sealed class ButtonLookTests
    {
        [TestCase((int)ButtonKind.Plate)]
        [TestCase((int)ButtonKind.Primary)]
        [TestCase((int)ButtonKind.Chip)]
        [TestCase((int)ButtonKind.MenuItem)]
        [TestCase((int)ButtonKind.Row)]
        public void OffHasNoLightNoSparksAndNoHoverSound(int kindIndex)
        {
            var kind = (ButtonKind)kindIndex;
            foreach (var chosen in new[] { false, true })
            {
                var paint = ButtonLook.Paint(kind, ButtonState.Off, chosen);

                Assert.That(paint.Halo, Is.Zero);
                Assert.That(paint.GemHalo, Is.Zero);
                Assert.That(paint.Sparks, Is.False);
                Assert.That(paint.HoverSound, Is.False);
                Assert.That(paint.Label, Is.EqualTo(Ui.Off));
            }
        }

        [TestCase((int)ButtonKind.Plate, false)]
        [TestCase((int)ButtonKind.Plate, true)]
        [TestCase((int)ButtonKind.Primary, false)]
        public void OffPlateIsDarkEvenWhenMainOrChosen(int kindIndex, bool chosen)
        {
            var paint = ButtonLook.Paint((ButtonKind)kindIndex, ButtonState.Off, chosen);

            Assert.That(paint.Fill, Is.EqualTo(Ui.Dark));
            Assert.That(paint.Border, Is.EqualTo(ButtonLook.OffBorder));
            Assert.That(paint.Gem, Is.EqualTo(ButtonLook.OffGem));
        }

        [TestCase((int)ButtonKind.Plate)]
        [TestCase((int)ButtonKind.Primary)]
        public void PressSinksIntoTheInsetWithSparks(int kindIndex)
        {
            var kind = (ButtonKind)kindIndex;
            var paint = ButtonLook.Paint(kind, ButtonState.Press, false);

            Assert.That(paint.Sink, Is.EqualTo(2));
            Assert.That(paint.Inset, Is.True);
            Assert.That(paint.Sparks, Is.True);
            Assert.That(paint.Label, Is.EqualTo(kind == ButtonKind.Primary ? Ui.ChosenText : Ui.Gold));
            Assert.That(paint.Halo, Is.EqualTo(.22f));
        }

        [Test]
        public void ChosenAndPrimaryHaveACrimsonStoneAndAHalo()
        {
            var chosen = ButtonLook.Paint(ButtonKind.Plate, ButtonState.Rest, true);
            var primary = ButtonLook.Paint(ButtonKind.Primary, ButtonState.Rest, false);

            foreach (var paint in new[] { chosen, primary })
            {
                Assert.That(paint.Gem, Is.EqualTo(Ui.Crimson));
                Assert.That(paint.GemHalo, Is.EqualTo(1));
                Assert.That(paint.Halo, Is.EqualTo(.5f));
                Assert.That(paint.Fill, Is.EqualTo(Ui.Chosen));
                Assert.That(paint.Border, Is.EqualTo(Ui.Gold));
                Assert.That(paint.Label, Is.EqualTo(Ui.ChosenText));
            }
        }

        [Test]
        public void PlateRestsInBronzeAndWarmsUnderThePointer()
        {
            var rest = ButtonLook.Paint(ButtonKind.Plate, ButtonState.Rest, false);
            var hover = ButtonLook.Paint(ButtonKind.Plate, ButtonState.Hover, false);

            Assert.That(rest.Label, Is.EqualTo(Ui.GoldRest));
            Assert.That(rest.Border, Is.EqualTo(Ui.BronzeRest));
            Assert.That(rest.Gem, Is.EqualTo(Ui.BronzeRest));
            Assert.That(rest.Halo, Is.Zero);
            Assert.That(rest.Fill, Is.EqualTo(Ui.Dark));
            Assert.That(hover.Label, Is.EqualTo(Ui.GoldLit));
            Assert.That(hover.Border, Is.EqualTo(Ui.Gold));
            Assert.That(hover.Gem, Is.EqualTo(Ui.Amber));
            Assert.That(hover.Halo, Is.EqualTo(.45f));
            Assert.That(hover.HoverSound, Is.True);
        }

        [Test]
        public void MenuItemShiftsSixAndNineWithoutSparks()
        {
            var hover = ButtonLook.Paint(ButtonKind.MenuItem, ButtonState.Hover, false);
            var press = ButtonLook.Paint(ButtonKind.MenuItem, ButtonState.Press, false);

            Assert.That(hover.Shift, Is.EqualTo(6));
            Assert.That(press.Shift, Is.EqualTo(9));
            Assert.That(press.Inset, Is.True);
            Assert.That(hover.Fill.a, Is.EqualTo(.92f).Within(.01f));
            Assert.That(ButtonLook.Paint(ButtonKind.MenuItem, ButtonState.Rest, false).Fill.a, Is.Zero);
            Assert.That(press.Sparks, Is.False);
        }

        [Test]
        public void RowShiftsFourAndSinksOne()
        {
            var hover = ButtonLook.Paint(ButtonKind.Row, ButtonState.Hover, false);
            var press = ButtonLook.Paint(ButtonKind.Row, ButtonState.Press, false);
            var chosen = ButtonLook.Paint(ButtonKind.Row, ButtonState.Rest, true);

            Assert.That(hover.Shift, Is.EqualTo(4));
            Assert.That(hover.Halo, Is.EqualTo(.35f));
            Assert.That(press.Sink, Is.EqualTo(1));
            Assert.That(press.Inset, Is.True);
            Assert.That(chosen.Gem, Is.EqualTo(Ui.Amber));
            Assert.That(chosen.Halo, Is.EqualTo(.45f));
            Assert.That(ButtonLook.Paint(ButtonKind.Row, ButtonState.Rest, false).Gem.a, Is.Zero);
        }

        [Test]
        public void ChipIsClearUntilChosen()
        {
            var rest = ButtonLook.Paint(ButtonKind.Chip, ButtonState.Rest, false);
            var chosen = ButtonLook.Paint(ButtonKind.Chip, ButtonState.Rest, true);

            Assert.That(rest.Fill.a, Is.Zero);
            Assert.That(rest.Border.a, Is.Zero);
            Assert.That(rest.Gem.a, Is.Zero);
            Assert.That(chosen.Border, Is.EqualTo(Ui.Gold));
            Assert.That(chosen.Halo, Is.EqualTo(.45f));
            Assert.That(chosen.Fill.r, Is.EqualTo(Ui.Chosen.r * 1.5f).Within(.001f));
            Assert.That(ButtonLook.Paint(ButtonKind.Chip, ButtonState.Press, false).Sink, Is.EqualTo(1));
        }

        [TestCase((int)ButtonKind.Plate, "В меню", 150, 58, true)]
        [TestCase((int)ButtonKind.Primary, "В бой", 620, 104, true)]
        [TestCase((int)ButtonKind.Plate, "В меню", 150, 55, false)]
        [TestCase((int)ButtonKind.Plate, "Копировать", 119, 64, false)]
        [TestCase((int)ButtonKind.Plate, "", 600, 96, false)]
        [TestCase((int)ButtonKind.Chip, "Все", 200, 60, false)]
        [TestCase((int)ButtonKind.Row, "Колода", 600, 96, false)]
        [TestCase((int)ButtonKind.MenuItem, "Играть", 620, 80, false)]
        public void GemOnlyOnBigLabelledPlates(int kindIndex, string text, float width, float height, bool gem)
        {
            var kind = (ButtonKind)kindIndex;
            Assert.That(ButtonLook.HasGem(kind, text, width, height), Is.EqualTo(gem));
        }
    }
}
