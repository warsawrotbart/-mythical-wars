using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // Metal warms up under the pointer, sinks under the finger and lights up when chosen. Draws ButtonLook; any part may be missing.
    // The light of the stone is the first child of the stone; the facet of a chip is the child "Bevel" of its fill.
    internal sealed class ButtonMotion : MonoBehaviour, IPointerEnterHandler
    {
        private PlateButton _button;
        private ButtonKind _kind;
        private TextMeshProUGUI _label;
        private Image _border;
        private Image _fill;
        private RectTransform _content;
        private Vector2 _home;
        private Image _gem;
        private Image _gemHalo;
        private Image _halo;
        private Image _inset;
        private Image _facet;
        private bool _chosen;
        private bool _off;
        private Color _restFill;

        public void Bind(PlateButton button, ButtonKind kind, TextMeshProUGUI label, Image border, Image fill, RectTransform content, Image gem,
            Image halo, Image inset)
        {
            _button = button;
            _kind = kind;
            _label = label;
            _border = border;
            _fill = fill;
            _content = content;
            if (content != null)
                _home = content.anchoredPosition;
            _gem = gem;
            _gemHalo = gem != null && gem.transform.childCount > 0 ? gem.transform.GetChild(0).GetComponent<Image>() : null;
            _halo = halo;
            _inset = inset;
            _facet = kind == ButtonKind.Chip && fill != null ? fill.transform.Find("Bevel")?.GetComponent<Image>() : null;
            _chosen = button.Chosen;
            if (fill != null)
                _restFill = fill.color;
            button.onClick.AddListener(() => Sound.Play(Sfx.Click));
            button.Changed = Show;
            Show(button.IsInteractable() ? ButtonState.Rest : ButtonState.Off, true);
        }

        // A button that is hidden under the pointer does not hear that it left.
        private void OnDisable()
        {
            if (_button != null)
                Show(_button.IsInteractable() ? ButtonState.Rest : ButtonState.Off, true);
        }

        public void OnPointerEnter(PointerEventData data)
        {
            if (_button.IsInteractable() && ButtonLook.Paint(_kind, ButtonState.Hover, _button.Chosen).HoverSound)
                Sound.Play(Sfx.Hover);
        }

        private void Show(ButtonState state, bool instant)
        {
            var paint = ButtonLook.Paint(_kind, state, _button.Chosen);
            var duration = state == ButtonState.Hover ? Motion.Hover : state == ButtonState.Press ? Motion.Press : Motion.Release;
            if (!isActiveAndEnabled)
                instant = true;
            Fade(_label, paint.Label, duration, instant, false);
            Fade(_border, paint.Border, duration, instant);
            Fade(_gem, paint.Gem, duration, instant);
            Fade(_gemHalo, WithAlpha(paint.Gem, paint.GemHalo), duration, instant);
            Fade(_halo, WithAlpha(Ui.Amber, paint.Halo), duration, instant);
            Fade(_inset, WithAlpha(Color.white, paint.Inset ? .9f : 0), duration, instant);
            // The plate keeps the colour it was made with until the choice changes it; a chip and a menu item paint their own.
            // A plate that is off is dark and gets its colour back when it is on again.
            var off = state == ButtonState.Off;
            var plate = _kind == ButtonKind.Plate || _kind == ButtonKind.Primary;
            if (_kind == ButtonKind.Chip || _kind == ButtonKind.MenuItem || _chosen != _button.Chosen)
            {
                if (_kind != ButtonKind.Chip && _kind != ButtonKind.MenuItem)
                    _restFill = ButtonLook.Paint(_kind, ButtonState.Rest, _button.Chosen).Fill;
                Fade(_fill, paint.Fill, duration, instant, false);
                Fade(_facet, WithAlpha(Color.white, _button.Chosen ? 1 : 0), duration, instant);
            }
            else if (plate && off != _off)
                Fade(_fill, off ? paint.Fill : _restFill, duration, instant, false);
            _chosen = _button.Chosen;
            _off = off;
            Move(paint, duration, instant);
            if (_kind == ButtonKind.MenuItem)
                Grow(state, duration, instant);
            if (state == ButtonState.Press && paint.Sparks && !instant)
                UiSparks.Burst(transform, PointerAt(), Ui.Amber);
        }

        // Less motion keeps the sinking under the finger, not the shift aside.
        private void Move(ButtonPaint paint, float duration, bool instant)
        {
            if (_content == null)
                return;
            var to = _home + new Vector2(GameSettings.ReducedMotion ? 0 : paint.Shift, -paint.Sink);
            Tween.StopAll(_content);
            if (instant || _content.anchoredPosition == to)
                _content.anchoredPosition = to;
            else
                Tween.UIAnchoredPosition(_content, to, duration, Ease.OutCubic, useUnscaledTime: true);
        }

        // A menu item: the rhombus grows when lit, the words give a little under the finger. Less motion keeps them as they are.
        private void Grow(ButtonState state, float duration, bool instant)
        {
            var still = GameSettings.ReducedMotion;
            var lit = state == ButtonState.Hover || state == ButtonState.Press;
            Scale(_gem != null ? _gem.transform : null, lit && !still ? 1 : ButtonLook.MenuGemRest, duration, instant);
            // The words, not the content: the content has its own tween of the shift.
            Scale(_label != null ? _label.transform : null, state == ButtonState.Press && !still ? ButtonLook.MenuPressScale : 1, duration, instant);
        }

        private static void Scale(Transform target, float to, float duration, bool instant)
        {
            if (target == null)
                return;
            Tween.StopAll(target);
            if (instant || Mathf.Approximately(target.localScale.x, to))
                target.localScale = new Vector3(to, to, 1);
            else
                Tween.Scale(target, new Vector3(to, to, 1), duration, Ease.OutCubic, useUnscaledTime: true);
        }

        // The pointer, if it is over the button; else its middle.
        private Vector2 PointerAt()
        {
            var rect = (RectTransform)transform;
            var canvas = rect.GetComponentInParent<Canvas>();
            var view = canvas == null || canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
            var pointer = Pointer.current;
            if (pointer != null)
            {
                var at = pointer.position.ReadValue();
                if (RectTransformUtility.RectangleContainsScreenPoint(rect, at, view))
                    return at;
            }
            return RectTransformUtility.WorldToScreenPoint(view, rect.TransformPoint(rect.rect.center));
        }

        // A clear part does not draw: halos have their own material and would break the batch. The fill takes the pointer and the label
        // is always there: they stay.
        private static void Fade(Graphic target, Color color, float duration, bool instant, bool hide = true)
        {
            if (target == null)
                return;
            Tween.StopAll(target);
            if (!hide)
            {
                if (instant)
                    target.color = color;
                else
                    Tween.Color(target, color, duration, useUnscaledTime: true);
                return;
            }
            if (instant || !target.isActiveAndEnabled && color.a <= 0)
            {
                target.color = color;
                target.enabled = color.a > 0;
                return;
            }
            target.enabled = true;
            if (color.a > 0)
                Tween.Color(target, color, duration, useUnscaledTime: true);
            else
                Tween.Color(target, color, duration, useUnscaledTime: true).OnComplete(target, part => part.enabled = false);
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }
    }
}
