using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    internal sealed class MapAmbience : MonoBehaviour
    {
        private struct Drift
        {
            public Image Image;
            public Vector2 Origin;
            public Vector2 Travel;
            public Vector2 Size;
            public Color Tint;
            public float Duration;
            public float Phase;
            public float Growth;
        }

        private struct Bird
        {
            public RectTransform Body;
            public RectTransform Left;
            public RectTransform Right;
            public Vector2 Origin;
            public float Phase;
        }

        private readonly List<Drift> _drifts = new List<Drift>();
        private readonly List<Bird> _birds = new List<Bird>();
        private float _elapsed;

        public static void Create(RectTransform parent, float width, float height)
        {
            if (GameSettings.ReducedMotion)
                return;
            var layer = Ui.Rect("MapAmbience", parent, 0, 0, width, height);
            var view = layer.gameObject.AddComponent<MapAmbience>();
            Vector2 At(float x, float y) => new Vector2(x * width, y * height);

            for (int i = 0; i < 6; i++)
                view.AddDrift(EffectSprites.Smoke, At(.5226f, .4398f), new Vector2(70, -99), new Vector2(16, 20),
                    new Color32(120, 110, 102, 188), 4.5f, i / 6f, 2.8f);

            foreach (var chimney in new[] { At(.563f, .574f), At(.368f, .128f), At(.639f, .169f) })
                for (int i = 0; i < 4; i++)
                    view.AddDrift(EffectSprites.Smoke, chimney, new Vector2(63, -87), new Vector2(32, 29),
                        new Color32(243, 229, 207, 159), 5.2f, i / 4f, 1.8f);

            var clouds = new[] { At(.04f, .11f), At(.44f, .14f), At(.82f, .09f),
                At(.25f, .42f), At(.62f, .57f), At(.04f, .71f), At(.78f, .77f), At(.34f, .86f) };
            for (int i = 0; i < clouds.Length; i++)
                view.AddDrift(EffectSprites.Smoke, clouds[i], new Vector2(360, -34), new Vector2(170, 61),
                    new Color32(255, 242, 219, 94), 39 + i * 2, i * .29f, .32f);

            var water = new[] { At(.188f, .315f), At(.370f, .267f), At(.499f, .300f),
                At(.647f, .321f), At(.800f, .294f), At(.968f, .242f), At(.397f, .729f),
                At(.360f, .847f), At(.146f, .682f), At(.120f, .814f) };
            for (int i = 0; i < water.Length; i++)
                for (int j = 0; j < 3; j++)
                    view.AddDrift(EffectSprites.Line, water[i] + new Vector2(j * 14, j * 7), new Vector2(31, 6),
                        new Vector2(32 + j * 9, 2), new Color32(255, 239, 207, 155), 2.8f, i * .17f + j * .23f, .18f);

            for (int i = 0; i < 7; i++)
                view.AddDrift(EffectSprites.Line, At(.271f, .400f + i * .008f), new Vector2(172, 14),
                    new Vector2(37, 2), new Color32(255, 237, 197, 138), 2.6f, i * .19f, .1f);

            foreach (var origin in new[] { At(.08f, .27f), At(.49f, .34f), At(.68f, .72f), At(.25f, .68f) })
                for (int i = 0; i < 3; i++)
                    view.AddBird(origin + new Vector2(i * -27, i * 9), i * .035f + origin.x / width);

            view.Render();
        }

        private void AddDrift(Sprite sprite, Vector2 origin, Vector2 travel, Vector2 size,
            Color tint, float duration, float phase, float growth)
        {
            var image = Ui.Panel("Drift", transform, sprite, tint, 0, 0, size.x, size.y);
            _drifts.Add(new Drift { Image = image, Origin = origin, Travel = travel, Size = size,
                Tint = tint, Duration = duration, Phase = phase, Growth = growth });
        }

        private void AddBird(Vector2 origin, float phase)
        {
            var ink = new Color32(53, 42, 30, 210);
            var body = Ui.Rect("Bird", transform, 0, 0, 18, 8);
            var left = Ui.Panel("LeftWing", body, EffectSprites.Line, ink, 0, 2, 10, 3).rectTransform;
            var right = Ui.Panel("RightWing", body, EffectSprites.Line, ink, 8, 2, 10, 3).rectTransform;
            _birds.Add(new Bird { Body = body, Left = left, Right = right, Origin = origin, Phase = phase });
        }

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            Render();
        }

        private void Render()
        {
            foreach (var item in _drifts)
            {
                float t = Mathf.Repeat(_elapsed / item.Duration + item.Phase, 1);
                var color = item.Tint;
                color.a *= Mathf.Sin(t * Mathf.PI);
                item.Image.color = color;
                var rect = item.Image.rectTransform;
                rect.sizeDelta = item.Size * (1 + t * item.Growth);
                var at = item.Origin + item.Travel * t - rect.sizeDelta / 2;
                Ui.Place(rect, at.x, at.y);
            }

            foreach (var bird in _birds)
            {
                float flight = Mathf.Repeat(_elapsed / 20 + bird.Phase, 1);
                float flap = 12 + 25 * Mathf.Sin(_elapsed * 10 + bird.Phase * 20);
                var at = bird.Origin + new Vector2(flight * 480, -flight * 76 + Mathf.Sin(flight * 12) * 13);
                bird.Body.localScale = Vector3.one * Mathf.Clamp01(Mathf.Sin(flight * Mathf.PI) * 4);
                Ui.Place(bird.Body, at.x, at.y);
                bird.Left.localRotation = Quaternion.Euler(0, 0, -flap);
                bird.Right.localRotation = Quaternion.Euler(0, 0, flap);
            }
        }
    }
}

