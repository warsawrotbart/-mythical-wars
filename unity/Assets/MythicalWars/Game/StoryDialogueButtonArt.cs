using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    internal sealed class StoryDialogueButtonArt : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        private RawImage _image;
        private Texture _normal, _hover, _pressed;
        private bool _inside, _down, _selected;

        public void Setup(RawImage image, Texture normal, Texture hover, Texture pressed)
        {
            _image = image;
            _normal = normal;
            _hover = hover;
            _pressed = pressed;
        }

        public void OnPointerEnter(PointerEventData eventData) { _inside = true; Refresh(); }
        public void OnPointerExit(PointerEventData eventData) { _inside = false; Refresh(); }
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;
            _down = true;
            Refresh();
        }
        public void OnPointerUp(PointerEventData eventData) { _down = false; Refresh(); }
        public void OnSelect(BaseEventData eventData) { _selected = true; Refresh(); }
        public void OnDeselect(BaseEventData eventData) { _selected = false; Refresh(); }

        private void Refresh() => _image.texture = _down && _inside ? _pressed : _inside || _selected ? _hover : _normal;
    }
}
