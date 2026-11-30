using UnityEngine;

namespace MythicalWars.Game
{
    internal enum ButtonKind { Plate, Primary, Chip, MenuItem, Row }

    internal enum ButtonState { Rest, Hover, Press, Off }

    // How a button looks in a state. Halo is the alpha of the outer light, GemHalo of the light of the stone; Sink moves the content
    // down and Shift to the right, in pixels.
    internal readonly struct ButtonPaint
    {
        public readonly Color Label, Border, Gem, Fill;
        public readonly float Halo, GemHalo, Sink, Shift;
        public readonly bool Inset, Sparks, HoverSound;

        public ButtonPaint(Color label, Color border, Color gem, Color fill, float halo, float gemHalo, float sink, float shift, bool inset,
            bool sparks, bool hoverSound)
        {
            Label = label;
            Border = border;
            Gem = gem;
            Fill = fill;
            Halo = halo;
            GemHalo = gemHalo;
            Sink = sink;
            Shift = shift;
            Inset = inset;
            Sparks = sparks;
            HoverSound = hoverSound;
        }
    }

    // The states of the buttons by the visual specification of polish-interface.
    internal static class ButtonLook
    {
        public static readonly Color OffBorder = new Color32(74, 64, 54, 255);
        public static readonly Color OffGem = new Color32(42, 35, 28, 255);
        public static readonly Color MenuLine = new Color(.35f, .27f, .17f);
        public static readonly Color MenuGem = new Color32(74, 58, 38, 255);
        public static readonly Color MenuRibbon = new Color32(58, 43, 26, 235);

        public const float HoverHalo = .45f;
        public const float PressHalo = .22f;
        public const float ChosenHalo = .5f;
        public const float ChosenHoverHalo = .6f;
        public const float ChipHalo = .45f;
        public const float RowHoverHalo = .35f;
        public const float RowChosenHalo = .45f;
        public const float GemHalo = 1;
        public const float Sink = 2;
        public const float SmallSink = 1;
        public const float MenuShift = 6;
        public const float MenuPressShift = 9;
        public const float MenuGemRest = .75f;
        public const float MenuPressScale = .99f;
        public const float RowShift = 4;
        public const float GemHeight = 56;
        public const float GemWidth = 120;

        public static ButtonPaint Paint(ButtonKind kind, ButtonState state, bool chosen)
        {
            switch (kind)
            {
                case ButtonKind.Chip:
                    return Chip(state, chosen);
                case ButtonKind.MenuItem:
                    return MenuItem(state);
                case ButtonKind.Row:
                    return Row(state, chosen);
                default:
                    return Plate(state, chosen || kind == ButtonKind.Primary);
            }
        }

        // A stone on the top border: plates and main buttons with a label, big enough to carry it.
        public static bool HasGem(ButtonKind kind, string text, float width, float height)
        {
            return (kind == ButtonKind.Plate || kind == ButtonKind.Primary) && !string.IsNullOrEmpty(text) && width >= GemWidth && height >= GemHeight;
        }

        private static ButtonPaint Plate(ButtonState state, bool chosen)
        {
            var fill = chosen ? Ui.Chosen : Ui.Dark;
            switch (state)
            {
                case ButtonState.Hover:
                    return chosen
                        ? new ButtonPaint(Ui.ChosenText, Ui.Gold, Ui.Crimson, fill, ChosenHoverHalo, GemHalo, 0, 0, false, false, true)
                        : new ButtonPaint(Ui.GoldLit, Ui.Gold, Ui.Amber, fill, HoverHalo, GemHalo, 0, 0, false, false, true);
                case ButtonState.Press:
                    return new ButtonPaint(chosen ? Ui.ChosenText : Ui.Gold, Ui.Gold, chosen ? Ui.Crimson : Ui.Amber, fill, PressHalo, GemHalo * .6f, Sink,
                        0, true, true, true);
                // Off is dark even for the main button: its label is not read on the brown of the chosen.
                case ButtonState.Off:
                    return new ButtonPaint(Ui.Off, OffBorder, OffGem, Ui.Dark, 0, 0, 0, 0, false, false, false);
                default:
                    return chosen
                        ? new ButtonPaint(Ui.ChosenText, Ui.Gold, Ui.Crimson, fill, ChosenHalo, GemHalo, 0, 0, false, false, true)
                        : new ButtonPaint(Ui.GoldRest, Ui.BronzeRest, Ui.BronzeRest, fill, 0, 0, 0, 0, false, false, true);
            }
        }

