using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // The background of the menus: pictures slowly replace each other in a warm light from behind, embers drift by.
    internal sealed class Backdrop : MonoBehaviour
    {
        private const float Hold = 9;
        private const float Fade = 2.5f;

        private static readonly string[] Pictures = { "Menu/necromancer", "Menu/rider", "Menu/prince" };
        private static int _first;

        private readonly Image[] _images = new Image[Pictures.Length];
        private float _nextPicture = Hold;
        private int _shown;

        public static void Create(RectTransform stage, BattleArt art)
        {
            Ui.Panel("Black", stage, null, new Color32(10, 9, 9, 255), 0, 0, Ui.Width, Ui.Height);
            var backdrop = Ui.Rect("Backdrop", stage, 0, 0, Ui.Width, Ui.Height).gameObject.AddComponent<Backdrop>();
            backdrop._shown = _first++ % Pictures.Length;
            for (var i = 0; i < Pictures.Length; i++)
            {
                var image = Ui.Image(Pictures[i], backdrop.transform, art[Pictures[i]], 760, -40, 1160, 1160);
                image.color = new Color(1, 1, 1, i == backdrop._shown ? 1 : 0);
                backdrop._images[i] = image;
                if (!GameSettings.ReducedMotion)
                    Tween.Scale(image.rectTransform, 1.07f, 18, Ease.InOutSine, -1, CycleMode.Yoyo, useUnscaledTime: true);
            }
            Ui.Panel("Left", stage, null, new Color32(10, 9, 9, 255), 0, 0, 770, Ui.Height);
            Ui.Panel("Shade", stage, EffectSprites.Shade, new Color32(10, 9, 9, 255), 760, 0, 620, Ui.Height);
            // The embers keep the numbers of the old ash; their green varied .5–.66, one colour takes the middle.
            ScreenLight.Create(stage, new ScreenLightStyle
            {
                Vignette = .5f,
                Backlight = new Rect(700, 100, 800, 800),
                BacklightColor = new Color(1, .67f, .31f, .15f),
                EmberEvery = .16f,
                EmberArea = new Rect(500, Ui.Height + 10, Ui.Width - 500, 0),
                EmberSpeedMin = new Vector2(-70, 90),
                EmberSpeedMax = new Vector2(20, 220),
                EmberSize = new Vector2(4, 10),
                EmberLife = new Vector2(5, 9),
                EmberColor = new Color(.75f, .58f, .45f, .5f),
                EmberGravity = -40,
                Haze = 2
            });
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
        }
    }
}
