using System;
using System.Collections.Generic;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // Builds uGUI objects in the coordinates of the web layout: 1920×1080, origin at the top left of the parent.
    internal static class Ui
    {
        public const float Width = 1920;
        public const float Height = 1080;

        public static readonly Color Gold = new Color32(214, 192, 148, 255);
        public static readonly Color Bronze = new Color32(150, 118, 72, 255);
        public static readonly Color Pale = new Color32(226, 220, 206, 255);
        public static readonly Color Dark = new Color32(15, 13, 12, 246);
        public static readonly Color Chosen = new Color32(58, 43, 26, 245);
        public static readonly Color Green = new Color32(128, 240, 104, 255);
        public static readonly Color Red = new Color32(255, 98, 80, 255);
        public static readonly Color Ink = new Color32(12, 10, 10, 235);
        public static readonly Color Amber = new Color32(236, 170, 72, 255);
        public static readonly Color Crimson = new Color32(214, 62, 58, 255);
        public static readonly Color Steel = new Color32(170, 184, 200, 255);
        // States of the metal: Gold under the pointer and at rest, Bronze at rest, a button that is off, the label of the chosen one.
        public static readonly Color GoldLit = new Color32(235, 200, 133, 255);
        public static readonly Color GoldRest = new Color32(175, 150, 107, 255);
        public static readonly Color BronzeRest = new Color32(123, 92, 52, 255);
        public static readonly Color Off = new Color32(125, 112, 98, 255);
        public static readonly Color ChosenText = new Color32(255, 232, 184, 255);
        // The dark edge of the forged metal.
        public static readonly Color Iron = new Color32(26, 18, 10, 255);

        private const float ShadeReach = 24, WindowShade = .85f;
        private const float CornerSize = 34, CornerOut = 9;
        private const float GemSize = 14, GemGlow = 40;
        private const float HaloReach = 10;
        private const float GrainAlpha = .025f;
        private const float DividerGlow = .7f;
        private const float PlateShade = 1.15f;
        private const float SlimBelow = 80;

        private static TMP_FontAsset _titleFont;
        private static TMP_FontAsset _textFont;
        private static TMP_FontAsset _numberFont;
        private static Material _titleOutlined;
        private static Material _textOutlined;
        private static Material _cardTitleOutlined;
        private static Material _numberOutlined;
        private static Material _headingOutlined;

        public static void UseFonts(Font title, Font text, Font fallback)
        {
            // A font asset made at run time keeps its atlas out of the project files.
            var spare = TMP_FontAsset.CreateFontAsset(fallback);
            _titleFont = CreateFont(title, spare);
            _textFont = CreateFont(text, spare);
            // Numbers have a thick outline and a shadow: their atlas keeps more room around a glyph.
            _numberFont = TMP_FontAsset.CreateFontAsset(text, 72, 26, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
            _numberFont.fallbackFontAssetTable = new List<TMP_FontAsset> { spare };
            _titleOutlined = Outlined(_titleFont, .16f, .1f);
            _textOutlined = Outlined(_textFont, .16f, .1f);
            _cardTitleOutlined = Outlined(_textFont, .175f, -.12f);
            // An outline lies on the edge of a glyph, half of it inside: the glyph is widened by as much to keep its face.
            // Both are shares of the room around a glyph in the atlas.
            _numberOutlined = Outlined(_numberFont, .17f, .17f);
            _numberOutlined.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            _numberOutlined.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0, 0, 0, .85f));
            _numberOutlined.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0);
            _numberOutlined.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -.16f);
            _numberOutlined.SetFloat(ShaderUtilities.ID_UnderlayDilate, .1f);
            _numberOutlined.SetFloat(ShaderUtilities.ID_UnderlaySoftness, .12f);
        }

        // The headings: the outline of the titles on a copy of their shader with a streak of light, over a dark shadow.
        // Called after UseFonts; one material for all the headings of the game.
        public static void UseTitleShader(Shader shader)
        {
            _headingOutlined = new Material(_titleOutlined) { shader = shader };
            _headingOutlined.EnableKeyword(ShaderUtilities.Keyword_Outline);
            _headingOutlined.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            _headingOutlined.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0, 0, 0, .95f));
            _headingOutlined.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0);
            _headingOutlined.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -.6f);
            _headingOutlined.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0);
            _headingOutlined.SetFloat(ShaderUtilities.ID_UnderlaySoftness, .3f);
        }

        private static TMP_FontAsset CreateFont(Font source, TMP_FontAsset spare)
        {
            var font = TMP_FontAsset.CreateFontAsset(source);
            font.fallbackFontAssetTable = new List<TMP_FontAsset> { spare };
            return font;
        }

        private static Material Outlined(TMP_FontAsset font, float width, float dilate)
        {
            var material = new Material(font.material);
            material.EnableKeyword(ShaderUtilities.Keyword_Outline);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
            material.SetFloat(ShaderUtilities.ID_FaceDilate, dilate);
            material.SetColor(ShaderUtilities.ID_OutlineColor, new Color(.02f, .015f, .01f, width > .2f ? 1 : .9f));
            return material;
        }

        public static RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(width, height);
            Place(rect, x, y);
            return rect;
        }

        public static void Place(RectTransform rect, float x, float y)
        {
            rect.anchoredPosition = new Vector2(x + rect.sizeDelta.x / 2, -y - rect.sizeDelta.y / 2);
        }

        public static Image Image(string name, Transform parent, Sprite sprite, float x, float y, float width, float height, bool raycast = false)
        {
            var image = Rect(name, parent, x, y, width, height).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = raycast;
            return image;
        }

        public static Image Panel(string name, Transform parent, Sprite sprite, Color color, float x, float y, float width, float height, bool raycast = false)
        {
            var image = Image(name, parent, sprite, x, y, width, height, raycast);
            image.color = color;
            return image;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, string text, float size, float x, float y, float width, float height,
            Color? color = null, TextAlignmentOptions align = TextAlignmentOptions.Center, bool outlined = true)
        {
            var label = Rect(name, parent, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = _textFont;
            if (outlined)
                label.fontSharedMaterial = _textOutlined;
            label.text = text;
            label.fontSize = size;
            label.alignment = align;
            label.color = color ?? Pale;
            label.raycastTarget = false;
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = Mathf.Min(10, size);
            label.textWrappingMode = TextWrappingModes.Normal;
            return label;
        }

        public static TextMeshProUGUI Title(string name, Transform parent, string text, float size, float x, float y, float width, float height, Color? color = null)
        {
            var label = Text(name, parent, text, size, x, y, width, height, color ?? Gold);
            label.font = _titleFont;
            label.fontSharedMaterial = _titleOutlined;
            label.characterSpacing = 6;
            // Worn metal: lit from above.
            label.enableVertexGradient = true;
            label.colorGradient = new VertexGradient(Color.white, Color.white, new Color(.72f, .64f, .52f), new Color(.72f, .64f, .52f));
            return label;
        }

        // The gold of a screen name: deeper below than a title, on its shadow, with the streak passing over it.
        public static TextMeshProUGUI Heading(string name, Transform parent, string text, float size, float x, float y, float width, float height, Color? color = null)
        {
            var label = Title(name, parent, text, size, x, y, width, height, color);
            label.fontSharedMaterial = _headingOutlined;
            label.colorGradient = new VertexGradient(Color.white, Color.white, new Color(.66f, .55f, .36f), new Color(.66f, .55f, .36f));
            return label;
        }

        public static TextMeshProUGUI CardTitle(Transform parent, float scale)
        {
            var label = Text("Title", parent, "", 65 * scale, 126 * scale, 908 * scale, 772 * scale, 64 * scale,
                new Color32(233, 204, 157, 255), outlined: false);
            label.fontSharedMaterial = _cardTitleOutlined;
            return label;
        }

        // A game number: large, with a thick outline and a shadow.
        public static TextMeshProUGUI Number(string name, Transform parent, string text, float size, float x, float y, float width, float height, Color? color = null)
        {
            var label = Text(name, parent, text, size, x, y, width, height, color ?? Color.white);
            label.font = _numberFont;
            label.fontSharedMaterial = _numberOutlined;
            label.enableAutoSizing = false;
            // The outline of a digit is drawn over the digit before it: they stand apart.
            label.characterSpacing = 6;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        // A medallion under a number (ADR 0006): a dark dome tinged with the colour of its role in a ring of that colour, on its shade.
        // The center is given.
        public static RectTransform Plate(string name, Transform parent, float centerX, float centerY, float size, Color rim)
        {
            var plate = Rect(name, parent, centerX - size / 2, centerY - size / 2, size, size);
            var shade = size * PlateShade;
            Panel("Shade", plate, EffectSprites.Dot, new Color(0, 0, 0, .75f), (size - shade) / 2, (size - shade) / 2 + 3, shade, shade);
            var face = Color.Lerp(Ink, rim, .15f);
            Panel("Face", plate, EffectSprites.MedallionFace, new Color(face.r, face.g, face.b, .95f), 0, 0, size, size);
            Panel("Ring", plate, EffectSprites.MetalRing, rim, 0, 0, size, size);
            return plate;
        }

        // The light of a buff or a wound behind a medallion; it is off until the number asks for it.
        public static Image PlateGlow(RectTransform plate)
        {
            var size = plate.sizeDelta.x;
            var glow = Light("Glow", plate, EffectSprites.Dot, Color.clear, -size * .25f, -size * .25f, size * 1.5f, size * 1.5f);
            glow.transform.SetAsFirstSibling();
            glow.enabled = false;
            return glow;
        }

        // Light over the picture.
        public static Image Light(string name, Transform parent, Sprite sprite, Color color, float x, float y, float width, float height, bool blaze = false)
        {
            return Panel(name, parent, sprite, color, x, y, width, height).Lit(blaze);
        }

        // The forged bronze border of windows and buttons.
        public static Image Frame(Transform parent, float width, float height)
        {
            return Sliced(Panel("Frame", parent, EffectSprites.Forged, Bronze, 0, 0, width, height), width, height);
        }

        // A dark window on its shade, with the facet, the grain and the border; a big one has corner pieces and rivets.
        // The shade lies before the window under the same parent.
        public static RectTransform Window(string name, Transform parent, Sprite panel, float x, float y, float width, float height)
        {
            Sliced(Panel("Shadow", parent, EffectSprites.Shadow, new Color(0, 0, 0, WindowShade), x - ShadeReach, y - ShadeReach,
                width + ShadeReach * 2, height + ShadeReach * 2));
            var window = Sliced(Panel(name, parent, panel, Dark, x, y, width, height, true));
            Finish(window.transform, width, height);
            Frame(window.transform, width, height);
            if (UiShapes.Ornate(width, height))
            {
                for (var corner = 0; corner < 4; corner++)
                {
                    var right = corner % 2 == 1;
                    var bottom = corner >= 2;
                    var piece = Panel("Corner", window.transform, EffectSprites.Corner, Gold, right ? width - CornerSize + CornerOut : -CornerOut,
                        bottom ? height - CornerSize + CornerOut : -CornerOut, CornerSize, CornerSize);
                    piece.rectTransform.localScale = new Vector3(right ? -1 : 1, bottom ? -1 : 1, 1);
                }
                Rivets(window.transform, width, height);
            }
            return window.rectTransform;
        }

        // Rivets in the corners of a plate.
        public static void Rivets(Transform parent, float width, float height, float inset = 6, float size = 12)
        {
            for (var corner = 0; corner < 4; corner++)
                Panel("Rivet", parent, EffectSprites.Rivet, GoldLit, corner % 2 == 1 ? width - inset - size : inset, corner >= 2 ? height - inset - size : inset,
                    size, size);
        }

        // A thin line that fades out to both ends.
        public static Image Line(Transform parent, float x, float y, float width, Color? color = null)
        {
            return Panel("Line", parent, EffectSprites.Line, color ?? Bronze, x, y, width, 3);
        }

        // The line with a stone in its middle, lit from behind.
        public static Image Divider(Transform parent, float x, float y, float width, Color? color = null)
        {
            var line = Line(parent, x, y, width, color);
            var middleX = x + width / 2;
            var middleY = y + 1.5f;
            Light("Glow", parent, EffectSprites.Dot, new Color(Amber.r, Amber.g, Amber.b, DividerGlow), middleX - 18, middleY - 18, 36, 36);
            Panel("Gem", parent, EffectSprites.Gem, Gold, middleX - 7, middleY - 7, 14, 14);
            return line;
        }

        // A plate of metal: Ui.Chosen as the colour makes it the main button of its place.
        public static Button Button(string name, Transform parent, Sprite sprite, Color color, string text, float size, float x, float y, float width, float height,
            Action onClick)
        {
            var kind = color == Chosen ? ButtonKind.Primary : ButtonKind.Plate;
            var fill = Sliced(Panel(name, parent, sprite, color, x, y, width, height, true));
            var button = Plated(fill, onClick);
            Finish(fill.transform, width, height);
            var inset = Sliced(Panel("Inset", fill.transform, EffectSprites.Inset, Color.clear, 0, 0, width, height));
            var border = Frame(fill.transform, width, height);
            var halo = Halo(fill.transform, width, height);
            var content = Rect("Content", fill.transform, 0, 0, width, height);
            Image gem = null;
            if (ButtonLook.HasGem(kind, text, width, height))
            {
                // On the middle of the top border.
                gem = Panel("Gem", content, EffectSprites.Gem, BronzeRest, (width - GemSize) / 2, -GemSize / 2, GemSize, GemSize);
                Light("Glow", gem.transform, EffectSprites.Dot, Color.clear, (GemSize - GemGlow) / 2, (GemSize - GemGlow) / 2, GemGlow, GemGlow);
            }
            var label = Title("Label", content, text, size, 14, 0, width - 28, height);
            fill.gameObject.AddComponent<ButtonMotion>().Bind(button, kind, label, border, fill, content, gem, halo, inset);
            return button;
        }

        // A segment of a filter row, for a trough: clear until the pointer or the choice lights it.
        public static Button Chip(string name, Transform parent, string text, float size, float x, float y, float width, float height, Action onClick)
        {
            var fill = Panel(name, parent, null, Color.clear, x, y, width, height, true);
            var button = Plated(fill, onClick);
            Sliced(Panel("Bevel", fill.transform, EffectSprites.Bevel, Color.clear, 0, 0, width, height));
            var border = Frame(fill.transform, width, height);
            var halo = Halo(fill.transform, width, height);
            // A row of chips is drawn in one batch with its groove: the light of a chosen chip keeps the plain material.
            halo.material = null;
            var content = Rect("Content", fill.transform, 0, 0, width, height);
            var label = Title("Label", content, text, size, 8, 0, width - 16, height);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            fill.gameObject.AddComponent<ButtonMotion>().Bind(button, ButtonKind.Chip, label, border, fill, content, null, halo, null);
            return button;
        }

        // The dark groove under a row of chips, a little wider than the row.
        public static Image Trough(Transform parent, float x, float y, float width, float height)
        {
            return Sliced(Panel("Trough", parent, EffectSprites.Inset, new Color(0, 0, 0, .85f), x - 4, y - 4, width + 8, height + 8));
        }

        public static void SetChosen(Button button, bool chosen)
        {
            if (button is PlateButton plate)
                plate.Chosen = chosen;
        }

        private static PlateButton Plated(Image fill, Action onClick)
        {
            var button = fill.gameObject.AddComponent<PlateButton>();
            // The look is drawn by ButtonMotion.
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => onClick());
            return button;
        }

        // Grain and the facet over a plate.
        private static void Finish(Transform plate, float width, float height)
        {
            var grain = Panel("Grain", plate, EffectSprites.Grain, new Color(1, 1, 1, GrainAlpha), 0, 0, width, height);
            grain.type = UnityEngine.UI.Image.Type.Tiled;
            Sliced(Panel("Bevel", plate, EffectSprites.Bevel, Color.white, 0, 0, width, height), width, height);
        }

        // The light around a button, off until the pointer comes.
        private static Image Halo(Transform parent, float width, float height)
        {
            var halo = Sliced(Light("Halo", parent, EffectSprites.Halo, Color.clear, -HaloReach, -HaloReach, width + HaloReach * 2, height + HaloReach * 2));
            halo.enabled = false;
            return halo;
        }

        private static Image Sliced(Image image)
        {
            image.type = UnityEngine.UI.Image.Type.Sliced;
            return image;
        }

        // A small plate gets a thinner border and facet, so they leave room for its label.
        private static Image Sliced(Image image, float width, float height)
        {
            Sliced(image).pixelsPerUnitMultiplier = Mathf.Clamp(SlimBelow / Mathf.Max(1, Mathf.Min(width, height)), 1, 2);
            return image;
        }

        // A line of text to type in: a dark plate with the border, like a button; the text has no outline.
        public static TMP_InputField Input(string name, Transform parent, float x, float y, float width, float height, float size,
            string placeholder, int limit)
        {
            var image = Panel(name, parent, null, Dark, x, y, width, height, true);
            // The field is put together before it wakes up.
            image.gameObject.SetActive(false);
            Frame(image.transform, width, height);
            var area = Rect("Text Area", image.transform, 18, 0, width - 36, height);
            area.gameObject.AddComponent<RectMask2D>();
            var hint = OneLine(Text("Placeholder", area, placeholder, size, 0, 0, width - 36, height, Bronze, TextAlignmentOptions.Left, false));
            hint.fontStyle = FontStyles.Italic;
            // No caret on the placeholder: a long one gets smaller to fit.
            hint.enableAutoSizing = true;
            var text = OneLine(Text("Text", area, "", size, 0, 0, width - 36, height, Pale, TextAlignmentOptions.Left, false));
            var field = image.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = image;
            field.transition = Selectable.Transition.None;
            field.navigation = new Navigation { mode = Navigation.Mode.None };
            field.textViewport = area;
            field.textComponent = text;
            field.placeholder = hint;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.characterLimit = limit;
            // What is typed is shown as typed: tags are not markup.
            field.richText = false;
            text.richText = false;
            field.caretColor = Gold;
            field.customCaretColor = true;
            field.selectionColor = new Color(Bronze.r, Bronze.g, Bronze.b, .45f);
            image.gameObject.SetActive(true);
            return field;
        }

        // One line of a fixed size: a field does not keep its caret right on auto-sized text.
        private static TextMeshProUGUI OneLine(TextMeshProUGUI label)
        {
            label.enableAutoSizing = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            return label;
        }

        public static void MoveTo(RectTransform rect, Vector2 position, float duration)
        {
            Tween.StopAll(rect);
            if (GameSettings.ReducedMotion)
                rect.anchoredPosition = position;
            else if (rect.anchoredPosition != position)
                Tween.UIAnchoredPosition(rect, position, duration, Ease.OutCubic);
        }

        // Windows open while the battle is paused, so they do not use the game time.
        public static void PopIn(Transform window, CanvasGroup group, float startDelay = 0)
        {
            group.alpha = 0;
            Tween.Alpha(group, 1, Motion.Window, startDelay: startDelay, useUnscaledTime: true);
            if (GameSettings.ReducedMotion)
                return;
            window.localScale = Vector3.one * .97f;
            Tween.Scale(window, 1, Motion.Window, Ease.OutCubic, startDelay: startDelay, useUnscaledTime: true);
        }

        public static void Clear(Transform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
        }
    }
}
