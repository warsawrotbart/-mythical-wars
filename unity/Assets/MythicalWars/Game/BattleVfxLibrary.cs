using System.Collections;
using MythicalWars.Engine.Battle;
using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    internal enum BattleVfx
    {
        Impact = 1, Slash, Collision, Fireball, Explosion, IceHit, Freeze, Lightning, Poison,
        Necrotic, Heal, Armor, AttackUp, HealthUp, Shield, Curse, Cleanse, Summon, Wave, Trap
    }

    internal sealed class BattleVfxLibrary
    {
        private readonly BattleEffects _fx;
        private readonly BattleArt _art;
        private static readonly Color Frost = new Color(.36f, .84f, 1);
        private static readonly Color Venom = new Color(.64f, .95f, .15f);
        private static readonly Color Shadow = new Color(.73f, .24f, 1);
        private static readonly Color Twine = new Color(.98f, .69f, .31f);
        internal BattleVfxLibrary(BattleEffects fx, BattleArt art) { _fx = fx; _art = art; }

        private Image Stamp(Sprite sprite, Vector2 at, float width, float height, Color color, float duration = .56f)
        {
            var image = Ui.Image("VFX", _fx.Layer, sprite, 0, 0, width, height);
            image.color = color;
            var rect = image.rectTransform;
            rect.anchoredPosition = at;
            if (!GameSettings.ReducedMotion)
            {
                rect.localScale = Vector3.one * .52f;
                Tween.Scale(rect, 1, duration * .42f, Ease.OutBack);
            }
            Tween.Alpha(image, 0, duration * .52f, startDelay: duration * .48f)
                .OnComplete(image.gameObject, Object.Destroy);
            return image;
        }

        private void Arc(Vector2 from, Vector2 to)
        {
            var last = from;
            var normal = Vector2.Perpendicular(to - from).normalized;
            for (int i = 1; i <= 10; i++)
            {
                var point = Vector2.Lerp(from, to, i / 10f);
                if (i < 10) point += normal * (Mathf.Sin(i * 2.45f) * 25 + Mathf.Cos(i * .9f) * 14);
                var delta = point - last;
                var angle = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                foreach (var core in new[] { false, true })
                {
                    var line = Ui.Panel("Lightning", _fx.Layer, null, core ? Color.white : new Color(.3f, .56f, 1f, .5f),
                        0, 0, delta.magnitude + 2, core ? 3 : 10);
                    line.rectTransform.anchoredPosition = (last + point) / 2;
                    line.rectTransform.localRotation = angle;
                    Tween.Alpha(line, 0, core ? .21f : .32f).OnComplete(line.gameObject, Object.Destroy);
                }
                last = point;
            }
        }

        internal void Show(BattleVfx kind, Vector2 at, Color? accent = null)
        {
            var gold = BattleEffects.Might;
            var life = BattleEffects.Life;
            var fire = BattleEffects.Ember;
            var magic = accent ?? BattleEffects.Magic;
            if (GameSettings.ReducedMotion)
            {
                _fx.Flash(at, new Color(magic.r, magic.g, magic.b, .3f), 150, .22f);
                return;
            }
            switch (kind)
            {
                case BattleVfx.Impact: _fx.Glint(at, gold, 230, .24f); break;
                case BattleVfx.Slash: _fx.Slash(at, new Color(1, .82f, .6f)); break;
                case BattleVfx.Collision: _fx.Ring(at, fire, 245, .3f); _fx.Burst(at, gold, 12, 340, 14); break;
                case BattleVfx.Fireball: _fx.Flash(at, fire, 280); _fx.Rise(at, fire, 18); break;
                case BattleVfx.Explosion: _fx.Blast(at, fire, .78f); break;
                case BattleVfx.IceHit: _fx.IceHit(at); break;
                case BattleVfx.Freeze:
                    Stamp(_art["Board/water_freeze_card_active"], at, 165, 195, Color.white);
                    _fx.Ring(at, Frost, 270); break;
                case BattleVfx.Lightning:
                    Arc(at + new Vector2(-85, 270), at); _fx.Glint(at, Frost, 310); break;
                case BattleVfx.Poison:
                    _fx.Smoke(at, new Color(.29f,.55f,.08f,.66f), 10, 112, 80, -100);
                    _fx.Rise(at, Venom, 10); break;
                case BattleVfx.Necrotic:
                    _fx.Rune(at, Shadow, 275, .68f); _fx.Smoke(at, new Color(.12f,.03f,.21f,.76f), 9, 146, 84); break;
                case BattleVfx.Heal:
                    _fx.Ring(at, life, 226); _fx.Rise(at, life, 20); _fx.Glint(at, life, 160); break;
                case BattleVfx.Armor:
                    Stamp(_art["Board/armor"], at, 124, 152, Color.white); _fx.Ring(at, gold, 240); break;
                case BattleVfx.AttackUp:
                case BattleVfx.HealthUp:
                    bool attack = kind == BattleVfx.AttackUp;
                    Stamp(_art[attack ? "Board/attack" : "Board/health"], at + Vector2.up * 33, 75, 75, Color.white);
                    _fx.Rise(at, attack ? gold : life, 12); break;
                case BattleVfx.Shield:
                    Stamp(EffectSprites.Rim, at, 246, 246, Frost);
                    _fx.Rune(at, Frost, 290, .75f); break;
                case BattleVfx.Curse:
                    Stamp(_art["Board/glow_oval"], at, 195, 260, Shadow);
                    _fx.Rune(at, Shadow, 225, .65f); break;
                case BattleVfx.Cleanse:
                    _fx.Pillar(at, Frost, 350); _fx.Rise(at, Color.white, 20); break;
                case BattleVfx.Summon:
                    _fx.Pillar(at, magic, 460); _fx.Ring(at, magic, 260); break;
                case BattleVfx.Wave:
                    _fx.Ring(at, magic, 1200, .66f); _fx.Ring(at, Color.white, 760, .5f);
                    _fx.Burst(at, magic, 32, 800, 22); break;
                case BattleVfx.Trap:
                    _fx.Ring(at, magic, 185, BattleAnimationSettings.Current.pulse);
                    _fx.Glint(at, gold, 135); break;
            }
        }

        internal IEnumerator Power(HeroPowerId id, Vector2 start, Vector2 hero, Vector2 weapon, Vector2 target)
        {
            var seconds = BattleAnimationSettings.Current.powerFlight;
            switch (id)
            {
                case HeroPowerId.ShishBlade:
                    yield return Travel(start, weapon, false, seconds);
                    Show(BattleVfx.Collision, weapon);
                    break;
                case HeroPowerId.ShishLasso:
                    yield return Travel(start, target, true, seconds);
                    _fx.Ring(target, Twine, 190, .32f);
                    break;
                case HeroPowerId.YaromirSword:
                    Show(BattleVfx.Slash, hero);
                    Show(BattleVfx.AttackUp, hero);
                    break;
                case HeroPowerId.YaromirShield:
                    Show(BattleVfx.Armor, hero);
                    Show(BattleVfx.Shield, hero);
                    break;
                default: yield break;
            }
            yield return new WaitForSeconds(GameSettings.ReducedMotion ? .15f : .38f);
        }

        private IEnumerator Travel(Vector2 from, Vector2 to, bool lasso, float duration)
        {
            if (GameSettings.ReducedMotion) yield break;
            var icon = Ui.Image(lasso ? "Flying rope" : "Flying blade", _fx.Layer,
                lasso ? EffectSprites.Rope : _art["Board/attack"], 0, 0, 118, 118);
            icon.color = lasso ? Twine : Color.white;
            Object.Destroy(icon.gameObject, duration + .25f);
            var stringLine = lasso ? Ui.Panel("Tether", _fx.Layer, null, Twine, 0, 0, 1, 4) : null;
            if (stringLine != null) Object.Destroy(stringLine.gameObject, duration + .25f);
            var trail = Trail.Create(_fx.Layer, lasso ? Twine : Frost, 24, .16f);
            for (float time = 0; time < duration; time += Time.deltaTime)
            {
                var t = time / duration;
                var pos = Vector2.Lerp(from, to, t) + Vector2.up * (from.y > -400 ? -85 : 85) * Mathf.Sin(Mathf.PI * t);
                icon.rectTransform.anchoredPosition = pos;
                icon.rectTransform.localRotation = Quaternion.Euler(0, 0, (lasso ? 85 : 540) * (1 - t));
                icon.rectTransform.localScale = Vector3.one * (lasso ? Mathf.Lerp(.35f, 1.4f, t) : .85f);
                if (stringLine != null)
                {
                    var d = pos - from;
                    stringLine.rectTransform.anchoredPosition = (from + pos) / 2;
                    stringLine.rectTransform.sizeDelta = new Vector2(d.magnitude, 4);
                    stringLine.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                }
                trail.Add(pos);
                yield return null;
            }
            trail.End();
            Object.Destroy(icon.gameObject);
            if (stringLine != null) Object.Destroy(stringLine.gameObject);
        }
    }
}
