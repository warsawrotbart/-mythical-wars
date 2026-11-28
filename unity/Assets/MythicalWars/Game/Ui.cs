using System;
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

        public static readonly Color Gold = new Color32(255, 224, 160, 255);
        public static readonly Color Dark = new Color32(14, 20, 30, 235);
        public static readonly Color Green = new Color32(90, 255, 110, 255);
        public static readonly Color Red = new Color32(255, 96, 80, 255);

        public static readonly Color Wounded = new Color32(255, 214, 90, 255);

        private static TMP_FontAsset _font;
        private static Material _outlined;

        public static void UseFont(Font source)
        {
            // A font asset made at run time keeps its atlas out of the project files.
            _font = TMP_FontAsset.CreateFontAsset(source);
            _outlined = new Material(_font.material);
            _outlined.EnableKeyword(ShaderUtilities.Keyword_Outline);
            _outlined.SetFloat(ShaderUtilities.ID_OutlineWidth, .22f);
            _outlined.SetFloat(ShaderUtilities.ID_FaceDilate, .12f);
            _outlined.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0, 0, 0, .95f));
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
            label.font = _font;
            if (outlined)
                label.fontSharedMaterial = _outlined;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = FontStyles.Bold;
            label.alignment = align;
            label.color = color ?? Color.white;
            label.raycastTarget = false;
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = Mathf.Min(10, size);
            label.textWrappingMode = TextWrappingModes.Normal;
            return label;
        }

        public static Button Button(string name, Transform parent, Sprite sprite, Color color, string text, float size, float x, float y, float width, float height,
            Action onClick)
        {
            var image = Panel(name, parent, sprite, color, x, y, width, height, true);
            image.type = UnityEngine.UI.Image.Type.Sliced;
            var button = image.gameObject.AddComponent<Button>();
            button.onClick.AddListener(() => onClick());
            Text("Label", image.transform, text, size, 8, 0, width - 16, height, Gold);
            return button;
        }

        public static void MoveTo(RectTransform rect, Vector2 position, float duration)
        {
            Tween.StopAll(rect);
            if (rect.anchoredPosition != position)
                Tween.UIAnchoredPosition(rect, position, duration);
        }

        public static void Clear(Transform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
        }
    }
}
