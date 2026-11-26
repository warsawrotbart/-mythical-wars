using PrimeTween;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MythicalWars.Game
{
    // A list in a masked window: one step a notch of the wheel, between its top and its bottom.
    internal sealed class ListScroll : MonoBehaviour, IScrollHandler
    {
        private const float Glide = .18f;

        private RectTransform _content;
        private Vector2 _home;
        private float _step;
        private int _first;
        private int _last;

        // The step shown at the top: a list made again keeps its place.
        public int First => _first;

        // The height of the content and of the window are in canvas units; first is the step shown at the top.
        public void Bind(RectTransform content, float height, float view, float step, int first)
        {
            if (_content != null)
                Tween.StopAll(_content);
            _content = content;
            _home = content.anchoredPosition;
            _step = step;
            _last = Mathf.Max(0, Mathf.CeilToInt((height - view) / step - .001f));
            _first = Mathf.Clamp(first, 0, _last);
            _content.anchoredPosition = Place(_first);
        }

        public void OnScroll(PointerEventData data)
        {
            if (data.scrollDelta.y == 0)
                return;
            var first = Mathf.Clamp(_first + (data.scrollDelta.y > 0 ? -1 : 1), 0, _last);
            if (first == _first)
                return;
            _first = first;
            Tween.StopAll(_content);
            if (GameSettings.ReducedMotion)
                _content.anchoredPosition = Place(first);
            else
                Tween.UIAnchoredPosition(_content, Place(first), Glide, Ease.OutCubic, useUnscaledTime: true);
        }

        private Vector2 Place(int first)
        {
            return _home + new Vector2(0, first * _step);
        }
    }
}
