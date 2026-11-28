using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // Metal warms up under the pointer.
    internal sealed class ButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private static readonly Color Rest = new Color(.82f, .78f, .72f);
        private static readonly Color Lit = new Color(1.1f, 1.04f, .9f);

        private Button _button;
        private TextMeshProUGUI _label;
        private Image _border;

        public void Bind(Button button, TextMeshProUGUI label, Image border)
        {
            _button = button;
            _label = label;
            _border = border;
            button.onClick.AddListener(() => Sound.Play(Sfx.Click));
            OnDisable();
        }

        // A button that is hidden under the pointer does not hear that it left.
        private void OnDisable()
        {
            if (_label == null)
                return;
            Set(_label, Opaque(Ui.Gold * Rest));
            if (_border != null)
                Set(_border, Opaque(Ui.Bronze * Rest));
        }

        public void OnPointerEnter(PointerEventData data)
        {
            if (!_button.interactable)
                return;
            Paint(true);
            Sound.Play(Sfx.Hover);
        }

        public void OnPointerExit(PointerEventData data)
        {
            Paint(false);
        }

        private void Paint(bool over)
        {
            Fade(_label, Ui.Gold * (over ? Lit : Rest));
            if (_border != null)
                Fade(_border, (over ? Ui.Gold : Ui.Bronze) * (over ? Color.white : Rest));
        }

        private static void Fade(Graphic target, Color color)
        {
            Tween.StopAll(target);
            Tween.Color(target, Opaque(color), .16f, useUnscaledTime: true);
        }

        private static void Set(Graphic target, Color color)
        {
            Tween.StopAll(target);
            target.color = color;
        }

        private static Color Opaque(Color color)
        {
            return new Color(color.r, color.g, color.b, 1);
        }
    }
}
