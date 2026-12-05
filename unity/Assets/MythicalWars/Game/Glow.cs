using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // A highlight that breathes while it is on.
    internal sealed class Glow : MonoBehaviour
    {
        private Image _image;
        private Color _color;

        public static Glow Create(string name, Transform parent, Sprite sprite, float x, float y, float width, float height)
        {
            var image = Ui.Image(name, parent, sprite, x, y, width, height).Lit();
            var glow = image.gameObject.AddComponent<Glow>();
            glow._image = image;
            glow.Set(null);
            return glow;
        }

        public static Glow Around(string name, RectTransform anchor, Sprite sprite, float padding = 0)
        {
            var size = anchor.sizeDelta + Vector2.one * (2 * padding);
            var glow = Create(name, anchor.parent, sprite, 0, 0, size.x, size.y);
            var rect = (RectTransform)glow.transform;
            rect.anchoredPosition = anchor.anchoredPosition;
            rect.SetSiblingIndex(anchor.GetSiblingIndex() + 1);
            return glow;
        }

        public void Set(Color? color)
        {
            enabled = _image.enabled = color != null;
            if (color == null)
                return;
            _color = color.Value;
            _image.color = _color;
        }

        private void Update()
        {
            if (GameSettings.ReducedMotion)
                return;
            var color = _color;
            color.a *= .72f + .28f * Mathf.Sin(Time.unscaledTime * 4.5f);
            _image.color = color;
        }
    }
}
