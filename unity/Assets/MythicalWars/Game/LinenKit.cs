using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace MythicalWars.Game
{
    internal static class LinenKit
    {
        internal enum Symbol { Camp, Stories, Center, Deck }

        internal static Button NavigationButton(Transform parent, Symbol symbol, Rect bounds,
            string caption, string hint, Action click)
        {
            var button = ActionButton(parent, caption, bounds, click);
            var label = (RectTransform)button.transform.Find("Label");
            label.sizeDelta = new Vector2(bounds.width - 80, bounds.height);
            Ui.Place(label, 68, 0);
            var icon = Ui.Rect("Icon", button.transform, 12, (bounds.height - 52) / 2, 52, 52)
                .gameObject.AddComponent<RawImage>();
            icon.texture = Resources.Load<Texture2D>("UI/Navigation");
            icon.raycastTarget = false;
            // A narrow transparent gap separates the two rows at 48% from the top.
            int index = (int)symbol;
            icon.uvRect = new Rect(index % 2 * .5f, index < 2 ? .52f : 0, .5f, index < 2 ? .48f : .52f);
            var tooltip = button.gameObject.AddComponent<LinenHint>();
            tooltip.Bind(hint);
            return button;
        }

        internal static Slider Percentage(Transform parent, Rect bounds, int initial, Action<int> changed)
        {
            var area = Ui.Panel("Percentage", parent, null, Color.clear, bounds.x, bounds.y,
                bounds.width, bounds.height, true).rectTransform;
            var track = Ui.Panel("Track", area, null, Oak, 12, bounds.height / 2 - 5, bounds.width - 24, 10);
            var fill = Ui.Panel("Fill", track.transform, null, Ui.Gold, 0, 0, 0, 10);
            var rail = Ui.Rect("Rail", area, 12, bounds.height / 2, bounds.width - 24, 0);
            var thumb = Ui.Image("Handle", rail, EffectSprites.Disc, -12, -12, 24, 24, true);
            thumb.color = Cream;
            var slider = area.gameObject.AddComponent<Slider>();
            slider.targetGraphic = thumb;
            slider.handleRect = thumb.rectTransform;
            slider.fillRect = fill.rectTransform;
            slider.wholeNumbers = true;
            slider.maxValue = 100;
            slider.SetValueWithoutNotify(initial);
            slider.onValueChanged.AddListener(value => changed(Mathf.RoundToInt(value)));
            return slider;
        }

        internal static Toggle Check(Transform parent, Rect bounds, string caption, bool initial, Action<bool> changed)
        {
            var area = Ui.Panel("Check", parent, null, Color.clear, bounds.x, bounds.y, bounds.width, bounds.height, true);
            var box = Ui.Panel("Box", area.transform, null, Oak, 0, (bounds.height - 38) / 2, 38, 38);
            Ui.Frame(box.transform, 38, 38);
            var mark = Ui.Panel("Mark", box.transform, null, Ui.Gold, 10, 10, 18, 18);
            mark.transform.localRotation = Quaternion.Euler(0, 0, 45);
            Ui.Text("Caption", area.transform, caption, 30, 50, 0, bounds.width - 50, bounds.height,
                Cream, TextAlignmentOptions.Left, false);
            var toggle = area.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            toggle.graphic = mark;
            toggle.toggleTransition = Toggle.ToggleTransition.None;
            toggle.SetIsOnWithoutNotify(initial);
            toggle.onValueChanged.AddListener(value => changed(value));
            return toggle;
        }

        internal static readonly Color Ink = new Color32(38, 21, 14, 255);
        internal static readonly Color Cream = new Color32(255, 239, 209, 255);
        internal static readonly Color Wine = new Color32(104, 23, 28, 255);
        private static readonly Color Oak = new Color32(60, 42, 33, 255);
        private static readonly Color Slate = new Color32(39, 61, 64, 255);

        // Content coordinates exclude the wooden fittings and side margins.
        internal static RectTransform Sheet(Transform parent, float x, float y, float width = 660)
        {
            var texture = Resources.Load<Texture2D>("UI/Linen");
            if (!texture)
                throw new InvalidOperationException("Missing UI/Linen");
            var height = width * 1.5f;
            var root = Ui.Rect("Linen", parent, x, y, width, height);
            var cloth = root.gameObject.AddComponent<RawImage>();
            cloth.texture = texture;
            cloth.raycastTarget = false;
            return Ui.Rect("Content", root, width * .06f, height * .11f, width * .88f, height * .86f);
        }

        internal static TextMeshProUGUI Heading(Transform parent, string title, Rect bounds)
        {
            var label = Ui.Title("Heading", parent, title, 58, bounds.x, bounds.y, bounds.width, bounds.height, Ink);
            label.enableVertexGradient = false;
            label.fontSharedMaterial = label.font.material;
            return label;
        }

        internal static Button ActionButton(Transform parent, string caption, Rect bounds, Action click, bool primary = false)
        {
            var surface = Ui.Panel("Action", parent, null, Color.white, bounds.x, bounds.y, bounds.width, bounds.height, true);
            var button = surface.gameObject.AddComponent<Button>();
            button.targetGraphic = surface;
            button.onClick.AddListener(() => click());
            Style(button, primary ? Wine : Oak);
            Ui.Frame(surface.transform, bounds.width, bounds.height);
            Ui.Text("Label", surface.transform, caption, 33, 12, 0, bounds.width - 24, bounds.height, Cream, outlined: false);
            return button;
        }

        private static void Style(Button button, Color fill)
        {
            var colors = ColorBlock.defaultColorBlock;
            colors.normalColor = fill;
            colors.highlightedColor = Color.Lerp(fill, Cream, .16f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = Color.Lerp(fill, Color.black, .35f);
            colors.disabledColor = new Color32(95, 88, 79, 255);
            colors.fadeDuration = GameSettings.ReducedMotion ? 0 : .12f;
            button.colors = colors;
        }

        internal static void SelectTab(Button tab, bool active)
        {
            Style(tab, active ? Wine : Slate);
            var mark = tab.transform.Find("Selection");
            if (!mark)
            {
                var size = ((RectTransform)tab.transform).sizeDelta;
                mark = Ui.Panel("Selection", tab.transform, null, Ui.Gold, 0, size.y - 4, size.x, 4).transform;
            }
            mark.gameObject.SetActive(active);
        }

        internal static void Confirm(RectTransform stage, string title, string body, string accept, string cancel, Action onAccept)
        {
            var shade = Ui.Panel("Modal", stage, null, new Color(0, 0, 0, .66f), 0, 0, Ui.Width, Ui.Height, true);
            var panel = Ui.Rect("Window", shade.transform, (Ui.Width - 820) / 2, (Ui.Height - 410) / 2, 820, 410);
            var cloth = panel.gameObject.AddComponent<RawImage>();
            cloth.texture = Resources.Load<Texture2D>("UI/Linen");
            cloth.uvRect = new Rect(.07f, .22f, .86f, .29f);
            Ui.Frame(panel, 820, 410);
            Heading(panel, title, new Rect(36, 34, 748, 90));
            Ui.Text("Body", panel, body, 34, 56, 128, 708, 130, Ink, outlined: false);
            void Close()
            {
                shade.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(shade.gameObject);
            }
            ActionButton(panel, cancel, new Rect(50, 286, 348, 78), Close);
            ActionButton(panel, accept, new Rect(422, 286, 348, 78), () =>
            {
                Close();
                onAccept();
            }, true);
            EscapeClose.Add(shade.gameObject, Close);
        }
    }
}
