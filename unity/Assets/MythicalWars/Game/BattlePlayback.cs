using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // Shows the steps of an action one after another and ends with the table after the last of them.
    internal sealed class BattlePlayback
    {
        private const int Me = 0;
        private const float RevealScale = 1.7f;

        private static readonly Vector2 Reveal = new Vector2(960, -470);
        private static readonly Vector2 DrawReveal = new Vector2(1420, -560);

        private readonly BattleTable _table;
        private readonly BattleField _field;
        private readonly BattleEffects _effects;
        private readonly BattleArt _art;
        private readonly IReadOnlyDictionary<string, CardDefinition> _cards;

        // A creature card on its way to the row.
        private CardView _played;
        private readonly List<CardView> _made = new List<CardView>();
        private Action _return;
        private Vector2 _blow;
        private int _attacker;
        private bool _helpFollows;

        public BattlePlayback(BattleTable table, BattleField field, BattleEffects effects, BattleArt art, IReadOnlyDictionary<string, CardDefinition> cards)
        {
            _table = table;
            _field = field;
            _effects = effects;
            _art = art;
            _cards = cards;
        }

        public IEnumerator Play(IReadOnlyList<BattleStep> steps)
        {
            for (var i = 0; i < steps.Count;)
            {
                var group = new List<BattleStep> { steps[i++] };
                while (i < steps.Count && steps[i].Together)
                    group.Add(steps[i++]);
                _helpFollows = i < steps.Count && IsHelp(steps[i]);
                yield return Show(group);
            }
            Forget();
        }

        // Leaves nothing of a step that was not shown to the end.
        public void Abort()
        {
            foreach (var card in _made)
                if (card != null)
                    UnityEngine.Object.Destroy(card.gameObject);
            Forget();
        }

        private void Forget()
        {
            if (_played != null)
                UnityEngine.Object.Destroy(_played.gameObject);
            _made.Clear();
            _played = null;
            _return = null;
            _blow = Vector2.zero;
        }

        private IEnumerator Show(List<BattleStep> group)
        {
            var step = group[0];
            if (_played != null && step.Kind != BattleStepKind.Summon)
                DropPlayed();
            switch (step.Kind)
            {
                case BattleStepKind.CardPlayed:
                    return CardPlayed(step);
                case BattleStepKind.HeroPower:
                    return HeroPower(step);
                case BattleStepKind.Attack:
                    return Attack(step);
                case BattleStepKind.Damage:
                case BattleStepKind.Heal:
                case BattleStepKind.Buff:
                    return Impact(group);
                case BattleStepKind.Summon:
                    return Summon(step);
                case BattleStepKind.Death:
                    return Death(step);
                case BattleStepKind.Rebirth:
                    return Rebirth(step);
                case BattleStepKind.Draw:
                    return Draw(step);
                case BattleStepKind.Discard:
                    return Discard(step);
                case BattleStepKind.Fatigue:
                    return Fatigue(step);
                case BattleStepKind.Turn:
                    return Turn(step);
                default:
                    return Clock(step);
            }
        }

        private void Apply(BattleStep step)
        {
            _table.Show(step.After, BattleHighlights.None);
            _field.Show(step.After, false, false);
        }

        private Color ColorOf(BattleStep step)
        {
            switch (step.After.Sides[step.Owner].Class)
            {
                case CardClass.Warlock:
                    return new Color(.5f, .3f, .66f);
                case CardClass.Necromancer:
                    return new Color(.36f, .62f, .5f);
                default:
                    return new Color(.85f, .5f, .24f);
            }
        }

        // Cards.
        private IEnumerator CardPlayed(BattleStep step)
        {
            var mine = step.Owner == Me;
            var card = _table.TakeCard(step.Uid) ?? CreateCard(step.CardId, BattleTable.HandCenter(step.Owner), !mine);
            card.transform.SetParent(_effects.Layer, true);
            card.transform.SetAsLastSibling();
            _played = card;
            Apply(step);
            var type = _cards.TryGetValue(step.CardId, out var definition) ? definition.Type : CardType.Spell;
            if (!mine)
            {
                yield return _effects.Fly(card, Reveal, RevealScale, Motion.PlayTravel, true);
                yield return new WaitForSeconds(Motion.OpponentReveal);
            }
            if (type == CardType.Creature)
                yield break;
            if (type == CardType.Weapon)
            {
                var weapon = _table.Hero(step.Owner).WeaponAt;
                yield return _effects.Fly(card, weapon, .5f, Motion.PlayTravel);
                _effects.Ring(weapon, BattleEffects.Might, 240);
            }
            else if (mine)
            {
                yield return _effects.Fly(card, Reveal, 1.4f, Motion.PlayTravel);
                yield return new WaitForSeconds(Motion.PlayHold);
            }
            var from = card.Rect.anchoredPosition;
            var color = ColorOf(step);
            _played = null;
            _effects.Dissolve(card, color);
            if (_table.At(step.Target) is Vector2 target)
                yield return _effects.Bolt(from, target, color);
            else if (type == CardType.Spell)
            {
                _effects.Ring(from, color, 620, .6f);
                yield return new WaitForSeconds(.2f);
            }
        }

        private CardView CreateCard(string cardId, Vector2 at, bool down)
        {
            var card = CardView.Create(_effects.Layer, _art, cardId, null);
            card.Rect.anchoredPosition = at;
            card.Rect.localScale = Vector3.one * .6f;
            foreach (var graphic in card.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;
            card.TurnOver(down);
            _made.Add(card);
            return card;
        }

        private void DropPlayed()
        {
            _effects.Dissolve(_played, BattleEffects.Magic);
            _played = null;
        }

        private IEnumerator Draw(BattleStep step)
        {
            if (step.CardId == null)
            {
                var back = CreateCard(null, BattleTable.Deck(step.Owner), true);
                yield return _effects.Fly(back, BattleTable.HandCenter(step.Owner), .68f, Motion.DrawReveal);
                UnityEngine.Object.Destroy(back.gameObject);
                Apply(step);
                yield break;
            }
            var fromDeck = step.Source == "deck";
            var card = CreateCard(step.CardId, fromDeck ? BattleTable.Deck(step.Owner) : _table.Hero(step.Owner).Rect.anchoredPosition, fromDeck);
            _played = card;
            if (!GameSettings.ReducedMotion)
            {
                yield return _effects.Fly(card, DrawReveal, 1.5f, Motion.DrawReveal, fromDeck);
                yield return new WaitForSeconds(Motion.DrawHold);
                yield return _effects.Fly(card, BattleTable.HandCenter(step.Owner) + new Vector2(300, 0), 1, Motion.DrawTravel);
            }
            _played = null;
            _table.Arrive(step.Uid, card.Rect.anchoredPosition);
            UnityEngine.Object.Destroy(card.gameObject);
            Apply(step);
        }

        private IEnumerator Discard(BattleStep step)
        {
            var from = step.Source == "hand" ? BattleTable.HandCenter(step.Owner) : BattleTable.Deck(step.Owner);
            var card = CreateCard(step.CardId, from, step.CardId == null);
            Apply(step);
            yield return _effects.Fly(card, Vector2.Lerp(from, Reveal, .6f), 1.3f, Motion.DrawReveal);
            yield return new WaitForSeconds(Motion.DrawHold);
            _effects.Dissolve(card, BattleEffects.Harm);
            yield return new WaitForSeconds(.25f);
        }

        private IEnumerator Fatigue(BattleStep step)
        {
            Apply(step);
            yield return _effects.Banner("Усталость: " + step.Amount, BattleEffects.Harm, Motion.TurnBanner);
        }

        // Creatures and heroes.
        private IEnumerator HeroPower(BattleStep step)
        {
            Apply(step);
            var hero = _table.Hero(step.Owner);
            var color = ColorOf(step);
            hero.UsePower();
            _effects.Ring(hero.PowerAt, color, 260);
            _effects.Burst(hero.PowerAt, color, 14, 260, 20);
            if (step.Owner != Me)
                _field.Toast("Соперник: " + step.Source);
            if (_table.At(step.Target) is Vector2 target)
                yield return _effects.Bolt(hero.PowerAt, target, color);
            else
                yield return new WaitForSeconds(Motion.PlayHold);
        }

        private IEnumerator Attack(BattleStep step)
        {
            Apply(step);
            if (!(_table.At(step.Target) is Vector2 to) || GameSettings.ReducedMotion)
                yield break;
            var minion = _table.Minion(step.Uid);
            var hero = _table.Hero(step.Owner);
            var rect = minion != null ? minion.Rect : hero.Rect;
            Tween Move(Vector2 offset, float duration, Ease ease)
            {
                return minion != null ? minion.Lunge(offset, duration, ease) : hero.Lunge(offset, duration, ease);
            }
            rect.SetAsLastSibling();
            var path = to - rect.anchoredPosition;
            _blow = path.normalized;
            _attacker = step.Owner;
            _return = () =>
            {
                if (rect != null)
                    Move(Vector2.zero, Motion.AttackReturn, Ease.OutCubic);
            };
            yield return Move(-_blow * 34, Motion.AttackPrepare, Ease.OutQuad).ToYieldInstruction();
            yield return Move(path * Mathf.Max(.3f, 1 - 90 / Mathf.Max(1, path.magnitude)), Motion.AttackLunge, Ease.InCubic).ToYieldInstruction();
        }

        // Damage, healing and buffs of one moment.
        private IEnumerator Impact(List<BattleStep> group)
        {
            Apply(group[group.Count - 1]);
            var pause = 0f;
            var strongest = 0;
            foreach (var step in group)
            {
                if (!(_table.At(step.Target) is Vector2 at))
                    continue;
                if (step.Kind == BattleStepKind.Damage)
                {
                    strongest = Math.Max(strongest, step.Amount);
                    Hurt(step, at);
                }
                else
                    Help(step, at);
                pause = Math.Max(pause, step.Kind == BattleStepKind.Damage ? Motion.Hit : step.Kind == BattleStepKind.Heal ? Motion.Heal : Motion.Buff);
            }
            _effects.Shake(strongest >= 3 ? Math.Min(18, strongest * 2.5f) : 0);
            _blow = Vector2.zero;
            _return?.Invoke();
            _return = null;
            // A row of buffs or healing goes in a quick wave.
            yield return new WaitForSeconds(_helpFollows && group.All(IsHelp) ? Motion.Wave : pause);
        }

        private static bool IsHelp(BattleStep step)
        {
            return step.Kind == BattleStepKind.Buff || step.Kind == BattleStepKind.Heal;
        }

        private void Hurt(BattleStep step, Vector2 at)
        {
            if (_return != null)
                _effects.Slash(at);
            _effects.Number(at, "−" + step.Amount, BattleEffects.Harm);
            _effects.Burst(at, BattleEffects.Harm, 8 + Math.Min(24, step.Amount * 3), 300 + step.Amount * 25, 22);
            var minion = _table.Minion(step.Target.Uid);
            // The attacker is on its way back.
            var blow = step.Owner == _attacker ? Vector2.zero : _blow;
            if (step.Target.IsHero)
            {
                _table.Hero(step.Owner).Hurt();
                _table.Hero(step.Owner).Knock(blow);
            }
            else if (minion != null)
            {
                minion.Hurt();
                minion.Knock(blow);
            }
        }

        private void Help(BattleStep step, Vector2 at)
        {
            var heal = step.Kind == BattleStepKind.Heal;
            var color = heal ? BattleEffects.Life : step.Amount <= 0 ? BattleEffects.Magic : BattleEffects.Might;
            if (heal)
                _effects.Number(at, "+" + step.Amount, BattleEffects.Life);
            _effects.Rise(at, color, 18);
            if (step.Target.IsHero)
                _table.Hero(step.Owner).Flash(color, .5f);
            else
                _table.Minion(step.Target.Uid)?.Flash(color, .5f);
        }

        private IEnumerator Summon(BattleStep step)
        {
            var place = _table.Place(step.After, step.Owner, step.Uid);
            var card = _played != null && _played.CardId == step.CardId ? _played : null;
            if (_played != null && card == null)
                DropPlayed();
            Apply(step);
            var view = _table.Minion(step.Uid);
            if (view == null)
                yield break;
            if (card != null)
            {
                view.Hide(true);
                yield return _effects.Fly(card, place, .62f, Motion.PlayTravel);
                _played = null;
                UnityEngine.Object.Destroy(card.gameObject);
            }
            view.Appear();
            if (!GameSettings.ReducedMotion)
                yield return new WaitForSeconds(Motion.Summon);
            var attack = step.After.Sides[step.Owner].Board.First(minion => minion.Uid == step.Uid).Attack;
            _effects.Ring(place, new Color(.7f, .62f, .5f, .45f), 260 + attack * 14);
            _effects.Burst(place + new Vector2(0, -60), new Color(.4f, .36f, .31f, .8f), 18, 240, 34, 120);
            _effects.Shake(attack >= 5 ? 10 : 0);
            yield return new WaitForSeconds(.12f);
        }

        private IEnumerator Death(BattleStep step)
        {
            foreach (var dead in step.Dead)
            {
                var view = _table.TakeMinion(dead.Uid);
                if (view == null)
                    continue;
                view.Die().OnComplete(view.gameObject, UnityEngine.Object.Destroy);
                _effects.Burst(view.Rect.anchoredPosition, BattleEffects.Ash, 26, 260, 28, -120);
            }
            yield return new WaitForSeconds(Motion.Death);
            Apply(step);
        }

        private IEnumerator Rebirth(BattleStep step)
        {
            Apply(step);
            var view = _table.Minion(step.Uid);
            if (view == null)
                yield break;
            view.Appear();
            _effects.Rise(view.Rect.anchoredPosition, BattleEffects.Life, 24);
            yield return new WaitForSeconds(Motion.Summon);
        }

        // Turn and time.
        private IEnumerator Turn(BattleStep step)
        {
            Apply(step);
            return step.Owner == Me
                ? _effects.Banner("Ваш ход", Ui.Gold, Motion.TurnBanner)
                : _effects.Banner("Ход соперника", new Color(.78f, .5f, .42f), Motion.TurnBanner);
        }

        private IEnumerator Clock(BattleStep step)
        {
            Apply(step);
            var bright = BattleEngine.IsBright(step.After.Time);
            if (bright == BattleEngine.IsBright((step.After.Time + 23) % 24))
                yield return new WaitForSeconds(Motion.HourStep * .5f);
            else if (bright)
                yield return _effects.Banner("Наступает день", new Color(.9f, .8f, .58f), Motion.TurnBanner);
            else
                yield return _effects.Banner("Наступает ночь", new Color(.62f, .68f, .8f), Motion.TurnBanner);
        }
    }
}
