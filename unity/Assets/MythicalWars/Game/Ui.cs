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

        public static Sprite FrameSprite { get; set; }

        private static TMP_FontAsset _titleFont;
        private static TMP_FontAsset _textFont;
        private static TMP_FontAsset _numberFont;
        private static Material _titleOutlined;
        private static Material _textOutlined;
        private static Material _cardTitleOutlined;
        private static Material _numberOutlined;
        private static Material _battleNumberOutlined;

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

            // Thin HUD stroke with a small soft shadow; preserve the card and menu material.
            _battleNumberOutlined = Outlined(_numberFont, .075f, .075f);
            _battleNumberOutlined.name = "Battle HUD numbers";
            _battleNumberOutlined.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            _battleNumberOutlined.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0, 0, 0, .58f));
            _battleNumberOutlined.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0);
            _battleNumberOutlined.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -.065f);
            _battleNumberOutlined.SetFloat(ShaderUtilities.ID_UnderlayDilate, -.025f);
            _battleNumberOutlined.SetFloat(ShaderUtilities.ID_UnderlaySoftness, .10f);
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

        internal static void ApplyBodyFont(TextMeshProUGUI label)
        {
            label.font = _textFont;
            label.fontSharedMaterial = _textOutlined;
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

        public static TextMeshProUGUI BattleNumber(string name, Transform parent, string text, float size,
            float x, float y, float width, float height, Color? color = null)
        {
            var label = Number(name, parent, text, size, x, y, width, height, color);
            label.fontSharedMaterial = _battleNumberOutlined;
            return label;
        }

        // A dark round plate with a coloured border; the center is given.
        public static RectTransform Plate(string name, Transform parent, float centerX, float centerY, float size, Color rim)
        {
            var plate = Panel(name, parent, EffectSprites.Disc, Ink, centerX - size / 2, centerY - size / 2, size, size);
            Panel("Rim", plate.transform, EffectSprites.Rim, rim, 0, 0, size, size);
            return plate.rectTransform;
        }

        // Light over the picture.
        public static Image Light(string name, Transform parent, Sprite sprite, Color color, float x, float y, float width, float height, bool blaze = false)
        {
            return Panel(name, parent, sprite, color, x, y, width, height).Lit(blaze);
        }

        // The bronze border of windows and buttons.
        public static Image Frame(Transform parent, float width, float height)
        {
            var frame = Panel("Frame", parent, FrameSprite, Bronze, 0, 0, width, height);
            frame.type = UnityEngine.UI.Image.Type.Sliced;
            return frame;
        }

        // A dark window with the border.
        public static RectTransform Window(string name, Transform parent, Sprite panel, float x, float y, float width, float height)
        {
            var window = Panel(name, parent, panel, Dark, x, y, width, height, true);
            window.type = UnityEngine.UI.Image.Type.Sliced;
            Frame(window.transform, width, height);
            return window.rectTransform;
        }

        // A thin line that fades out to both ends.
        public static Image Line(Transform parent, float x, float y, float width, Color? color = null)
        {
            return Panel("Line", parent, EffectSprites.Line, color ?? Bronze, x, y, width, 3);
        }

        public static Button Button(string name, Transform parent, Sprite sprite, Color color, string text, float size, float x, float y, float width, float height,
            Action onClick)
        {
            var image = Panel(name, parent, sprite, color, x, y, width, height, true);
            image.type = UnityEngine.UI.Image.Type.Sliced;
            var button = image.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => onClick());
            var border = Frame(image.transform, width, height);
            var label = Title("Label", image.transform, text, size, 14, 0, width - 28, height);
            image.gameObject.AddComponent<ButtonMotion>().Bind(button, label, border);
            return button;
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
