using System.Collections;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // Light, sparks, smoke, numbers and banners over the table. Positions are anchored positions of the stage.
    internal sealed class BattleEffects
    {
        public static readonly Color Harm = new Color(1, .2f, .12f);
        public static readonly Color Life = new Color(.4f, 1, .42f);
        public static readonly Color Might = new Color(1, .74f, .28f);
        public static readonly Color Ash = new Color(.16f, .14f, .13f);
        public static readonly Color Magic = new Color(.48f, .6f, 1);
        public static readonly Color Ember = new Color(1, .48f, .12f);

        private readonly RectTransform _shaken;
        private readonly SparkLayer _smoke;
        private readonly SparkLayer _sparks;

        public BattleEffects(RectTransform layer, RectTransform shaken)
        {
            Layer = layer;
            _shaken = shaken;
            _smoke = SparkLayer.Create(layer, true);
            _sparks = SparkLayer.Create(layer);
            // The largest shape is drawn before the battle, not in the middle of the first spell.
            _ = EffectSprites.Rune;
        }

        public RectTransform Layer { get; }

        private Image Light(string name, Sprite sprite, Color color, Vector2 at, float width, float height, bool blaze = true)
        {
            var light = Ui.Light(name, Layer, sprite, color, 0, 0, width, height, blaze);
            light.rectTransform.anchoredPosition = at;
            return light;
        }

        public void Number(Vector2 at, string text, Color color)
        {
            var rect = Ui.Rect("Number", Layer, 0, 0, 240, 170);
            rect.anchoredPosition = at;
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            Ui.Panel("Stain", rect, EffectSprites.Dot, new Color(color.r * .12f, color.g * .12f, color.b * .12f, .8f), -30, -25, 300, 220);
            Ui.Light("Shine", rect, EffectSprites.Dot, new Color(color.r, color.g, color.b, .45f), 0, -15, 240, 200);
            var value = Ui.Number("Value", rect, text, 104, 0, 22, 240, 126);
            var pale = Color.Lerp(color, Color.white, .82f);
            value.characterSpacing = 12;
            value.enableVertexGradient = true;
            value.colorGradient = new VertexGradient(pale, pale, color, color);
            Tween.Alpha(group, 0, .4f, startDelay: Motion.Numbers - .4f).OnComplete(rect.gameObject, Object.Destroy);
            if (GameSettings.ReducedMotion)
                return;
            rect.localScale = Vector3.one * 1.7f;
            Tween.Scale(rect, 1, .22f, Ease.OutCubic);
            Tween.UIAnchoredPosition(rect, at + new Vector2(Random.Range(-14, 14), 34), Motion.Numbers, Ease.OutQuad);
        }

        // A blade swings across the target.
        public void Slash(Vector2 at, Color color)
        {
            if (GameSettings.ReducedMotion)
                return;
            var angle = Random.Range(25, 65) * (Random.value < .5f ? 1 : -1);
            Cut(at, angle, new Color(color.r, color.g, color.b, .85f), 290);
            Cut(at, angle, Color.white, 250);
            Glint(at, Color.Lerp(color, Color.white, .5f), 300, .24f);
        }

        private void Cut(Vector2 at, float angle, Color color, float size)
        {
            // The arc is at the top of its picture: the picture is moved so that the arc crosses the target.
            var cut = Light("Slash", EffectSprites.Crescent, color, at, size, size);
            var rect = cut.rectTransform;
            rect.pivot = new Vector2(.5f, .93f);
            rect.anchoredPosition = at;
            rect.localRotation = Quaternion.Euler(0, 0, angle - 70);
            rect.localScale = Vector3.one * .85f;
            Tween.LocalRotation(rect, Quaternion.Euler(0, 0, angle + 70), .16f, Ease.OutCubic);
            Tween.Scale(rect, 1.12f, .26f, Ease.OutCubic);
            Tween.Alpha(cut, 0, .28f, Ease.InQuad).OnComplete(cut.gameObject, Object.Destroy);
        }

        // A star of light that flares up and goes out.
        public void Glint(Vector2 at, Color color, float size, float duration = .3f)
        {
            if (GameSettings.ReducedMotion)
                return;
            var glint = Light("Glint", EffectSprites.Star, color, at, size, size);
            glint.rectTransform.localRotation = Quaternion.Euler(0, 0, Random.Range(-25, 25));
            glint.rectTransform.localScale = Vector3.one * .35f;
            Tween.Scale(glint.rectTransform, 1, duration * .5f, Ease.OutCubic);
            Tween.Alpha(glint, 0, duration, Ease.InQuad).OnComplete(glint.gameObject, Object.Destroy);
        }

        public void Burst(Vector2 at, Color color, int count, float speed, float size, float gravity = 500)
        {
            if (GameSettings.ReducedMotion) return;
            for (var i = 0; i < count; i++)
            {
                var direction = (Vector2)(Quaternion.Euler(0, 0, Random.Range(0, 360)) * Vector2.right);
                _sparks.Add(at + direction * 10, direction * Random.Range(speed * .3f, speed), Random.Range(size * .4f, size), Random.Range(.35f, .8f),
                    Vary(color), gravity, .03f);
            }
        }

        internal void IceHit(Vector2 at)
        {
            var reduced = GameSettings.ReducedMotion;
            var ring = Light("Ice impact", EffectSprites.Ring, new Color(.48f, .8f, 1, .56f), at, 156, 156, false);
            ring.raycastTarget = false;
            Tween.Alpha(ring, 0, reduced ? .16f : .28f, Ease.OutQuad).OnComplete(ring.gameObject, Object.Destroy);
            if (reduced)
                return;

            ring.rectTransform.localScale = Vector3.one * .52f;
            Tween.Scale(ring.rectTransform, 1, .24f, Ease.OutCubic);
            var shards = EffectSprites.IceDebris;
            for (var i = 0; i < shards.Length; i++)
            {
                var angle = 22 + i * 87;
                var direction = (Vector2)(Quaternion.Euler(0, 0, angle) * Vector3.right);
                var rectSize = i % 2 == 0 ? 53 : 39;
                var shard = Light("Ice shard", shards[i], new Color(.65f, .86f, 1, .94f), at + direction * 18, rectSize, rectSize);
                shard.raycastTarget = false;
                var rect = shard.rectTransform;
                rect.localRotation = Quaternion.Euler(0, 0, angle - 30);
                rect.localScale = Vector3.one * .65f;
                Tween.UIAnchoredPosition(rect, at + direction * (67 + i * 6), .28f, Ease.OutCubic);
                Tween.Scale(rect, 1, .18f, Ease.OutCubic);
                Tween.Alpha(shard, 0, .30f, Ease.InQuad).OnComplete(shard.gameObject, Object.Destroy);
            }
        }

        public void Rise(Vector2 at, Color color, int count)
        {
            if (GameSettings.ReducedMotion) return;
            for (var i = 0; i < count; i++)
                _sparks.Add(at + new Vector2(Random.Range(-64, 64), Random.Range(-80, 40)), new Vector2(Random.Range(-15, 15), Random.Range(80, 280)),
                    Random.Range(8, 20), Random.Range(.5f, 1.1f), Vary(color), -60, .04f);
        }

        // Puffs that cover the picture: dust, ash, blood.
        public void Smoke(Vector2 at, Color color, int count, float speed, float size, float gravity = -50)
        {
            if (GameSettings.ReducedMotion) return;
            for (var i = 0; i < count; i++)
            {
                var direction = (Vector2)(Quaternion.Euler(0, 0, Random.Range(0, 360)) * Vector2.right);
                _smoke.Add(at + direction * 16, direction * Random.Range(speed * .3f, speed), Random.Range(size * .6f, size), Random.Range(.5f, 1.1f),
                    color, gravity, growth: 1.3f);
            }
        }

        private static Color Vary(Color color)
        {
            return Color.Lerp(color, new Color(1, .9f, .7f, color.a), Random.Range(0, .3f));
        }

        public void Ring(Vector2 at, Color color, float size, float duration = .45f)
        {
            if (GameSettings.ReducedMotion)
                return;
            var ring = Light("Ring", EffectSprites.Ring, color, at, size, size, false);
            ring.rectTransform.localScale = Vector3.one * .2f;
            Tween.Scale(ring.rectTransform, 1, duration, Ease.OutCubic);
            Tween.Alpha(ring, 0, duration, Ease.InQuad).OnComplete(ring.gameObject, Object.Destroy);
        }

        public void Flash(Vector2 at, Color color, float size, float duration = .3f)
        {
            var flash = Light("Flash", EffectSprites.Dot, color, at, size, size, false);
            Tween.Alpha(flash, 0, duration, Ease.OutQuad).OnComplete(flash.gameObject, Object.Destroy);
        }

        // Light falls on the place from above.
        public void Pillar(Vector2 at, Color color, float height = 520)
        {
            if (GameSettings.ReducedMotion)
                return;
            var beam = Light("Pillar", EffectSprites.Streak, new Color(color.r, color.g, color.b, .8f), at + new Vector2(0, height * .34f), height, 190);
            beam.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
            Tween.ScaleY(beam.rectTransform, 1.2f, .12f, .5f, Ease.OutCubic);
            Tween.Alpha(beam, 0, .5f, Ease.InQuad).OnComplete(beam.gameObject, Object.Destroy);
            var floor = Light("Floor", EffectSprites.Dot, new Color(color.r, color.g, color.b, .7f), at + new Vector2(0, -70), 330, 110);
            Tween.Alpha(floor, 0, .6f, Ease.InQuad).OnComplete(floor.gameObject, Object.Destroy);
        }

        // A circle of a spell turns and goes out.
        public RectTransform Rune(Vector2 at, Color color, float size, float duration)
        {
            if (GameSettings.ReducedMotion)
                return null;
            var rune = Light("Rune", EffectSprites.Rune, new Color(color.r, color.g, color.b, 0), at, size, size);
            var rect = rune.rectTransform;
            rect.localScale = Vector3.one * .55f;
            Tween.Scale(rect, 1, .3f, Ease.OutCubic);
            Tween.Custom(rect, 0f, 110f, duration, (turned, angle) => turned.localRotation = Quaternion.Euler(0, 0, angle), Ease.OutQuad);
            Tween.Alpha(rune, .9f, .15f);
            Tween.Alpha(rune, 0, .3f, startDelay: duration - .3f).OnComplete(rune.gameObject, Object.Destroy);
            return rect;
        }

        // Light and smoke where something lands or breaks.
        public void Blast(Vector2 at, Color color, float power = 1)
        {
            Flash(at, new Color(color.r, color.g, color.b, .8f), 340 * power, .35f);
            Glint(at, Color.Lerp(color, Color.white, .55f), 420 * power, .32f);
            Ring(at, color, 280 * power);
            Ring(at, new Color(1, 1, 1, .5f), 180 * power, .3f);
            Burst(at, color, (int)(22 * power), 460 * power, 24);
            Smoke(at, new Color(color.r * .25f, color.g * .25f, color.b * .25f, .55f), 6, 130, 110 * power);
        }

        // The edges of the screen flare up.
        public void Edge(Color color, float duration = .6f)
        {
            var edge = Ui.Panel("Edge", Layer, EffectSprites.Edge, color, 0, 0, Ui.Width, Ui.Height);
            Tween.Alpha(edge, 0, duration, Ease.InQuad).OnComplete(edge.gameObject, Object.Destroy);
        }

        public void Shake(float strength)
        {
            strength *= BattleAnimationSettings.Current.shakeStrength;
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
            var trail = Trail.Create(Layer, color, 54, .3f);
            var bolt = Light("Bolt", EffectSprites.Dot, color, from, 130, 130);
            // A flight that was cut short must not leave its light on the table.
            Object.Destroy(bolt.gameObject, Motion.Bolt + 1);
            Ui.Light("Core", bolt.transform, EffectSprites.Dot, Color.white, 33, 33, 64, 64, true);
            var glint = Ui.Light("Glint", bolt.transform, EffectSprites.Star, Color.Lerp(color, Color.white, .4f), -45, -45, 220, 220, true).rectTransform;
            var middle = (from + to) / 2 + Vector2.Perpendicular(to - from).normalized * 90;
            for (var time = 0f; time < Motion.Bolt; time += Time.deltaTime)
            {
                var share = time / Motion.Bolt;
                share *= share;
                var at = Vector2.Lerp(Vector2.Lerp(from, middle, share), Vector2.Lerp(middle, to, share), share);
                bolt.rectTransform.anchoredPosition = at;
                glint.localRotation = Quaternion.Euler(0, 0, time * 500);
                trail.Add(at);
                for (var i = 0; i < 3; i++)
                    _sparks.Add(at + Random.insideUnitCircle * 14, Random.insideUnitCircle * 90, Random.Range(8, 22), Random.Range(.25f, .55f), Vary(color), 120);
                yield return null;
            }
            trail.Add(to);
            trail.End();
            Object.Destroy(bolt.gameObject);
            Blast(to, color);
        }

        public IEnumerator Banner(string text, Color color, float hold)
        {
            var rect = Ui.Rect("Banner", Layer, 0, 430, Ui.Width, 190);
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            Ui.Panel("Band", rect, EffectSprites.Line, new Color(.03f, .025f, .02f, .97f), -300, 0, Ui.Width + 600, 190);
            Ui.Light("Halo", rect, EffectSprites.Dot, new Color(color.r, color.g, color.b, .22f), 360, -150, 1200, 490);
            var top = Ui.Line(rect, 260, 6, 1400, color);
            var bottom = Ui.Line(rect, 260, 181, 1400, color);
            var label = Ui.Title("Text", rect, text, 96, 160, 30, 1600, 130, color);
            group.alpha = 0;
            Tween.Alpha(group, 1, .25f);
            if (!GameSettings.ReducedMotion)
            {
                Tween.Custom(26f, 10f, .7f, value => label.characterSpacing = value, Ease.OutCubic);
                foreach (var line in new[] { top, bottom })
                {
                    line.Lit(true);
                    line.rectTransform.localScale = new Vector3(.1f, 1, 1);
                    Tween.ScaleX(line.rectTransform, 1, .5f, Ease.OutCubic);
                }
                // A gleam runs along the words.
                var gleam = Ui.Light("Gleam", rect, EffectSprites.Streak, new Color(color.r, color.g, color.b, .5f), 0, -40, 520, 270);
                Tween.UIAnchoredPositionX(gleam.rectTransform, 260, 1660, hold + .2f, Ease.InOutSine);
                Tween.Alpha(gleam, 0, .3f, startDelay: hold - .1f);
                for (var i = 0; i < 40; i++)
                    _sparks.Add(new Vector2(Random.Range(300, 1620), Random.value < .5f ? -438 : -612), new Vector2(Random.Range(-60, 60), Random.Range(-70, 70)),
                        Random.Range(6, 16), Random.Range(.5f, 1.2f), Vary(color), -30, .03f);
            }
            yield return new WaitForSeconds(hold);
            Tween.Alpha(group, 0, .3f).OnComplete(rect.gameObject, Object.Destroy);
        }

        // Moves a card in a straight line, turning it face up on the way when it is flipped.
        public IEnumerator Fly(CardView card, Vector2 to, float scale, float duration, bool flip = false, bool faceDown = false)
        {
            var rect = card.Rect;
            Tween.StopAll(rect);
            var from = rect.anchoredPosition;
            var startScale = rect.localScale.y;
            var startAngle = rect.localRotation;
            var arc = Mathf.Clamp((to.x - from.x) * .075f, -44, 44);
            var flipped = false;
            for (var time = 0f; !GameSettings.ReducedMotion && time < duration; time += Time.deltaTime)
            {
                var share = Mathf.SmoothStep(0, 1, time / duration);
                var lift = Mathf.Sin(share * Mathf.PI);
                rect.anchoredPosition = Vector2.Lerp(from, to, share) + Vector2.up * (Mathf.Abs(arc) * lift);
                rect.localRotation = Quaternion.Slerp(startAngle, Quaternion.identity, share)
                    * Quaternion.Euler(0, 0, -arc * .12f * lift);
                var size = Mathf.Lerp(startScale, scale, share);
                rect.localScale = new Vector3(flip ? size * Mathf.Abs(Mathf.Cos(Mathf.PI * share)) : size, size, 1);
                if (flip && !flipped && share > .5f)
                {
                    card.TurnOver(faceDown);
                    flipped = true;
                }
                yield return null;
            }
            rect.anchoredPosition = to;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one * scale;
            if (flip && !flipped)
                card.TurnOver(faceDown);
        }

        // The card burns out in its place.
        public void Dissolve(CardView card, Color color)
        {
            var at = card.Rect.anchoredPosition;
            Flash(at, new Color(color.r, color.g, color.b, .6f), 460, .4f);
            if (GameSettings.ReducedMotion)
            {
                Tween.Alpha(card.gameObject.AddComponent<CanvasGroup>(), 0, .35f).OnComplete(card.gameObject, Object.Destroy);
                return;
            }
            card.Burn(Color.Lerp(color, Ember, .35f), .55f);
            // The embers fly over the card, which was put over everything.
            _smoke.transform.SetAsLastSibling();
            _sparks.transform.SetAsLastSibling();
            var half = card.Rect.sizeDelta * card.Rect.localScale.y / 2;
            for (var i = 0; i < 36; i++)
                _sparks.Add(at + new Vector2(Random.Range(-half.x, half.x), Random.Range(-half.y, half.y * .4f)), new Vector2(Random.Range(-70, 70), Random.Range(60, 320)),
                    Random.Range(8, 20), Random.Range(.5f, 1.1f), Vary(color), -90, .03f);
            Smoke(at, new Color(.1f, .09f, .09f, .4f), 5, 90, 150);
        }
    }
}
