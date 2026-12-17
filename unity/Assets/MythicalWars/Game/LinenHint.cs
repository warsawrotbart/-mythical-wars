using UnityEngine;
using UnityEngine.EventSystems;

namespace MythicalWars.Game
{
    internal sealed class LinenHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler, IPointerDownHandler
    {
        private string _message;
        private GameObject _view;
        private bool _hover, _focus;

        internal void Bind(string message) => _message = message;

        public void OnPointerEnter(PointerEventData e) { _hover = true; Refresh(); }
        public void OnPointerExit(PointerEventData e) { _hover = false; Refresh(); }
        public void OnSelect(BaseEventData e) { _focus = !(e is PointerEventData); Refresh(); }
        public void OnDeselect(BaseEventData e) { _focus = false; Refresh(); }
        public void OnPointerDown(PointerEventData e) => Hide();
        private void OnDisable() => Hide();

        private void Hide()
        {
            _hover = _focus = false;
            if (!_view) return;
            _view.SetActive(false);
            Destroy(_view);
            _view = null;
        }

        private void Refresh()
        {
            if (!_hover && !_focus) { Hide(); return; }
            if (_view || string.IsNullOrEmpty(_message)) return;
            var stage = (RectTransform)transform;
            while (stage.parent is RectTransform parent && !parent.GetComponent<Canvas>())
                stage = parent;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(stage, transform);
            const float width = 430, height = 100;
            float left = Mathf.Clamp(bounds.center.x - stage.rect.xMin - width / 2, 8, stage.rect.width - width - 8);
            float top = stage.rect.yMax - bounds.max.y - height - 12;
            if (top < 8) top = stage.rect.yMax - bounds.min.y + 12;
            _view = Ui.Panel("Hint", stage, null, LinenKit.Ink, left, top, width, height).gameObject;
            _view.AddComponent<CanvasGroup>().blocksRaycasts = false;
            Ui.Frame(_view.transform, width, height);
            Ui.Text("HintText", _view.transform, _message, 28, 16, 8, width - 32, height - 16,
                LinenKit.Cream, outlined: false);
        }
    }
}
