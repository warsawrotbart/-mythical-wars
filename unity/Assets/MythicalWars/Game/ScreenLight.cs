using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // How a screen is lit. Rects are in the coordinates of Ui.Rect: 1920×1080, origin at the top left.
    // Embers start at a random point of their area; an interval of 0 or less means none.
    internal struct ScreenLightStyle
    {
        public float Vignette;
        public Rect? Backlight;
        public Color BacklightColor;
        public float EmberEvery;
        public Rect EmberArea;
        public Vector2 EmberSpeedMin, EmberSpeedMax;
        public Vector2 EmberSize, EmberLife;
        public Color EmberColor;
        public float EmberGravity;
        public int Haze;
    }

    // The light of a screen: a warm light from behind, slow haze, embers rising, dark edges.
    // It runs on unscaled time; reduced motion is read every frame: no embers, the haze stands.
    internal sealed class ScreenLight : MonoBehaviour
    {
        private const float HazeWidth = 900, HazeHeight = 500;
        private const float HazeDrift = 60, HazeTurn = 24;
        private static readonly Color HazeColor = new Color(.78f, .7f, .63f, .06f);

        private ScreenLightStyle _style;
        private SparkLayer _embers;
        private RectTransform[] _haze;
        private Vector2[] _hazeHome;
        private float _drift;
        private float _nextEmber;

        public static ScreenLight Create(Transform parent, ScreenLightStyle style)
        {
            var light = Ui.Rect("ScreenLight", parent, 0, 0, Ui.Width, Ui.Height).gameObject.AddComponent<ScreenLight>();
            light._style = style;
            if (style.Backlight is Rect back)
                Ui.Light("Backlight", light.transform, EffectSprites.Dot, style.BacklightColor, back.x, back.y, back.width, back.height);
            light._haze = new RectTransform[Mathf.Max(0, style.Haze)];
            light._hazeHome = new Vector2[light._haze.Length];
            for (var i = 0; i < light._haze.Length; i++)
            {
                // Spread over the lower half of the screen.
                var x = Ui.Width * (i + 1) / (light._haze.Length + 1) - HazeWidth / 2;
                var y = Ui.Height * .62f - HazeHeight / 2 + (i % 2 == 0 ? 0 : 80);
                var puff = Ui.Panel("Haze", light.transform, EffectSprites.Smoke, HazeColor, x, y, HazeWidth, HazeHeight).rectTransform;
                light._haze[i] = puff;
                light._hazeHome[i] = puff.anchoredPosition;
            }
            if (style.Vignette > 0)
                Ui.Panel("Vignette", light.transform, EffectSprites.Edge, new Color(0, 0, 0, style.Vignette), 0, 0, Ui.Width, Ui.Height);
            if (style.EmberEvery > 0)
                light._embers = SparkLayer.Create(light.transform, unscaled: true);
            light.Update();
            return light;
        }

        private void Update()
        {
            var still = GameSettings.ReducedMotion;
            if (_embers != null)
            {
                // Embers already in the air are hidden while motion is reduced and go on when it is back.
                _embers.enabled = !still;
                if (!still)
                    Ember();
            }
            if (still)
                return;
            _drift += Time.unscaledDeltaTime;
            for (var i = 0; i < _haze.Length; i++)
            {
                // There and back in HazeTurn, every other puff the other way.
                var share = Mathf.PingPong(_drift / HazeTurn, 1);
                var offset = Mathf.Lerp(-HazeDrift, HazeDrift, (1 - Mathf.Cos(Mathf.PI * share)) / 2);
                _haze[i].anchoredPosition = _hazeHome[i] + new Vector2(i % 2 == 0 ? offset : -offset, 0);
            }
        }

        private void Ember()
        {
            _nextEmber -= Time.unscaledDeltaTime;
            if (_nextEmber > 0)
                return;
            _nextEmber = _style.EmberEvery;
            var area = _style.EmberArea;
            var at = new Vector2(Random.Range(area.xMin, area.xMax), -Random.Range(area.yMin, area.yMax));
            var speed = new Vector2(Random.Range(_style.EmberSpeedMin.x, _style.EmberSpeedMax.x), Random.Range(_style.EmberSpeedMin.y, _style.EmberSpeedMax.y));
            _embers.Add(at, speed, Random.Range(_style.EmberSize.x, _style.EmberSize.y), Random.Range(_style.EmberLife.x, _style.EmberLife.y),
                _style.EmberColor, _style.EmberGravity);
        }
    }
}
