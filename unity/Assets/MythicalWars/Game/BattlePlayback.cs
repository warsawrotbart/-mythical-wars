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
                case BattleStepKind.TrapReveal:
                    Apply(step);
                    WaterSprite("trap_reveal_burst", _table.Hero(step.Owner).TrapAt(step.Amount), 155, .4f);
                    if (step.CardId == "ARC-021")
                        WaterSprite("trap_armor_start", step.Owner == Me ? new Vector2(960, -830) : new Vector2(960, -170), 220, .65f);
                    return null;
                case BattleStepKind.TrapSet:
                    return SetTrap(step);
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

        private IEnumerator SetTrap(BattleStep step)
        {
            var slot = step.After.Sides[step.Owner].TrapCount - 1;
            var destination = _table.Hero(step.Owner).TrapAt(slot);
            if (!GameSettings.ReducedMotion)
            {
                var from = BattleTable.HandCenter(step.Owner);
                var back = Ui.Image("Hidden trap placement", _effects.Layer, _art["Board/card_back"], from.x - 42, -from.y - 63, 84, 126);
                var center = new Vector2(960, -540);
                yield return Tween.UIAnchoredPosition(back.rectTransform, center, .22f, Ease.OutCubic).ToYieldInstruction();
                _effects.Ring(center, new Color(.38f, .7f, 1f), 105, .24f);
                yield return Tween.UIAnchoredPosition(back.rectTransform, destination, .26f, Ease.OutCubic).ToYieldInstruction();
                UnityEngine.Object.Destroy(back.gameObject);
            }
            Apply(step);
            Sound.Play(Sfx.CardPlay);
            _effects.Ring(destination, new Color(.38f, .7f, 1f), 90, .28f);
        }

        private void WaterSprite(string key, Vector2 center, float size, float duration)
        {
            var sprite = _art.Find("Board/water_" + key);
            if (sprite == null)
                return;
            var image = Ui.Image(key, _effects.Layer, sprite, center.x - size / 2, -center.y - size / 2, size, size);
            image.preserveAspect = true;
            Tween.Alpha(image, 0, duration).OnComplete(image.gameObject, UnityEngine.Object.Destroy);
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
                case CardClass.Sorcerer:
                    return new Color(.22f, .44f, .72f);
                case CardClass.Warlock:
                    return new Color(.66f, .34f, 1);
                case CardClass.Necromancer:
                    return new Color(.3f, 1, .6f);
                default:
                    return new Color(1, .56f, .2f);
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
            if (step.PlayedCard != null)
                card.Show(step.PlayedCard);
            Apply(step);
            Sound.Play(Sfx.CardPlay);
            var type = _cards.TryGetValue(step.CardId, out var definition) ? definition.Type : CardType.Spell;
            var color = ColorOf(step);
            if (!mine)
            {
                yield return _effects.Fly(card, Reveal, RevealScale, Motion.PlayTravel, true);
                if (type == CardType.Spell)
                {
                    Circle(card, color, 760, Motion.OpponentReveal + .3f);
                    var bonus = step.PlayedCard?.SpellDamageBonus ?? 0;
                    if (bonus > 0)
                        _effects.Number(Reveal + new Vector2(220, 30), "+" + bonus, new Color(.4f, .8f, 1f));
                }
                yield return new WaitForSeconds(Motion.OpponentReveal);
            }
            if (type == CardType.Creature)
                yield break;
            if (type == CardType.Weapon)
            {
                var weapon = _table.Hero(step.Owner).WeaponAt;
                yield return _effects.Fly(card, weapon, .5f, Motion.PlayTravel);
                Sound.Play(Sfx.Weapon);
                _effects.Ring(weapon, BattleEffects.Might, 260);
                _effects.Glint(weapon, BattleEffects.Might, 340);
                _effects.Burst(weapon, BattleEffects.Might, 16, 320, 18);
            }
            else if (mine)
            {
                yield return _effects.Fly(card, Reveal, 1.4f, Motion.PlayTravel);
                Circle(card, color, 640, Motion.PlayHold + .35f);
                yield return new WaitForSeconds(Motion.PlayHold);
            }
            if (step.CardId == "ARC-020")
                WaterSprite("whirlpool_active", new Vector2(960, -520), 860, .85f);
            var from = card.Rect.anchoredPosition;
            _played = null;
            _effects.Dissolve(card, color);
            if (type == CardType.Spell)
                Sound.Play(Sfx.Spell);
            if (_table.At(step.Target) is Vector2 target)
                yield return _effects.Bolt(from, target, color);
            else if (type == CardType.Spell)
            {
                _effects.Ring(from, color, 700, .6f);
                _effects.Glint(from, color, 620, .4f);
                _effects.Burst(from, color, 26, 520, 22, 60);
                yield return new WaitForSeconds(.2f);
            }
        }

        // The circle of a spell turns behind its card.
        private void Circle(CardView card, Color color, float size, float duration)
        {
            var rune = _effects.Rune(card.Rect.anchoredPosition, color, size, duration);
            if (rune != null)
                rune.SetSiblingIndex(card.transform.GetSiblingIndex());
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

        // The bot draws with the same sound: it does not tell the card.
        private IEnumerator Draw(BattleStep step)
        {
            Sound.Play(Sfx.CardDraw);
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
            Sound.Play(Sfx.CardBurn);
            yield return new WaitForSeconds(.25f);
        }

        private IEnumerator Fatigue(BattleStep step)
        {
            Apply(step);
            yield return _effects.Banner(CardLocalization.Text("Усталость: ", "Стомленасць: ", "Zmęczenie: ", "Fatigue: ") + step.Amount, BattleEffects.Harm, Motion.TurnBanner);
        }

        // Creatures and heroes.
        private IEnumerator HeroPower(BattleStep step)
        {
            Apply(step);
            Sound.Play(Sfx.HeroPower);
            var hero = _table.Hero(step.Owner);
            var color = ColorOf(step);
            _effects.Rune(hero.PowerAt, color, 300, .7f);
            _effects.Ring(hero.PowerAt, color, 280);
            _effects.Glint(hero.PowerAt, color, 300);
            _effects.Burst(hero.PowerAt, color, 18, 300, 18);
            if (step.Owner != Me)
                _field.Toast(CardLocalization.Text("Соперник: ", "Супернік: ", "Przeciwnik: ", "Opponent: ") + CardLocalization.HeroPowerName(step.Source));
            if (_table.At(step.Target) is Vector2 target)
                yield return _effects.Bolt(hero.PowerAt, target, color);
            else
                yield return new WaitForSeconds(Motion.PlayHold);
        }

        private IEnumerator Attack(BattleStep step)
        {
            Apply(step);
            if (!(_table.At(step.Target) is Vector2 to))
                yield break;
            Sound.Play(Sfx.Attack);
            if (step.CardId == "ARC-019" && !step.Target.IsHero)
                WaterSprite("cleave_sweep", to + new Vector2(70, -75), 380, .45f);
            if (GameSettings.ReducedMotion)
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
            bool hurt = false, healed = false, buffed = false;
            foreach (var step in group)
            {
                if (!(_table.At(step.Target) is Vector2 at))
                    continue;
                if (step.Kind == BattleStepKind.Damage)
                {
                    strongest = Math.Max(strongest, step.Amount);
                    hurt = true;
                    Hurt(step, at);
                }
                else
                {
                    healed |= step.Kind == BattleStepKind.Heal;
                    buffed |= step.Kind == BattleStepKind.Buff;
                    Help(step, at);
                }
                pause = Math.Max(pause, step.Kind == BattleStepKind.Damage ? Motion.Hit : step.Kind == BattleStepKind.Heal ? Motion.Heal : Motion.Buff);
            }
            // One blow for the moment, by its strongest damage: a mass blow does not crackle.
            if (hurt)
                Sound.Play(SoundCues.Hit(strongest));
            if (healed)
                Sound.Play(Sfx.Heal);
            if (buffed)
                Sound.Play(Sfx.Buff);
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
                _effects.Slash(at, new Color(1, .82f, .6f));
            else
                _effects.Glint(at, new Color(1, .7f, .5f), 240, .25f);
            _effects.Smoke(at, new Color(.36f, .02f, .02f, .8f), 4 + Math.Min(8, step.Amount), 220 + step.Amount * 20, 46, 600);
            _effects.Number(at, "−" + step.Amount, BattleEffects.Harm);
            _effects.Burst(at, BattleEffects.Ember, 8 + Math.Min(24, step.Amount * 3), 320 + step.Amount * 30, 18);
            if (step.DamageVisual == DamageVisual.Fire)
                _effects.Glint(at, new Color(1f, .48f, .12f), 235, .3f);
            else if (step.DamageVisual == DamageVisual.Infection)
                _effects.Glint(at, new Color(.89f, .67f, .26f), 130, .25f);
            if (step.Target.IsHero && step.Owner == Me)
                _effects.Edge(new Color(.75f, .04f, .02f, Mathf.Min(.7f, .3f + step.Amount * .06f)));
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
                if (step.DamageVisual == DamageVisual.Poison)
                    minion.ShowPoisoned();
                minion.Hurt();
                minion.Knock(blow);
            }
        }

        private void Help(BattleStep step, Vector2 at)
        {
            var heal = step.Kind == BattleStepKind.Heal;
            var color = heal ? BattleEffects.Life : step.Amount <= 0 ? BattleEffects.Magic : BattleEffects.Might;
            if (heal)
            {
                _effects.Number(at, "+" + step.Amount, BattleEffects.Life);
                _effects.Ring(at, new Color(color.r, color.g, color.b, .6f), 240, .5f);
            }
            else
                _effects.Glint(at + new Vector2(0, 40), color, 220, .35f);
            _effects.Rise(at, color, 22);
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
            if (step.CardId == "TKN-018")
                WaterSprite("hatch_reveal", place + new Vector2(70, -75), 205, .6f);
            else if (step.CardId == "TKN-020")
                WaterSprite("trap_guard_summon_ring", place + new Vector2(70, -75), 230, .55f);
            view.Appear();
            Sound.Play(Sfx.Summon);
            if (!GameSettings.ReducedMotion)
                yield return new WaitForSeconds(Motion.Summon);
            var attack = step.After.Sides[step.Owner].Board.First(minion => minion.Uid == step.Uid).Attack;
            _effects.Pillar(place, Color.Lerp(ColorOf(step), new Color(1, .9f, .7f), .5f), 420 + attack * 24);
            _effects.Ring(place, new Color(1, .86f, .62f, .5f), 280 + attack * 14);
            _effects.Smoke(place + new Vector2(0, -70), new Color(.5f, .45f, .38f, .4f), 9, 260, 90, 30);
            _effects.Burst(place + new Vector2(0, -60), new Color(1, .8f, .5f, .8f), 10 + attack * 2, 300, 16, 200);
            _effects.Shake(attack >= 5 ? 10 : 0);
            yield return new WaitForSeconds(.12f);
        }

        private IEnumerator Death(BattleStep step)
        {
            var died = false;
            foreach (var dead in step.Dead)
            {
                var view = _table.TakeMinion(dead.Uid);
                if (view == null)
                    continue;
                died = true;
                view.Die().OnComplete(view.gameObject, UnityEngine.Object.Destroy);
                var at = view.Rect.anchoredPosition;
                _effects.Smoke(at, new Color(BattleEffects.Ash.r, BattleEffects.Ash.g, BattleEffects.Ash.b, .6f), 10, 150, 120, -140);
                _effects.Rise(at, BattleEffects.Ember, 26);
            }
            if (died)
                Sound.Play(Sfx.Death);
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
            Sound.Play(Sfx.Rebirth);
            _effects.Pillar(view.Rect.anchoredPosition, BattleEffects.Life);
            _effects.Rise(view.Rect.anchoredPosition, BattleEffects.Life, 28);
            yield return new WaitForSeconds(Motion.Summon);
        }

        // Turn and time.
        private IEnumerator Turn(BattleStep step)
        {
            Apply(step);
            Sound.Play(step.Owner == Me ? Sfx.TurnMine : Sfx.TurnEnemy);
            return step.Owner == Me
                ? _effects.Banner(CardLocalization.Text("Ваш ход", "Ваш ход", "Twoja tura", "Your turn"), Ui.Gold, Motion.TurnBanner)
                : _effects.Banner(CardLocalization.Text("Ход соперника", "Ход суперніка", "Tura przeciwnika", "Opponent’s turn"), new Color(1, .5f, .38f), Motion.TurnBanner);
        }

        private IEnumerator Clock(BattleStep step)
        {
            Apply(step);
            var bright = BattleEngine.IsBright(step.After.Time);
            if (bright == BattleEngine.IsBright((step.After.Time + 23) % 24))
            {
                yield return new WaitForSeconds(Motion.HourStep * .5f);
                yield break;
            }
            Sound.Play(bright ? Sfx.Dawn : Sfx.Dusk);
            // The light of the new time of day washes over the table.
            var color = bright ? new Color(1, .84f, .5f) : new Color(.5f, .64f, 1);
            _effects.Flash(new Vector2(Ui.Width / 2, -Ui.Height / 2), new Color(color.r, color.g, color.b, .5f), 2600, 1.2f);
            yield return _effects.Banner(bright ? CardLocalization.Text("Наступает день", "Надыходзіць дзень", "Nadchodzi dzień", "Day begins") : CardLocalization.Text("Наступает ночь", "Надыходзіць ноч", "Nadchodzi noc", "Night begins"), color, Motion.TurnBanner);
        }
    }
}
