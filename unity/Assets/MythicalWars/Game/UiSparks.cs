using UnityEngine;

namespace MythicalWars.Game
{
    // Sparks of a pressed button: one layer over the whole root canvas, on unscaled time.
    internal static class UiSparks
    {
        private const float SpeedMin = 60, SpeedMax = 140, Gravity = 120;

        private static SparkLayer _layer;

        public static void Burst(Transform from, Vector2 screenPoint, Color color, int count = 6)
        {
            if (GameSettings.ReducedMotion)
                return;
            var canvas = from.GetComponentInParent<Canvas>();
            if (canvas == null)
                return;
            canvas = canvas.rootCanvas;
            if (_layer == null || _layer.canvas == null || _layer.canvas.rootCanvas != canvas)
                _layer = Create(canvas);
            var rect = _layer.rectTransform;
            // Above the windows for the time of the burst.
            rect.SetAsLastSibling();
            var view = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPoint, view, out var local))
                return;
            var at = local + new Vector2(Ui.Width / 2, -Ui.Height / 2);
            for (var i = 0; i < count; i++)
            {
                // Mostly up and to the sides.
                var angle = Random.Range(20f, 160f) * Mathf.Deg2Rad;
                var velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(SpeedMin, SpeedMax);
                _layer.Add(at, velocity, Random.Range(6f, 11f), Motion.Spark, color, Gravity);
            }
        }

        // The size of the stage, in the middle of the canvas, as the stage is.
        private static SparkLayer Create(Canvas canvas)
        {
            var layer = SparkLayer.Create(canvas.transform, unscaled: true);
            layer.name = "Interface Sparks";
            var rect = layer.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            return layer;
        }
    }
}
