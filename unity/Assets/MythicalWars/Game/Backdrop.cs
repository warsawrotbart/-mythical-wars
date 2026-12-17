using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // The background of the menus: pictures slowly replace each other, ash drifts by.
    internal sealed class Backdrop : MonoBehaviour
    {
        private const float Hold = 9;
        private const float Fade = 2.5f;

        private static readonly string[] Pictures = { "Menu/necromancer", "Menu/rider", "Menu/prince" };
        private static int _first;

        private readonly Image[] _images = new Image[Pictures.Length];
        private SparkLayer _sparks;
        private float _nextSpark;
        private float _nextPicture = Hold;
        private int _shown;

        public static void Create(RectTransform stage, BattleArt art, bool menu = false)
        {
            Ui.Panel("Black", stage, null, new Color32(10, 9, 9, 255), 0, 0, Ui.Width, Ui.Height);
            var backdrop = Ui.Rect("Backdrop", stage, 0, 0, Ui.Width, Ui.Height).gameObject.AddComponent<Backdrop>();
            backdrop._shown = _first++ % Pictures.Length;
            for (var i = 0; i < Pictures.Length; i++)
            {
                var image = Ui.Image(Pictures[i], backdrop.transform, art[Pictures[i]], menu ? 557 : 760, menu ? -181 : -40, menu ? 1555 : 1160, menu ? 1555 : 1160);
                image.color = new Color(1, 1, 1, i == backdrop._shown ? 1 : 0);
                backdrop._images[i] = image;
                if (!GameSettings.ReducedMotion)
                    Tween.Scale(image.rectTransform, 1.07f, 18, Ease.InOutSine, -1, CycleMode.Yoyo, useUnscaledTime: true);
            }
            if (menu)
            {
                Ui.Panel("Left", stage, null, new Color32(10, 9, 9, 255), 0, 0, 560, Ui.Height);
                Ui.Panel("Shade", stage, EffectSprites.Shade, new Color32(10, 9, 9, 255), 559, 0, 360, Ui.Height);
                if (!GameSettings.ReducedMotion)
                {
                    var group = backdrop.gameObject.AddComponent<CanvasGroup>();
                    group.alpha = 0;
                    Tween.Alpha(group, 1, 1.1f, useUnscaledTime: true);
                }
            }
            else
            {
                Ui.Panel("Left", stage, null, new Color32(10, 9, 9, 255), 0, 0, 770, Ui.Height);
                Ui.Panel("Shade", stage, EffectSprites.Shade, new Color32(10, 9, 9, 255), 760, 0, 620, Ui.Height);
            }
            backdrop._sparks = SparkLayer.Create(stage);
        }

        private void Update()
        {
            _nextPicture -= Time.unscaledDeltaTime;
            if (_nextPicture <= 0)
            {
                _nextPicture = Hold + Fade;
                var next = (_shown + 1) % Pictures.Length;
                Tween.Alpha(_images[_shown], 0, Fade, useUnscaledTime: true);
                Tween.Alpha(_images[next], 1, Fade, useUnscaledTime: true);
                _shown = next;
            }
            _nextSpark -= Time.unscaledDeltaTime;
            if (_nextSpark > 0)
                return;
            _nextSpark = .16f;
            _sparks.Add(new Vector2(Random.Range(500, Ui.Width), -Ui.Height - 10), new Vector2(Random.Range(-70, 20), Random.Range(90, 220)),
                Random.Range(4f, 10f), Random.Range(5f, 9f), new Color(.75f, Random.Range(.5f, .66f), .45f, .5f), -40);
        }
    }
}
