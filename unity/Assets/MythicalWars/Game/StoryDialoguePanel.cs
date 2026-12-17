using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    public sealed class StoryDialoguePanel
    {
        private readonly CanvasGroup _group;
        private readonly TextMeshProUGUI _speaker;
        private readonly TextMeshProUGUI _text;
        private readonly Button _next;
        private readonly WarriorIntro _intro;
        private bool _pressed;
        private float _nextPress;

        internal StoryDialoguePanel(RectTransform stage, RectTransform prefab, Texture2D[] art, WarriorIntro intro)
        {
            _intro = intro;
            var root = Object.Instantiate(prefab, stage, false);
            _group = root.GetComponent<CanvasGroup>();
            _speaker = root.Find("SpeakerContainer/SpeakerName").GetComponent<TextMeshProUGUI>();
            _text = root.Find("DialogueText").GetComponent<TextMeshProUGUI>();
            _next = root.Find("NextButton").GetComponent<Button>();
            var caption = _next.transform.Find("ButtonText").GetComponent<TextMeshProUGUI>();
            Ui.ApplyBodyFont(_speaker);
            Ui.ApplyBodyFont(_text);
            Ui.ApplyBodyFont(caption);
            caption.text = CardLocalization.Text("Далее", "Далей", "Dalej", "Next");
            _next.GetComponent<StoryDialogueButtonArt>().Setup(_next.GetComponent<RawImage>(), art[5], art[6], art[7]);
            _next.onClick.AddListener(Press);
        }

        public static RectTransform BuildLayout(Transform stage, Texture2D[] art)
        {
            var root = Ui.Rect("DialoguePanel", stage, 40, 736, 1840, 320);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.interactable = false;

            var bodyCrop = new Rect(.005f, .28f, .99f, .44f);
            SlicedLayer("Background", root, art[0], bodyCrop, .9f);
            SlicedLayer("Frame", root, art[1], bodyCrop, 1);

            var corners = Ui.Rect("CornerOrnaments", root, 0, 0, 1840, 320);
            var cornerCrop = new Rect(.095f, .25f, .67f, .66f);
            Corner("TopLeft", 14, 14, false, false);
            Corner("TopRight", 1764, 14, true, false);
            Corner("BottomLeft", 14, 244, false, true);
            Corner("BottomRight", 1764, 244, true, true);

            var header = Ui.Rect("SpeakerContainer", root, 92, 23, 1656, 70);
            Layer("SpeakerOrnament", header, art[3], new Rect(.16f, .17f, .68f, .67f), 0, 8, 39, 39);
            Ui.Text("SpeakerName", header, "", 44, 58, 0, 1500, 54, Ui.Gold, TextAlignmentOptions.Left, outlined: false);
            Layer("NameDivider", header, art[4], new Rect(.01f, .47f, .85f, .06f), 0, 59, 1656, 10);
            Ui.Text("DialogueText", root, "", 36, 92, 106, 1656, 114, Ui.Pale, TextAlignmentOptions.TopLeft, outlined: false).richText = false;

            var button = Layer("NextButton", root, art[5], new Rect(.045f, .21f, .91f, .58f), 1448, 217, 300, 85);
            button.raycastTarget = true;
            var next = button.gameObject.AddComponent<Button>();
            next.targetGraphic = button;
            next.transition = Selectable.Transition.None;
            button.gameObject.AddComponent<StoryDialogueButtonArt>();
            Ui.Text("ButtonText", button.transform, "", 34, 18, 8, 264, 69, Ui.Gold, outlined: false);
            return root;

            void Corner(string name, int x, int y, bool mirrorX, bool mirrorY)
            {
                var uv = cornerCrop;
                if (mirrorX) { uv.x += uv.width; uv.width = -uv.width; }
                if (mirrorY) { uv.y += uv.height; uv.height = -uv.height; }
                Layer(name, corners, art[2], uv, x, y, 62, 62);
            }
        }

        public IEnumerator Fade(float alpha, float seconds)
        {
            _group.interactable = false;
            var start = _group.alpha;
            for (float time = 0; time < seconds; time += Time.unscaledDeltaTime)
            {
                if (_intro.ConsumePress())
                    time = Mathf.Max(time, seconds - .12f);
                _group.alpha = Mathf.Lerp(start, alpha, time / seconds);
                yield return null;
            }
            _group.alpha = alpha;
            _group.interactable = alpha > 0;
        }

        internal IEnumerator Play(StoryDialogueDatabase.Line line, float charactersPerSecond, float? revealSeconds)
        {
            _pressed = false;
            _speaker.text = line.Speaker;
            _text.maxVisibleCharacters = 0;
            _text.text = line.Text;
            _text.ForceMeshUpdate();
            if (revealSeconds.HasValue)
                yield return Fade(1, revealSeconds.Value);

            _nextPress = Time.unscaledTime + .15f;
            int total = _text.textInfo.characterCount;
            float elapsed = 0;
            while (_text.maxVisibleCharacters < total && !_pressed)
            {
                ReadBackgroundPress();
                if (_pressed)
                    break;
                _text.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(elapsed * charactersPerSecond));
                elapsed += Time.unscaledDeltaTime;
                if (_text.maxVisibleCharacters < total)
                    yield return null;
            }

            _pressed = false;
            _text.maxVisibleCharacters = total;
            while (!_pressed)
            {
                yield return null;
                ReadBackgroundPress();
            }
        }

        private void Press()
        {
            if (Time.unscaledTime < _nextPress)
                return;
            _nextPress = Time.unscaledTime + .15f;
            _pressed = true;
        }

        private void ReadBackgroundPress()
        {
            if (!_intro.ConsumePress())
                return;

            var canvas = _next.GetComponentInParent<Canvas>();
            if (!RectTransformUtility.RectangleContainsScreenPoint(
                (RectTransform)_next.transform, _intro.PressPosition, canvas.worldCamera))
                Press();
        }

        // Keep the bevel corners at their source proportions while the center fills the panel.
        private static void SlicedLayer(string name, Transform parent, Texture2D texture, Rect crop, float alpha)
        {
            var root = Ui.Rect(name, parent, 0, 0, 1840, 320);
            int[] x = { 0, 48, 1792, 1840 };
            int[] y = { 0, 48, 272, 320 };
            float u = 48f / texture.width;
            float v = 48f / texture.height;
            float[] left = { crop.xMin, crop.xMin + u, crop.xMax - u, crop.xMax };
            float[] top = { crop.yMax, crop.yMax - v, crop.yMin + v, crop.yMin };
            for (int row = 0; row < 3; row++)
            for (int column = 0; column < 3; column++)
            {
                var uv = Rect.MinMaxRect(left[column], top[row + 1], left[column + 1], top[row]);
                var image = Layer($"Slice{row}{column}", root, texture, uv,
                    x[column], y[row], x[column + 1] - x[column], y[row + 1] - y[row]);
                image.color = new Color(1, 1, 1, alpha);
            }
        }

        private static RawImage Layer(string name, Transform parent, Texture2D texture, Rect crop, int x, int y, int w, int h)
        {
            var image = Ui.Rect(name, parent, x, y, w, h).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.texture = texture;
            image.uvRect = crop;
            return image;
        }
    }
}
