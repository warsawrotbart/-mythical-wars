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
    internal sealed partial class BattlePlayback
    {
        private const int Me = 0;
        private static float RevealScale => BattleAnimationSettings.Current.opponentScale;

        private static readonly Vector2 Reveal = new Vector2(960, -470);
        private static readonly Vector2 DrawReveal = new Vector2(1420, -560);

        private readonly BattleTable _table;
        private readonly BattleField _field;
        private readonly BattleEffects _effects;
        private readonly BattleVfxLibrary _vfx;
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
            _vfx = new BattleVfxLibrary(effects, art);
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
                if (_return != null && group[0].Kind != BattleStepKind.Damage)
                    yield return FinishMiss();
                yield return Show(group);
            }
            if (_return != null)
                yield return FinishMiss();
            Forget();
        }

        // A prevented hit need not produce a damage step.
        private IEnumerator FinishMiss()
        {
            _return.Invoke();
            _return = null;
            _blow = Vector2.zero;
            yield return new WaitForSeconds(Motion.AttackReturn);
        }

        // Leaves nothing of a step that was not shown to the end.
        public void Abort()
        {
            ClearShade();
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
                    return RevealTrap(step.Owner, step.CardId, _table.Hero(step.Owner).TrapAt(step.Amount),
                        () => Apply(step));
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

        private CardView BeginCardFlight(BattleStep step, bool faceDown)
        {
            var card = _table.TakeCard(step.Uid);
            if (card == null)
                card = CreateCard(step.CardId, _table.HandCenter(step.Owner), faceDown, step.Owner);
            else
                _made.Add(card);
            card.transform.SetParent(_effects.Layer, true);
            card.transform.SetAsLastSibling();
            card.TurnOver(faceDown);
            if (step.PlayedCard != null)
                card.Show(step.PlayedCard);
            return card;
        }

        private IEnumerator ShowSpellAtCenter(CardView card, bool mine, Color color,
            bool flip = false, int spellDamageBonus = 0)
        {
            yield return _effects.Fly(card, Reveal, mine ? 1.4f : RevealScale, Motion.PlayTravel, flip);
            var hold = mine ? Motion.PlayHold : Motion.OpponentReveal;
            Circle(card, color, mine ? 640 : 760, hold + (mine ? .35f : .3f));
            if (spellDamageBonus > 0)
                _effects.Number(Reveal + new Vector2(220, 30), "+" + spellDamageBonus, new Color(.4f, .8f, 1f));
            if (mine)
                yield return new WaitForSeconds(hold);
            else
                yield return ReadOpponentCard(hold);
        }

        private static IEnumerator ReadOpponentCard(float hold)
        {
            for (float t = 0; t < hold; t += Time.deltaTime)
            {
                if (t >= .35f && !GameSettings.Paused &&
                    (UnityEngine.InputSystem.Mouse.current?.leftButton.wasPressedThisFrame == true ||
                     UnityEngine.InputSystem.Keyboard.current?.spaceKey.wasPressedThisFrame == true))
                    yield break;
                yield return null;
            }
        }

        private void TrialParticles(string key, Vector2 center, float size)
        {
            if (GameSettings.ReducedMotion)
                return;
            var prefab = Resources.Load<GameObject>("TrialEffects/" + key);
            if (prefab == null)
                return;

            var host = Ui.Rect("Trial particles " + key, _effects.Layer, center.x, -center.y, 0, 0);
            host.gameObject.SetActive(false);
            // Put particles slightly closer to the camera than the canvas plane.
            host.localPosition += new Vector3(0, 0, -2);
            var effect = UnityEngine.Object.Instantiate(prefab, host, false);
            effect.transform.localPosition = Vector3.zero;
            effect.transform.localScale *= size;
            foreach (var behaviour in effect.GetComponentsInChildren<MonoBehaviour>(true))
                if (behaviour != null)
                    behaviour.enabled = false;
            foreach (var particles in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                var settings = particles.main;
                settings.loop = false;
                settings.useUnscaledTime = false;
                settings.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
            host.gameObject.SetActive(true);
            UnityEngine.Object.Destroy(host.gameObject, 2.5f);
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
            _field?.Show(step.After, false, false);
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
            var card = BeginCardFlight(step, faceDown: !mine);
            _played = card;
            Apply(step);
            Sound.Play(Sfx.CardPlay);
            var type = _cards.TryGetValue(step.CardId, out var definition) ? definition.Type : CardType.Spell;
            var color = definition?.Rarity switch
            {
                CardRarity.Legendary => Ui.Gold,
                CardRarity.Epic => new Color(.8f, .4f, 1),
                CardRarity.Rare => new Color(.3f, .77f, 1),
                _ => ColorOf(step)
            };
            if (!mine)
            {
                if (type == CardType.Spell)
                    yield return ShowSpellAtCenter(card, mine, color, flip: true, spellDamageBonus: step.PlayedCard?.SpellDamageBonus ?? 0);
                else
                {
                    yield return _effects.Fly(card, Reveal, RevealScale, Motion.PlayTravel, true);
                    if (definition?.Rarity is CardRarity.Legendary or CardRarity.Epic or CardRarity.Rare)
                        Circle(card, color, 740, .65f);
                    yield return ReadOpponentCard(Motion.OpponentReveal);
                }
            }
            if (type == CardType.Creature)
            {
                if (mine && !GameSettings.ReducedMotion)
                {
                    var lift = Vector2.Lerp(card.Rect.anchoredPosition, Reveal, .34f);
                    yield return _effects.Fly(card, lift, 1.18f, Motion.PlayTravel * .48f);
                    if (definition?.Rarity is CardRarity.Legendary or CardRarity.Epic or CardRarity.Rare)
                        Circle(card, color, 470, .48f);
                }
                yield break;
            }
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
                yield return ShowSpellAtCenter(card, mine, color);
            if (step.CardId == "ARC-004")
                TrialParticles("MagicHit", new Vector2(960, -540), 110);
            if (step.CardId == "ARC-020")
                WaterSprite("whirlpool_active", new Vector2(960, -520), 860, .85f);
            var from = card.Rect.anchoredPosition;
            _played = null;
            _effects.Dissolve(card, color);
            if (type == CardType.Spell)
                Sound.Play(Sfx.Spell);
            if (_table.At(step.Target) is Vector2 target)
            {
                yield return _effects.Bolt(from, target, color);
                switch (step.CardId)
                {
                    case "KNZ-037": _vfx.Show(BattleVfx.Cleanse, target); break;
                    case "NCR-019": case "KNZ-038": case "ARC-003": _vfx.Show(BattleVfx.Freeze, target); break;
                    case "KNZ-001": _vfx.Show(BattleVfx.AttackUp, target); break;
                    case "KNZ-004": _vfx.Show(BattleVfx.HealthUp, target); break;
                    case "CHR-001": case "NCR-020": _vfx.Show(BattleVfx.Necrotic, target); break;
                    case "CHR-025": _vfx.Show(BattleVfx.Shield, target); break;
                }
                if (step.CardId == "ARC-003")
                    TrialParticles("IceHit", target, 40);
            }
            else if (type == CardType.Spell)
            {
                var heroAt = _table.Hero(step.Owner).Rect.anchoredPosition;
                switch (step.CardId)
                {
                    case "TKN-030": _vfx.Show(BattleVfx.Shield, heroAt); break;
                    case "TKN-025": case "TKN-031": _vfx.Show(BattleVfx.AttackUp, heroAt); break;
                    case "KNZ-047": case "TKN-026": case "KNZ-051": _vfx.Show(BattleVfx.Armor, heroAt); break;
                    case "ARC-005": case "ARC-006": case "KNZ-057": case "CHR-038":
                        _vfx.Show(BattleVfx.Wave, from, color); break;
                    default: _effects.Ring(from, color, 700, .6f); break;
                }
                _effects.Glint(from, color, 620, .4f);
                _effects.Burst(from, color, 26, 520, 22, 60);
                yield return new WaitForSeconds(.2f);
            }
        }

        // The circle of a spell turns behind its card.
        private RectTransform Circle(CardView card, Color color, float size, float duration)
        {
            var rune = _effects.Rune(card.Rect.anchoredPosition, color, size, duration);
            if (rune != null)
                rune.SetSiblingIndex(card.transform.GetSiblingIndex());
            return rune;
        }

        private CardView CreateCard(string cardId, Vector2 at, bool down, int owner)
        {
            var card = CardView.Create(_effects.Layer, _art, cardId, null, back: _field?.BackFor(owner) ?? CardBacks.ForOwner(_art, owner));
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
            if (step.Source == "KNZ-060" && !GameSettings.ReducedMotion)
            {
                yield return Counsel(step);
                yield break;
            }
            Sound.Play(Sfx.CardDraw);
            if (step.Source == "deck")
                _field?.ShowDeck(step.Owner, step.After.Sides[step.Owner].Deck);
            if (step.CardId == null)
            {
                var back = CreateCard(null, (_field?.DeckAt(step.Owner) ?? BattleTable.Deck(step.Owner)), true, step.Owner);
                yield return _effects.Fly(back, _table.HandCenter(step.Owner), .68f, Motion.DrawReveal);
                UnityEngine.Object.Destroy(back.gameObject);
                Apply(step);
                yield break;
            }
            if (step.CardId == BattleEngine.CoinId && step.Source != "deck")
                TrialParticles("Coin", DrawReveal, 34);
            var fromDeck = step.Source == "deck";
            var card = CreateCard(step.CardId, fromDeck ? (_field?.DeckAt(step.Owner) ?? BattleTable.Deck(step.Owner)) : _table.Hero(step.Owner).Rect.anchoredPosition, fromDeck, step.Owner);
            _played = card;
            if (!GameSettings.ReducedMotion)
            {
                yield return _effects.Fly(card, DrawReveal, 1.5f, Motion.DrawReveal, fromDeck);
                yield return new WaitForSeconds(Motion.DrawHold);
                yield return _effects.Fly(card, _table.HandPoint(step.Owner, new Vector2(300, 0)), 1, Motion.DrawTravel);
            }
            _played = null;
            _table.Arrive(step.Uid, card.Rect.anchoredPosition);
            UnityEngine.Object.Destroy(card.gameObject);
            Apply(step);
        }

        private IEnumerator Discard(BattleStep step)
        {
            var from = step.Source == "hand" ? _table.HandCenter(step.Owner) : (_field?.DeckAt(step.Owner) ?? BattleTable.Deck(step.Owner));
            var card = CreateCard(step.CardId, from, step.CardId == null, step.Owner);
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
                _field?.Toast(CardLocalization.Text("Соперник: ", "Супернік: ", "Przeciwnik: ", "Opponent: ") + CardLocalization.HeroPowerName(step.Source));
            var power = step.After.Sides[step.Owner].PowerId;
            var destination = _table.At(step.Target) ?? hero.Rect.anchoredPosition;
            if (power is HeroPowerId.ShishBlade or HeroPowerId.ShishLasso or HeroPowerId.YaromirSword or HeroPowerId.YaromirShield)
            {
                yield return _vfx.Power(power, hero.PowerAt, hero.Rect.anchoredPosition, hero.WeaponAt, destination);
                yield break;
            }
            if (_table.At(step.Target) is Vector2 target)
            {
                if (power == HeroPowerId.WarlockStrike)
                {
                    _vfx.Show(BattleVfx.Lightning, target);
                    yield return new WaitForSeconds(.25f);
                }
                else
                    yield return _effects.Bolt(hero.PowerAt, target, color);
            }
            else
                yield return new WaitForSeconds(Motion.PlayHold);
        }

        private IEnumerator Attack(BattleStep step)
        {
            Apply(step);
            if (!(_table.At(step.Target) is Vector2 to))
                yield break;
            if (GameSettings.ReducedMotion)
            {
                Sound.Play(Sfx.Attack);
                yield break;
            }
            var minion = _table.Minion(step.Uid);
            var hero = _table.Hero(step.Owner);
            var rect = minion != null ? minion.Rect : hero.Rect;
            Tween Move(Vector2 offset, float duration, Ease ease)
            {
                return minion != null ? minion.Lunge(offset, duration, ease) : hero.Lunge(offset, duration, ease);
            }
            rect.SetAsLastSibling();
            var path = to - rect.anchoredPosition;
            var declaredPath = _table.At(step.DeclaredTarget) is Vector2 declared
                ? declared - rect.anchoredPosition : path;
            _blow = path.normalized;
            _attacker = step.Owner;
            _return = () =>
            {
                if (rect != null)
                    Move(Vector2.zero, Motion.AttackReturn, Ease.OutCubic);
            };
            var windup = Motion.AttackPrepare + (minion == null ? BattleAnimationSettings.Current.heroWindup : 0);
            yield return Move(-declaredPath.normalized * (minion == null ? 46 : 32), windup, Ease.OutQuad).ToYieldInstruction();
            Sound.Play(Sfx.Attack);
            if (step.DeclaredTarget != null && (declaredPath - path).sqrMagnitude > 1)
            {
                yield return Move(declaredPath * .2f, .12f, Ease.OutQuad).ToYieldInstruction();
                _effects.Ring(to, BattleEffects.Magic, 130, .25f);
            }
            if ((step.CardId is "ARC-019" or "ROG-005" or "KNZ-040") && !step.Target.IsHero)
                WaterSprite("cleave_sweep", to, 380, .45f);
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
            if (_return != null)
                pause = Mathf.Max(pause, Motion.AttackReturn);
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
            var force = Mathf.InverseLerp(1, 8, step.Amount);
            if (step.Amount >= 3)
                _effects.Ring(at, new Color(1, .52f, .16f, .68f), Mathf.Lerp(155, 340, force), .32f);
            if (step.DamageVisual == DamageVisual.Ice)
                _vfx.Show(BattleVfx.IceHit, at);
            else if (step.DamageVisual == DamageVisual.Fire)
                _vfx.Show(BattleVfx.Explosion, at);
            else if (step.DamageVisual is DamageVisual.Poison or DamageVisual.Infection)
                _vfx.Show(BattleVfx.Poison, at);
            else
            {
                _vfx.Show(_return != null ? BattleVfx.Slash : BattleVfx.Impact, at);
                _effects.Smoke(at, new Color(.36f, .02f, .02f, .8f), 4 + Math.Min(8, step.Amount), 220 + step.Amount * 20, 46, 600);
                _effects.Burst(at, BattleEffects.Ember, 8 + Math.Min(24, step.Amount * 3), 320 + step.Amount * 30, 18);
            }
            // Draw the damage indicator over the impact, not behind it.
            _effects.Number(at, "−" + step.Amount, BattleEffects.Harm);
            if (step.DamageVisual == DamageVisual.Fire)
                _effects.Glint(at, new Color(1f, .48f, .12f), 235, .3f);
            else if (step.DamageVisual == DamageVisual.Infection)
                _effects.Glint(at, new Color(.89f, .67f, .26f), 130, .25f);
            if (step.Target.IsHero && step.Owner == Me)
                _effects.Edge(new Color(.75f, .04f, .02f, Mathf.Min(.7f, .3f + step.Amount * .06f)));
            var minion = _table.Minion(step.Target.Uid);
            // The attacker is on its way back.
            var blow = step.Owner == _attacker ? Vector2.zero : _blow * Mathf.Lerp(.55f, 1.45f, force);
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
                _vfx.Show(BattleVfx.Heal, at);
            }
            else
                _effects.Glint(at + new Vector2(0, 40), color, 220, .35f);
            if (!heal)
            {
                if (!step.Target.IsHero && step.After.Sides[step.Target.Owner].Board.Any(m => m.Uid == step.Target.Uid && m.Cursed))
                    _vfx.Show(BattleVfx.Curse, at);
                else
                    _effects.Rise(at, color, 22);
            }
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
            if (!GameSettings.ReducedMotion && step.CardId == "TKN-018")
                WaterSprite("hatch_reveal", place + new Vector2(70, -75), 205, .6f);
            else if (!GameSettings.ReducedMotion && step.CardId == "TKN-020")
                WaterSprite("trap_guard_summon_ring", place + new Vector2(70, -75), 230, .55f);
            var attack = step.After.Sides[step.Owner].Board.First(minion => minion.Uid == step.Uid).Attack;
            var power = Mathf.Clamp(attack, 0, 10);
            var arrival = Color.Lerp(ColorOf(step), new Color(1, .9f, .7f), .5f);
            _vfx.Show(BattleVfx.Summon, place, arrival);
            if (step.CardId == "NEU-028")
                _vfx.Show(BattleVfx.Fireball, place);
            view.Appear();
            Sound.Play(Sfx.Summon);
            if (!GameSettings.ReducedMotion)
                yield return new WaitForSeconds(Motion.Summon);
            _effects.Ring(place, new Color(1, .86f, .62f, .5f), 250 + power * 14);
            _effects.Smoke(place + new Vector2(0, -70), new Color(.5f, .45f, .38f, .4f), 9, 260, 90, 30);
            _effects.Burst(place + new Vector2(0, -60), arrival, 10 + power * 2, 300, 16, 200);
            _effects.Shake(power >= 5 ? 10 : 0);
            yield return new WaitForSeconds(BattleAnimationSettings.Current.landing);
        }

        private static Color DeathColor(CreatureType? type) => type switch
        {
            CreatureType.Spirit => new Color(.35f, .85f, 1f),
            CreatureType.Undead or CreatureType.Myartsvyak => new Color(.38f, 1, .44f),
            CreatureType.Beast => new Color(.65f, .78f, .25f),
            CreatureType.Nechysts or CreatureType.Nyachystsik => new Color(.8f, .08f, .27f),
            CreatureType.Dragon => new Color(1f, .25f, .04f),
            _ => new Color(1f, .6f, .25f)
        };

        private IEnumerator Death(BattleStep step)
        {
            var died = false;
            foreach (var dead in step.Dead)
            {
                var view = _table.TakeMinion(dead.Uid);
                if (view == null)
                    continue;
                died = true;
                var at = view.Rect.anchoredPosition;
                CreatureType? type = _cards.TryGetValue(view.CardId, out var card) ? card.CreatureType : null;
                var tint = DeathColor(type);
                var spirit = type == CreatureType.Spirit;
                if (view.HasDeathrattle)
                {
                    _effects.Ring(at, Ui.Gold, 250, .48f);
                    _effects.Glint(at, Ui.Gold, 180, .35f);
                }
                view.Die(tint, spirit).OnComplete(view.gameObject, UnityEngine.Object.Destroy);
                var smoke = Color.Lerp(BattleEffects.Ash, tint, spirit ? .6f : .22f);
                smoke.a = .45f;
                _effects.Smoke(at, smoke, 9, 128, 95, -140);
                if (type is CreatureType.Dragon or CreatureType.Beast)
                    _effects.Burst(at, tint, 22, 245, 20, 320);
                else
                    _effects.Rise(at, tint, spirit ? 32 : 18);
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
