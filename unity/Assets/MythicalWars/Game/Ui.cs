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
        public static readonly Color Green = new Color32(150, 196, 112, 255);
        public static readonly Color Red = new Color32(206, 74, 58, 255);
        public static readonly Color Wounded = new Color32(222, 168, 88, 255);

        public static Sprite FrameSprite { get; set; }

        private static TMP_FontAsset _titleFont;
        private static TMP_FontAsset _textFont;
        private static Material _titleOutlined;
        private static Material _textOutlined;

        public static void UseFonts(Font title, Font text, Font fallback)
        {
            // A font asset made at run time keeps its atlas out of the project files.
            var spare = TMP_FontAsset.CreateFontAsset(fallback);
            _titleFont = CreateFont(title, spare);
            _textFont = CreateFont(text, spare);
            _titleOutlined = Outlined(_titleFont);
            _textOutlined = Outlined(_textFont);
        }

        private static TMP_FontAsset CreateFont(Font source, TMP_FontAsset spare)
        {
            var font = TMP_FontAsset.CreateFontAsset(source);
            font.fallbackFontAssetTable = new List<TMP_FontAsset> { spare };
            return font;
        }

        private static Material Outlined(TMP_FontAsset font)
        {
            var material = new Material(font.material);
            material.EnableKeyword(ShaderUtilities.Keyword_Outline);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, .16f);
            material.SetFloat(ShaderUtilities.ID_FaceDilate, .1f);
            material.SetColor(ShaderUtilities.ID_OutlineColor, new Color(.02f, .015f, .01f, .9f));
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
