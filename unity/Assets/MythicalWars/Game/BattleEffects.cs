using System.Collections;
using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // Sparks, numbers and banners over the table. Positions are anchored positions of the stage.
    internal sealed class BattleEffects
    {
        public static readonly Color Harm = new Color(.62f, .1f, .06f);
        public static readonly Color Life = new Color(.45f, .62f, .36f);
        public static readonly Color Might = new Color(.86f, .66f, .34f);
        public static readonly Color Ash = new Color(.34f, .31f, .3f);
        public static readonly Color Magic = new Color(.45f, .5f, .68f);

        private readonly RectTransform _shaken;
        private readonly SparkLayer _sparks;

        public BattleEffects(RectTransform layer, RectTransform shaken)
        {
            Layer = layer;
            _shaken = shaken;
            _sparks = SparkLayer.Create(layer);
        }

        public RectTransform Layer { get; }

        public void Number(Vector2 at, string text, Color color)
        {
            var rect = Ui.Rect("Number", Layer, 0, 0, 200, 160);
            rect.anchoredPosition = at;
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            Ui.Panel("Stain", rect, EffectSprites.Dot, new Color(color.r * .4f, color.g * .4f, color.b * .4f, .95f), -20, -10, 240, 180);
            Ui.Text("Value", rect, text, 78, 0, 30, 200, 100, Color.Lerp(color, Ui.Pale, .72f));
            Tween.Alpha(group, 0, .4f, startDelay: Motion.Numbers - .4f).OnComplete(rect.gameObject, Object.Destroy);
            if (GameSettings.ReducedMotion)
                return;
            rect.localScale = Vector3.one * 1.45f;
            Tween.Scale(rect, 1, .22f, Ease.OutCubic);
            Tween.UIAnchoredPosition(rect, at + new Vector2(0, 26), Motion.Numbers, Ease.OutQuad);
        }

        // A blade crosses the target.
        public void Slash(Vector2 at)
        {
            if (GameSettings.ReducedMotion)
                return;
            var slash = Ui.Panel("Slash", Layer, EffectSprites.Line, new Color(1, .93f, .82f, .95f), 0, 0, 230, 7);
            slash.rectTransform.anchoredPosition = at;
            slash.rectTransform.localRotation = Quaternion.Euler(0, 0, Random.Range(25, 65) * (Random.value < .5f ? 1 : -1));
            slash.rectTransform.localScale = new Vector3(.2f, 1, 1);
            Tween.ScaleX(slash.rectTransform, 1, .12f, Ease.OutCubic);
            Tween.Alpha(slash, 0, .28f, Ease.InQuad).OnComplete(slash.gameObject, Object.Destroy);
        }

        public void Burst(Vector2 at, Color color, int count, float speed, float size, float gravity = 500)
        {
            for (var i = 0; i < count; i++)
            {
                var direction = (Vector2)(Quaternion.Euler(0, 0, Random.Range(0, 360)) * Vector2.right);
                _sparks.Add(at + direction * 10, direction * Random.Range(speed * .3f, speed), Random.Range(size * .5f, size), Random.Range(.35f, .8f),
                    Vary(color), gravity);
            }
        }

        public void Rise(Vector2 at, Color color, int count)
        {
            for (var i = 0; i < count; i++)
                _sparks.Add(at + new Vector2(Random.Range(-60, 60), Random.Range(-70, 30)), new Vector2(Random.Range(-15, 15), Random.Range(60, 240)),
                    Random.Range(10, 24), Random.Range(.5f, 1.1f), Vary(color), -60);
        }

        private static Color Vary(Color color)
        {
            return Color.Lerp(color, new Color(1, .85f, .6f, color.a), Random.Range(0, .22f));
        }

        public void Ring(Vector2 at, Color color, float size, float duration = .45f)
        {
            if (GameSettings.ReducedMotion)
                return;
            var ring = Ui.Panel("Ring", Layer, EffectSprites.Ring, color, 0, 0, size, size);
            ring.rectTransform.anchoredPosition = at;
            ring.rectTransform.localScale = Vector3.one * .2f;
            Tween.Scale(ring.rectTransform, 1, duration, Ease.OutCubic);
            Tween.Alpha(ring, 0, duration, Ease.InQuad).OnComplete(ring.gameObject, Object.Destroy);
        }

        public void Flash(Vector2 at, Color color, float size, float duration = .3f)
        {
            var flash = Ui.Panel("Flash", Layer, EffectSprites.Dot, color, 0, 0, size, size);
            flash.rectTransform.anchoredPosition = at;
            Tween.Alpha(flash, 0, duration, Ease.OutQuad).OnComplete(flash.gameObject, Object.Destroy);
        }

        public void Shake(float strength)
        {
            if (GameSettings.ReducedMotion || strength <= 0)
                return;
            Tween.StopAll(_shaken);
            _shaken.localPosition = Vector3.zero;
            Tween.ShakeLocalPosition(_shaken, new Vector3(strength, strength), .3f, 22);
        }

        public IEnumerator Bolt(Vector2 from, Vector2 to, Color color)
        {
            if (GameSettings.ReducedMotion)
                yield break;
            var bolt = Ui.Panel("Bolt", Layer, EffectSprites.Dot, color, 0, 0, 120, 120);
            Ui.Panel("Core", bolt.transform, EffectSprites.Dot, Color.white, 30, 30, 60, 60);
            var middle = (from + to) / 2 + Vector2.Perpendicular(to - from).normalized * 80;
            for (var time = 0f; time < Motion.Bolt; time += Time.deltaTime)
            {
                var share = time / Motion.Bolt;
                share *= share;
                var at = Vector2.Lerp(Vector2.Lerp(from, middle, share), Vector2.Lerp(middle, to, share), share);
                bolt.rectTransform.anchoredPosition = at;
                for (var i = 0; i < 3; i++)
                    _sparks.Add(at + Random.insideUnitCircle * 14, Random.insideUnitCircle * 60, Random.Range(14, 34), Random.Range(.2f, .45f), Vary(color));
                yield return null;
            }
            Object.Destroy(bolt.gameObject);
            Ring(to, color, 260);
            Burst(to, color, 18, 420, 26);
        }

        public IEnumerator Banner(string text, Color color, float hold)
        {
            var rect = Ui.Rect("Banner", Layer, 0, 430, Ui.Width, 190);
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            Ui.Panel("Band", rect, EffectSprites.Line, new Color(.03f, .025f, .02f, .97f), -300, 0, Ui.Width + 600, 190);
            var top = Ui.Line(rect, 260, 6, 1400);
            var bottom = Ui.Line(rect, 260, 181, 1400);
            var label = Ui.Title("Text", rect, text, 96, 160, 30, 1600, 130, color);
            group.alpha = 0;
            Tween.Alpha(group, 1, .25f);
            if (!GameSettings.ReducedMotion)
            {
                Tween.Custom(26f, 10f, .7f, value => label.characterSpacing = value, Ease.OutCubic);
                foreach (var line in new[] { top, bottom })
                {
                    line.rectTransform.localScale = new Vector3(.1f, 1, 1);
                    Tween.ScaleX(line.rectTransform, 1, .5f, Ease.OutCubic);
                }
            }
            yield return new WaitForSeconds(hold);
            Tween.Alpha(group, 0, .3f).OnComplete(rect.gameObject, Object.Destroy);
        }

        // Moves a card in a straight line, turning it face up on the way when it is flipped.
        public IEnumerator Fly(CardView card, Vector2 to, float scale, float duration, bool flip = false)
        {
            var rect = card.Rect;
            Tween.StopAll(rect);
            var from = rect.anchoredPosition;
            var startScale = rect.localScale.y;
            var startAngle = rect.localRotation;
            for (var time = 0f; !GameSettings.ReducedMotion && time < duration; time += Time.deltaTime)
            {
                var share = Mathf.SmoothStep(0, 1, time / duration);
                rect.anchoredPosition = Vector2.Lerp(from, to, share);
                rect.localRotation = Quaternion.Slerp(startAngle, Quaternion.identity, share);
                var size = Mathf.Lerp(startScale, scale, share);
                rect.localScale = new Vector3(flip ? size * Mathf.Abs(Mathf.Cos(Mathf.PI * share)) : size, size, 1);
                if (flip && share > .5f)
                    card.TurnOver(false);
                yield return null;
            }
            rect.anchoredPosition = to;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one * scale;
            if (flip)
                card.TurnOver(false);
        }

        // The card burns out in its place.
        public void Dissolve(CardView card, Color color)
        {
            var group = card.gameObject.AddComponent<CanvasGroup>();
            var duration = .35f;
            Tween.Alpha(group, 0, duration).OnComplete(card.gameObject, Object.Destroy);
            var at = card.Rect.anchoredPosition;
            Flash(at, new Color(color.r, color.g, color.b, .7f), 420);
            if (GameSettings.ReducedMotion)
                return;
            Tween.Scale(card.Rect, card.Rect.localScale.y * 1.15f, duration);
            for (var i = 0; i < 30; i++)
                _sparks.Add(at + new Vector2(Random.Range(-90, 90), Random.Range(-130, 130)), new Vector2(Random.Range(-70, 70), Random.Range(30, 260)),
                    Random.Range(10, 26), Random.Range(.4f, .9f), Vary(color), -80);
        }
    }
}