        // A segment of a filter row: no border and no stone until it is chosen.
        private static ButtonPaint Chip(ButtonState state, bool chosen)
        {
            var border = chosen ? Ui.Gold : Color.clear;
            var halo = chosen ? ChipHalo : 0;
            var chosenFill = new Color(Ui.Chosen.r * 1.5f, Ui.Chosen.g * 1.5f, Ui.Chosen.b * 1.5f, Ui.Chosen.a);
            switch (state)
            {
                case ButtonState.Hover:
                    return new ButtonPaint(chosen ? Ui.ChosenText : Ui.GoldLit, border, Color.clear,
                        chosen ? chosenFill : new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, .12f), halo, 0, 0, 0, false, false, true);
                case ButtonState.Press:
                    return new ButtonPaint(chosen ? Ui.ChosenText : Ui.Gold, border, Color.clear, chosen ? chosenFill : new Color(0, 0, 0, .55f), halo,
                        0, SmallSink, 0, false, false, true);
                case ButtonState.Off:
                    return new ButtonPaint(Ui.Off, Color.clear, Color.clear, Color.clear, 0, 0, 0, 0, false, false, false);
                default:
                    return new ButtonPaint(chosen ? Ui.ChosenText : Ui.GoldRest, border, Color.clear, chosen ? chosenFill : Color.clear, halo, 0, 0, 0,
                        false, false, true);
            }
        }

        // Only words over a line: a ribbon comes up under them. Fill is the ribbon, Gem the rhombus before the words.
        private static ButtonPaint MenuItem(ButtonState state)
        {
            var ribbon = MenuRibbon;
            switch (state)
            {
                case ButtonState.Hover:
                    return new ButtonPaint(Ui.GoldLit, Ui.Gold, Ui.Amber, ribbon, 0, GemHalo, 0, MenuShift, false, false, true);
                case ButtonState.Press:
                    return new ButtonPaint(Ui.Gold, Ui.Gold, Ui.Amber, ribbon, 0, GemHalo, 0, MenuPressShift, true, false, true);
                case ButtonState.Off:
                    return new ButtonPaint(Ui.Off, MenuLine, MenuGem, Color.clear, 0, 0, 0, 0, false, false, false);
                default:
                    return new ButtonPaint(Ui.GoldRest, MenuLine, MenuGem, new Color(ribbon.r, ribbon.g, ribbon.b, 0), 0, 0, 0, 0, false, false, true);
            }
        }

        // A line of a list: a plate without a stone. Gem is the bar on the left of the chosen line.
        private static ButtonPaint Row(ButtonState state, bool chosen)
        {
            var fill = chosen ? Ui.Chosen : Ui.Dark;
            var bar = chosen ? Ui.Amber : Color.clear;
            switch (state)
            {
                case ButtonState.Hover:
                    return new ButtonPaint(chosen ? Ui.ChosenText : Ui.GoldLit, Ui.Gold, bar, fill, chosen ? RowChosenHalo : RowHoverHalo, 0, 0, RowShift,
                        false, false, true);
                case ButtonState.Press:
                    return new ButtonPaint(chosen ? Ui.ChosenText : Ui.Gold, Ui.Gold, bar, fill, PressHalo, 0, SmallSink, 0, true, false, true);
                case ButtonState.Off:
                    return new ButtonPaint(Ui.Off, OffBorder, Color.clear, fill, 0, 0, 0, 0, false, false, false);
                default:
                    return new ButtonPaint(chosen ? Ui.ChosenText : Ui.GoldRest, chosen ? Ui.Gold : Ui.BronzeRest, bar, fill, chosen ? RowChosenHalo : 0, 0,
                        0, 0, false, false, true);
            }
        }
    }
}
