using System;
using System.Collections;
using MythicalWars.Engine.Battle;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    internal sealed partial class BattlePlayback
    {
        private Image _shade;
        private static readonly Vector2 TrapCenter = new Vector2(960, -510);

        private void ClearShade()
        {
            if (_shade != null)
                UnityEngine.Object.Destroy(_shade.gameObject);
            _shade = null;
        }

        private IEnumerator SetTrap(BattleStep step)
        {
            var slot = step.After.Sides[step.Owner].TrapCount - 1;
            var at = _table.Hero(step.Owner).TrapAt(slot);
            // The other side has no public identity until the reveal.
            var card = step.Owner == Me ? BeginCardFlight(step, false)
                : CreateCard(null, _table.HandCenter(step.Owner), true, step.Owner);
            yield return PlaceTrap(card, step.Owner == Me, at, () => Apply(step));
        }

        private IEnumerator PlaceTrap(CardView card, bool mine, Vector2 at, Action placed)
        {
            var timing = BattleAnimationSettings.Current;
            Sound.Play(Sfx.CardPlay);
            yield return _effects.Fly(card, TrapCenter, 1.55f, timing.lift);
            Circle(card, BattleEffects.Magic, 570, timing.showBeforeSet + timing.turn + .1f);
            yield return new WaitForSeconds(timing.showBeforeSet);
            if (mine)
                yield return _effects.Fly(card, TrapCenter, 1.55f, timing.turn, flip: true, faceDown: true);
            else if (!GameSettings.ReducedMotion)
                yield return new WaitForSeconds(timing.turn);
            yield return _effects.Fly(card, at, .12f, timing.toSlot);
            UnityEngine.Object.Destroy(card.gameObject);
            placed();
            Sound.Play(Sfx.Buff);
            _effects.Ring(at, BattleEffects.Magic, 135, timing.settle + .1f);
            yield return new WaitForSeconds(timing.settle);
        }

        private IEnumerator RevealTrap(int owner, string id, Vector2 at, Action revealed)
        {
            var timing = BattleAnimationSettings.Current;
            yield return new WaitForSeconds(timing.anticipation);
            _shade = Ui.Panel("Trap shade", _effects.Layer, null, Color.clear, 0, 0, Ui.Width, Ui.Height);
            _vfx.Show(BattleVfx.Trap, at);
            for (float t = 0; t < timing.pulse; t += Time.deltaTime)
            {
                _shade.color = new Color(0, 0, 0, timing.dim * t / timing.pulse);
                yield return null;
            }
            _shade.color = new Color(0, 0, 0, timing.dim);
            revealed();
            Sound.Play(Sfx.Spell);
            TrialParticles("MagicHit", at, 25);
            if (!GameSettings.ReducedMotion)
                WaterSprite("trap_reveal_burst", at, 165, timing.revealFlight);
            var card = CreateCard(id, at, true, owner);
            card.Rect.localScale = Vector3.one * .14f;
            yield return _effects.Fly(card, TrapCenter, timing.cardScale, timing.revealFlight, flip: true);
            var rune = Circle(card, BattleEffects.Magic, 820, timing.readTime);
            // Skip just the reading pause. Never skip a subsequent effect or another trap.
            for (float t = 0; t < timing.readTime; t += Time.deltaTime)
            {
                if (t >= .35f && !GameSettings.Paused &&
                    (Mouse.current?.leftButton.wasPressedThisFrame == true ||
                     Keyboard.current?.spaceKey.wasPressedThisFrame == true))
                {
                    if (rune != null) UnityEngine.Object.Destroy(rune.gameObject);
                    break;
                }
                yield return null;
            }
            var overlay = card.gameObject.AddComponent<CanvasGroup>();
            for (float t = 0; t < timing.fade; t += Time.deltaTime)
            {
                overlay.alpha = 1 - t / timing.fade;
                _shade.color = new Color(0, 0, 0, timing.dim * overlay.alpha);
                yield return null;
            }
            ClearShade();
            UnityEngine.Object.Destroy(card.gameObject);
            var hero = _table != null ? _table.Hero(owner).Rect.anchoredPosition : at;
            if (!GameSettings.ReducedMotion)
            {
                if (id == "ARC-021")
                    WaterSprite("trap_armor_start", hero, 220, timing.activation);
                _effects.Ring(hero, id == "ARC-021" ? BattleEffects.Might : BattleEffects.Magic,
                    290, timing.activation);
                yield return new WaitForSeconds(timing.activation);
            }
        }

#if UNITY_EDITOR
        internal IEnumerator PreviewTrap(string id, int owner)
        {
            var at = new Vector2(960, owner == Me ? -820 : -190);
            var marker = Ui.Image("Preview slot", _effects.Layer, _art["Board/cost"], at.x - 20, -at.y - 20, 40, 40);
            Ui.Text("Hidden", marker.transform, "?", 27, 0, 0, 40, 40, Ui.Gold);
            marker.gameObject.SetActive(false);
            var card = CreateCard(owner == Me ? id : null, _table?.HandCenter(owner) ?? BattleTable.DefaultHandCenter(owner), owner != Me, owner);
            yield return PlaceTrap(card, owner == Me, at, () => marker.gameObject.SetActive(true));
            yield return new WaitForSeconds(.45f);
            yield return RevealTrap(owner, id, at, () => UnityEngine.Object.Destroy(marker.gameObject));
            Forget();
        }
#endif
    }
}
