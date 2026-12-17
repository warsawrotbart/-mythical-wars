using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using PrimeTween;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // The player is 0 at the bottom, the bot is 1 at the top. The engine decides everything, the screen shows its state.
    public sealed class BattleScreen : MonoBehaviour
    {
        private const int Me = 0;
        private const int Bot = 1;

        private static readonly Color Playable = new Color(1, .74f, .32f, .85f);
        private static readonly Color Selected = new Color(1, .96f, .8f, 1);
        private static readonly Color Targeted = new Color(1, .2f, .1f, 1);

        private BattleEngine _engine;
        private BattleArt _art;
        private BattleField _field;
        private RectTransform _stage;
        private RectTransform _rowHit;
        private BattleTable _table;
        private BattleEffects _effects;
        private BattlePlayback _playback;
        private RectTransform _arrow;
        private Camera _camera;
        private PauseMenu _pause;
        private CardView _preview;
        private RectTransform _powerTooltip;
        private Action _onAgain;
        private Action _onMenu;
        private Action _onChooseDecks;
        private Action<BattleWinner> _onResult;
        private Func<bool> _onCommit;
        private bool _commitFailed;
        private bool _busy = true;
        private Selection _selection;

        // No input while steps are shown and under the pause.
        private bool Closed => _busy || _pause != null;

        private enum SourceKind
        {
            Card,
            Attacker,
            HeroPower
        }

        public void Show(BattleEngine engine, BattleArt art, Action onAgain, Action onMenu, string notice = null, Func<bool> onCommit = null, Action<BattleWinner> onResult = null, Action onChooseDecks = null)
        {
            _engine = engine;
            _art = art;
            _onAgain = onAgain;
            _onMenu = onMenu;
            _onChooseDecks = onChooseDecks;
            _onResult = onResult;
            _onCommit = onCommit;
            _stage = (RectTransform)transform;
            _camera = _stage.GetComponentInParent<Canvas>().worldCamera;
            _field = new BattleField(_stage, art, EndTurn, Pause, ClickEmpty);
            _field.SetNight(!BattleEngine.IsBright(engine.State.Time));
            CreateBoardZones();
            var world = Layer("World");
            var board = Layer("Board");
            board.SetParent(world, false);
            // The line of the aim is bright at the pointer and fades to its start.
            _arrow = Ui.Light("Arrow", world, EffectSprites.Shade, new Color(1, .3f, .14f, .95f), 0, 0, 10, 18, true).rectTransform;
            _arrow.pivot = new Vector2(0, .5f);
            var head = Ui.Light("Head", _arrow, EffectSprites.Arrowhead, new Color(1, .4f, .2f), 0, 0, 56, 56, true).rectTransform;
            head.anchorMin = head.anchorMax = new Vector2(0, .5f);
            head.anchoredPosition = new Vector2(-6, 0);
            head.localRotation = Quaternion.Euler(0, 0, 180);
            _arrow.gameObject.SetActive(false);
            var hand = Layer("Hand");
            _effects = new BattleEffects(Layer("Effects"), board);
            _field.CreateToast(_stage);
            _table = new BattleTable(board, hand, art, _field.BackFor(Bot)) { CardCreated = ConnectCard, MinionCreated = ConnectMinion };
            var layout = Resources.Load<BattleHudLayout>(BattleHudLayout.ResourceName);
            if (layout != null) layout.Apply(BattleHudPreview.Bind(_stage, _table));
            _table.PlaceOwnRowHitArea(_rowHit);
            ConnectHero(Bot);
            ConnectHero(Me);
            _playback = new BattlePlayback(_table, _field, _effects, art, engine.State.Cards);
            engine.RecordsSteps = true;
            Refresh();
            // A continued battle past the mulligan goes on at once: the bot replays its turn from the start.
            if (engine.State.Phase != BattlePhase.Mulligan)
            {
                AfterAction();
                return;
            }
            BattleDialogs.Mulligan(_stage, art, engine.State.Players[Me].Hand, selected => Act(() => _engine.ConfirmMulligan(selected)),
                notice);
        }

        private RectTransform Layer(string name)
        {
            return Ui.Rect(name, _stage, 0, 0, Ui.Width, Ui.Height);
        }

        private void CreateBoardZones()
        {
            var zone = Ui.Panel("MyRow", _stage, null, new Color(1, 1, 1, 0), 350, 530, 1220, 200, true);
            _rowHit = zone.rectTransform;
            zone.gameObject.AddComponent<PointerRelay>().Clicked = () => ClickRow(Pointer());
        }

        private void ConnectHero(int owner)
        {
            var hero = _table.Hero(owner);
            hero.Pointer.Clicked = () => ClickHero(owner);
            hero.Pointer.DragStarted = () =>
            {
                if (!IsTarget(Target.Hero(owner)))
                    SelectHeroAttack(owner);
            };
            hero.Pointer.DragEnded = Drop;
            hero.PowerPointer.Hovered = over => HoverPower(owner, over);
            if (owner == Me)
                hero.TrapHovered = (index, over) => HoverCardMarker(hero.OwnTrapId(index), hero.TrapAt(index), over);
            hero.RitualHovered = (index, over) => HoverCardMarker(hero.RitualId(index), hero.RitualAt(index), over);
            hero.WeaponPointer.Hovered = over => HoverFace(_engine.State.Players[owner].Weapon?.CardId, hero.Rect, over);
            if (owner != Me)
                return;
            hero.PowerPointer.Clicked = ClickPower;
            hero.PowerPointer.DragStarted = ClickPower;
            hero.PowerPointer.DragEnded = Drop;
            hero.WeaponPointer.Clicked = () => SelectHeroAttack(Me);
        }

        private void ConnectCard(CardView view)
        {
            view.Pointer.Clicked = () => ClickCard(view.Uid);
            view.Pointer.RightClicked = () => InspectCard(view.CardId);
            view.Pointer.Hovered = over => HoverCard(view, over);
            view.Pointer.DragStarted = () =>
            {
                if (_selection?.Uid != view.Uid)
                    ClickCard(view.Uid);
                if (_selection?.Uid == view.Uid && (_selection.Targets.Count == 0 || _selection.IsCreature))
                    StartDrag(view);
            };
            view.Pointer.Dragging = () => MoveDragged(view);
            view.Pointer.DragEnded = Drop;
        }

        private void ConnectMinion(MinionView view)
        {
            view.Pointer.Clicked = () => ClickMinion(view);
            view.Pointer.RightClicked = () => InspectCard(view.CardId);
            view.Pointer.Hovered += over => HoverFace(view.CardId, view.Rect, over);
            view.Pointer.DragStarted = () =>
            {
                if (!IsTarget(Target.Minion(view.Owner, view.Uid)) && (_selection?.Kind != SourceKind.Attacker || _selection.Uid != view.Uid))
                    SelectAttacker(view);
            };
            view.Pointer.DragEnded = Drop;
        }

        private void StartDrag(CardView view)
        {
            HidePreview();
            _table.Drag(view.Uid);
            MoveDragged(view);
        }

        // A creature opens a place in the row.
        private void MoveDragged(CardView view)
        {
            if (_table.Dragged != view.Uid || _selection == null)
                return;
            view.Follow(Pointer());
            _table.OpenGap(OverRow() ? _table.RowIndex(Pointer().x) : (int?)null);
        }

        // Input.
        private void Update()
        {
            var escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            if (escape && _pause != null)
                _pause.Close();
            else if (_selection != null && (escape || Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame))
                Cancel();
            else if (escape)
                Pause();
            var aiming = _selection != null && _selection.Targets.Count > 0 && _table.Dragged == null;
            if (_arrow.gameObject.activeSelf != aiming)
                _arrow.gameObject.SetActive(aiming);
            if (!aiming)
                return;
            var from = _selection.Kind == SourceKind.HeroPower ? _table.Hero(Me).PowerAt : _selection.Origin.anchoredPosition;
            if (Mouse.current == null)
                return;
            var to = ToStage(Mouse.current.position.ReadValue());
            var delta = from - to;
            _arrow.anchoredPosition = to;
            _arrow.sizeDelta = new Vector2(delta.magnitude, GameSettings.ReducedMotion ? 18 : 18 + 4 * Mathf.Sin(Time.unscaledTime * 9));
            _arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        // Screen point in the coordinates of anchored positions on the stage.
        private Vector2 ToStage(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_stage, screen, _camera, out var local);
            return local + new Vector2(Ui.Width / 2, -Ui.Height / 2);
        }

        private Vector2 Pointer()
        {
            return ToStage(PointerRelay.Position);
        }

        private void ClickEmpty()
        {
            if (_selection?.Kind == SourceKind.Card && _selection.Targets.Count == 0 && Pointer().y > _table.PlayAboveHand)
                ClickRow(Pointer());
            else
                Cancel();
        }

        // A creature without targets is put anywhere above the hand, with targets only over the own row.
        private bool OverRow()
        {
            var y = Pointer().y;
            return _selection.IsCreature && (_selection.Targets.Count == 0 ? y > _table.PlayAboveHand : _table.InOwnTargetedRow(y));
        }

        // A creature that needs a target takes its place first, then the target is chosen.
        private void ClickRow(Vector2 point)
        {
            if (_selection?.Kind != SourceKind.Card || _selection.Targets.Count > 0 && !_selection.IsCreature)
            {
                Cancel();
                return;
            }
            var position = _table.RowIndex(point.x);
            if (_selection.Targets.Count == 0)
                Play(_selection.Uid, null, _selection.Status.Choice, _selection.IsCreature ? position : (int?)null);
            else
            {
                _selection.Position = position;
                _table.Drag(null);
                _field.Toast(CardLocalization.Text("Место выбрано, теперь выберите цель", "Месца выбрана, цяпер выберыце цэль", "Miejsce wybrane. Teraz wybierz cel.", "Position selected. Now choose a target."));
            }
        }

        private void ClickCard(string uid)
        {
            if (Closed)
                return;
            if (_selection?.Uid == uid)
            {
                if (_selection.Targets.Count == 0)
                    Play(uid, null, _selection.Status.Choice, null);
                else
                    Cancel();
                return;
            }
            var status = _engine.Status(Me, uid);
            if (!status.Ok)
            {
                Cancel();
                _field.Refuse(status.Reason);
                return;
            }
            var hand = _engine.State.Players[Me].Hand.First(card => card.Uid == uid);
            Select(new Selection
            {
                Kind = SourceKind.Card,
                Uid = uid,
                Status = status,
                Origin = _table.Card(uid).Rect,
                IsCreature = _engine.State.Cards.TryGetValue(hand.CardId, out var definition) && definition.Type == CardType.Creature,
                Targets = status.TargetMode == TargetMode.None
                    ? new List<Target>()
                    : AllTargets().Where(target => _engine.IsCardTarget(Me, hand.CardId, target)).ToList()
            });
        }

        private void ClickMinion(MinionView view)
        {
            if (Closed || IsTarget(Target.Minion(view.Owner, view.Uid)) && TryTarget(Target.Minion(view.Owner, view.Uid)))
                return;
            if (view.Owner == Me && _selection?.Kind == SourceKind.Card && (_selection.Targets.Count == 0 || _selection.IsCreature))
                ClickRow(Pointer());
            else if (!TryTarget(Target.Minion(view.Owner, view.Uid)))
                SelectAttacker(view);
        }

        private void SelectAttacker(MinionView view)
        {
            Cancel();
            if (Closed || view.Owner != Me)
                return;
            var targets = AttackTargets(view.Uid);
            if (targets.Count == 0)
            {
                _field.Refuse(AttackProblem(view.Uid));
                return;
            }
            Select(new Selection { Kind = SourceKind.Attacker, Uid = view.Uid, Origin = view.Rect, Targets = targets });
        }

        private void ClickHero(int owner)
        {
            if (Closed || TryTarget(Target.Hero(owner)))
                return;
            SelectHeroAttack(owner);
        }

        private void SelectHeroAttack(int owner)
        {
            Cancel();
            if (Closed || owner != Me || _engine.HeroAttackValue(Me) <= 0)
                return;
            var targets = AttackTargets(null);
            if (targets.Count == 0)
                _field.Refuse(AttackProblem(null));
            else
                Select(new Selection { Kind = SourceKind.Attacker, Origin = _table.Hero(Me).Rect, Targets = targets });
        }

        private void ClickPower()
        {
            if (Closed)
                return;
            Cancel();
            var power = _engine.HeroPower(Me);
            if (!power.Ok)
            {
                _field.Refuse(power.Reason);
                return;
            }
            if (!power.Targeted)
            {
                Act(() => _engine.UseHeroPower(Me));
                return;
            }
            Select(new Selection
            {
                Kind = SourceKind.HeroPower,
                Origin = _table.Hero(Me).Rect,
                Targets = AllTargets().Where(target => _engine.IsHeroPowerTarget(Me, target)).ToList()
            });
        }

        private void Drop(PointerEventData data)
        {
            if (_selection == null)
                return;
            if (Closed)
            {
                Cancel();
                return;
            }
            if (OverRow())
            {
                ClickRow(Pointer());
                return;
            }
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            foreach (var hit in hits)
            {
                var minion = hit.gameObject.GetComponentInParent<MinionView>();
                if (minion != null && _selection.Targets.Count > 0)
                {
                    if (!TryTarget(Target.Minion(minion.Owner, minion.Uid)))
                        Cancel();
                    return;
                }
                var hero = hit.gameObject.GetComponentInParent<HeroView>();
                if (hero != null && _selection.Targets.Count > 0)
                {
                    if (!TryTarget(Target.Hero(hero.Owner)))
                        Cancel();
                    return;
                }
            }
            if (_selection.Kind == SourceKind.Card && _selection.Targets.Count == 0 && Pointer().y > _table.PlayAboveHand)
                ClickRow(Pointer());
            else
                Cancel();
        }

        private bool IsTarget(Target target)
        {
            return _selection != null && _selection.Targets.Any(valid =>
                valid.Kind == target.Kind && valid.Owner == target.Owner && valid.Uid == target.Uid);
        }

        private bool TryTarget(Target target)
        {
            if (_selection == null || _selection.Targets.Count == 0)
                return false;
            if (!IsTarget(target))
            {
                _field.Refuse(CardLocalization.Text("Недопустимая цель", "Недапушчальная цэль", "Niedozwolony cel", "Invalid target"));
                Cancel();
                return true;
            }
            var selection = _selection;
            switch (selection.Kind)
            {
                case SourceKind.Card:
                    Play(selection.Uid, target, selection.Status.Choice, selection.Position);
                    break;
                case SourceKind.Attacker:
                    Cancel();
                    Act(() => _engine.Attack(Me, selection.Uid, target));
                    break;
                default:
                    Cancel();
                    Act(() => _engine.UseHeroPower(Me, target));
                    break;
            }
            return true;
        }

        private IEnumerable<Target> AllTargets()
        {
            for (var owner = 0; owner < 2; owner++)
            {
                yield return Target.Hero(owner);
                foreach (var minion in _engine.State.Players[owner].Board)
                    yield return Target.Minion(owner, minion.Uid);
            }
        }

        private List<Target> AttackTargets(string attackerUid)
        {
            return _engine.EligibleAttackTargets(Me, attackerUid).Where(target => _engine.AttackStatus(Me, attackerUid, target).Ok).ToList();
        }

        private string AttackProblem(string attackerUid)
        {
            return _engine.EligibleAttackTargets(Me, attackerUid).Select(target => _engine.AttackStatus(Me, attackerUid, target).Reason).FirstOrDefault() ?? "";
        }

        private void Select(Selection selection)
        {
            HidePreview();
            _selection = selection;
            Refresh();
        }

        private void Cancel()
        {
            if (_selection == null)
                return;
            _selection = null;
            if (_table.Dragged != null)
                _table.Drag(null);
            Refresh();
        }

        // Actions.
        private void Play(string uid, Target target, ChoiceSpec choice, int? position)
        {
            if (choice == null)
            {
                _selection = null;
                Act(() => _engine.PlayCard(Me, uid, target, null, position));
                return;
            }
            Cancel();
            _busy = true;
            BattleDialogs.Choose(_stage, _art, choice, choices =>
            {
                if (choices == null)
                {
                    AfterAction();
                    return null;
                }
                var result = _engine.PlayCard(Me, uid, target, choices, position);
                if (!result.Ok)
                    return result.Reason;
                Commit();
                StartCoroutine(ShowAction());
                return null;
            });
        }

        private void EndTurn()
        {
            if (Closed)
                return;
            Cancel();
            Act(() => _engine.EndTurn(Me));
        }

        // The engine acts at once, then its steps are shown; the input is closed until the last of them.
        private void Act(Func<ActionResult> action)
        {
            _busy = true;
            HidePreview();
            try
            {
                var result = action();
                if (result.Ok)
                    Commit();
                else
                    _field.Refuse(result.Reason);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                // The engine may have changed before the error.
                Commit();
            }
            StartCoroutine(ShowAction());
        }

        // The battle is saved after an accepted action of the player and after the turn of the bot.
        // A failed save must not lock the battle either.
        private void Commit()
        {
            if (_onCommit == null)
                return;
            bool saved;
            try
            {
                saved = _onCommit();
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                saved = false;
            }
            if (saved || _commitFailed)
                return;
            _commitFailed = true;
            _field.Toast(CardLocalization.Text("Партию не удалось сохранить", "Не ўдалося захаваць партыю", "Nie udało się zapisać partii", "Could not save the game"));
        }

        private IEnumerator ShowAction()
        {
            _busy = true;
            yield return ShowSteps();
            AfterAction();
        }

        private void AfterAction()
        {
            _busy = false;
            Refresh();
            if (_engine.State.Phase == BattlePhase.Ended)
                StartCoroutine(ShowResult());
            else if (_engine.State.Phase == BattlePhase.Battle && _engine.State.Turn == Bot)
                StartCoroutine(BotTurn());
        }

        private IEnumerator BotTurn()
        {
            _busy = true;
            Refresh();
            using var steps = _engine.BotTurn(Bot).GetEnumerator();
            while (true)
            {
                // Nothing may happen under the pause, even when a show ends at once.
                while (GameSettings.Paused)
                    yield return null;
                if (!NextBotAction(steps))
                    break;
                yield return ShowSteps();
                yield return new WaitForSeconds(BattleAnimationSettings.Current.botPause);
            }
            Commit();
            yield return ShowSteps();
            AfterAction();
        }

        // An error of the show must not lock the battle either: the table is shown as it is.
        private IEnumerator ShowSteps()
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(_playback.Play(_engine.TakeSteps()));
            while (stack.Count > 0)
            {
                while (GameSettings.Paused)
                    yield return null;
                object current;
                try
                {
                    if (!stack.Peek().MoveNext())
                    {
                        stack.Pop();
                        continue;
                    }
                    current = stack.Peek().Current;
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    _playback.Abort();
                    _table.StopMotion();
                    break;
                }
                if (current is IEnumerator nested)
                    stack.Push(nested);
                else
                    yield return current;
            }
            try
            {
                // A refused card goes back to the hand.
                if (_table.Dragged != null)
                    _table.Drag(null);
                Refresh();
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }
        }

        // An error of an effect must not lock the battle: the bot loses the rest of its turn.
        private bool NextBotAction(IEnumerator<BotAction> steps)
        {
            try
            {
                return steps.MoveNext();
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                _engine.EndTurn(Bot);
                return false;
            }
        }

        private IEnumerator ShowResult()
        {
            _busy = true;
            for (var owner = 0; owner < 2; owner++)
            {
                if (_engine.State.Players[owner].Health > 0)
                    continue;
                var at = _table.Hero(owner).Rect.anchoredPosition;
                _table.Hero(owner).Fall();
                for (var i = 0; i < 3; i++)
                    Tween.Delay(this, .15f + i * .25f, screen => screen.Blast(at));
            }
            yield return new WaitForSeconds(1.3f);
            OpenResult();
        }

        private void OpenResult(Action onChooseDecks = null)
        {
            if (_onResult != null)
                _onResult(_engine.State.Winner);
            else
                BattleDialogs.Result(_stage, _art, _engine.State.Winner, _onAgain, _onMenu, onChooseDecks);
        }

        private void Surrender()
        {
            if (!_engine.Surrender(Me).Ok)
                return;
            StopAllCoroutines();
            _playback.Abort();
            _table.StopMotion();
            if (_pause != null)
                Destroy(_pause.gameObject);
            _pause = null;
            GameSettings.Paused = false;
            _busy = true;
            Commit();
            Refresh();
            OpenResult(_onChooseDecks);
        }

        private void Blast(Vector2 at)
        {
            _effects.Blast(at + UnityEngine.Random.insideUnitCircle * 60, BattleEffects.Ember, 1.5f);
            _effects.Shake(16);
            Sound.Play(Sfx.HitCrushing);
        }

        private void Pause()
        {
            if (_pause != null || _engine.State.Phase == BattlePhase.Ended)
                return;
            Cancel();
            EventSystem.current.SetSelectedGameObject(null);
            _pause = PauseMenu.Open(_stage, _art, _onAgain, _onMenu, Surrender, () => { if (!_busy) Refresh(); });
        }

        // View.
        private void Refresh()
        {
            var highlights = Highlights();
            var snapshot = _engine.Snapshot();
            _table.Show(snapshot, highlights);
            _field.Show(snapshot, highlights.CanAct, highlights.HasMoves);
        }

        private BattleHighlights Highlights()
        {
            var state = _engine.State;
            if (_busy || state.Phase != BattlePhase.Battle || state.Turn != Me)
                return BattleHighlights.None;
            var result = new BattleHighlights { CanAct = true };
            foreach (var card in state.Players[Me].Hand)
            {
                var selected = _selection?.Kind == SourceKind.Card && _selection.Uid == card.Uid;
                var playable = _engine.Status(Me, card.Uid).Ok;
                result.HasMoves |= playable;
                if (selected || playable)
                    result.Cards[card.Uid] = selected ? Selected : Playable;
                if (!selected)
                    continue;
                result.RaisedCard = card.Uid;
                result.RaisedLow = _selection.Targets.Count > 0;
            }
            for (var owner = 0; owner < 2; owner++)
            {
                foreach (var minion in state.Players[owner].Board)
                {
                    var canAttack = owner == Me && AttackTargets(minion.Uid).Count > 0;
                    result.HasMoves |= canAttack;
                    if (GlowOf(Target.Minion(owner, minion.Uid), canAttack) is Color color)
                        result.Minions[minion.Uid] = color;
                }
                var heroAttacks = owner == Me && AttackTargets(null).Count > 0;
                result.HasMoves |= heroAttacks;
                result.Heroes[owner] = GlowOf(Target.Hero(owner), heroAttacks);
            }
            var canPower = _engine.HeroPower(Me).Ok;
            result.HasMoves |= canPower;
            result.Power = _selection?.Kind == SourceKind.HeroPower ? Selected : canPower ? Playable : (Color?)null;
            return result;
        }

        private Color? GlowOf(Target target, bool canAttack)
        {
            if (_selection == null)
                return canAttack ? Playable : (Color?)null;
            if (IsTarget(target))
                return Targeted;
            return _selection.Kind == SourceKind.Attacker && target.Owner == Me && target.Uid == _selection.Uid ? Selected : (Color?)null;
        }

        // Preview of a card under the pointer.
        private void HoverCard(CardView view, bool over)
        {
            HidePreview();
            if (over || _table.Hovered == view.Uid)
                _table.Hover(over ? view.Uid : null);
            var card = _engine.State.Players[Me].Hand.FirstOrDefault(entry => entry.Uid == view.Uid);
            if (!over || card == null || _selection != null)
                return;
            _preview = CardView.Create(_effects.Layer, _art, card.CardId, null, 330);
            _preview.Show(_engine.Snapshot().Sides[Me].Hand.First(entry => entry.Uid == view.Uid));
            PlacePreview(Mathf.Clamp(view.Rect.anchoredPosition.x - 165, 10, Ui.Width - 340), 400);
        }

        private void InspectCard(string cardId)
        {
            if (cardId != null && _engine.State.Cards.TryGetValue(cardId, out var card))
                CardZoom.Show(_stage, _art, card);
        }

        private void HoverFace(string cardId, RectTransform at, bool over)
        {
            HidePreview();
            if (!over || cardId == null || _selection != null)
                return;
            _preview = CardView.Create(_effects.Layer, _art, cardId, null, 300);
            var right = at.anchoredPosition.x < Ui.Width / 2;
            PlacePreview(at.anchoredPosition.x + (right ? 80 : -380), Mathf.Clamp(-at.anchoredPosition.y - 225, 10, Ui.Height - 460));
        }

        private void PlacePreview(float x, float y)
        {
            Ui.Place(_preview.Rect, x, y);
            foreach (var graphic in _preview.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;
            if (GameSettings.ReducedMotion)
                return;
            _preview.Rect.localScale = Vector3.one * .8f;
            Tween.Scale(_preview.Rect, 1, .14f, Ease.OutCubic);
        }

        private void HoverCardMarker(string id, Vector2 anchor, bool over)
        {
            HidePreview();
            if (!over || Closed || _selection != null)
                return;
            if (id == null || !_engine.State.Cards.TryGetValue(id, out var card))
                return;
            const float width = 430;
            const float height = 190;
            var x = Mathf.Clamp(anchor.x + 24, 16, Ui.Width - width - 16);
            var y = Mathf.Clamp(-anchor.y - height - 18, 16, Ui.Height - height - 16);
            _powerTooltip = Ui.Rect("Card marker tooltip", _effects.Layer, x, y, width, height);
            Ui.Panel("Background", _powerTooltip, null, new Color(.075f, .046f, .028f, .98f), 0, 0, width, height);
            Ui.Panel("Frame", _powerTooltip, _art["Board/frame"], Ui.Gold, 0, 0, width, height);
            Ui.Title("Card name", _powerTooltip, CardLocalization.Title(card), 26, 28, 18, 374, 46).alignment = TMPro.TextAlignmentOptions.MidlineLeft;
            var description = Ui.Text("Effect", _powerTooltip, CardLocalization.Effect(card), 23, 28, 70, 374, 96, Ui.Pale, TMPro.TextAlignmentOptions.TopLeft);
            description.enableAutoSizing = true;
            description.fontSizeMin = 18;
            description.fontSizeMax = 23;
        }

        private void HoverPower(int owner, bool over)
        {
            HidePreview();
            if (!over || Closed || _selection != null)
                return;
            var power = _engine.HeroPower(owner);
            if (power.Id == HeroPowerId.Unavailable)
                return;

            const float width = 430;
            const float height = 202;
            var anchor = _table.Hero(owner).PowerAt;
            var x = Mathf.Clamp(anchor.x + 84, 16, Ui.Width - width - 16);
            var y = Mathf.Clamp(-anchor.y + (owner == Me ? -height - 46 : 54), 16, Ui.Height - height - 16);
            _powerTooltip = Ui.Rect("Hero power tooltip", _effects.Layer, x, y, width, height);
            Ui.Panel("Background", _powerTooltip, null, new Color(.075f, .046f, .028f, .98f), 0, 0, width, height);
            Ui.Panel("Frame", _powerTooltip, _art["Board/frame"], Ui.Gold, 0, 0, width, height);
            var side = _engine.State.Players[owner];
            var icon = HeroArt.BattlePower(_art, power.Id, side.Class, BattleEngine.IsBright(_engine.State.Time));
            if (icon != null)
                Ui.Image("Power icon", _powerTooltip, icon, 30, 25, 48, 48).preserveAspect = true;
            Ui.Image("Mana", _powerTooltip, _art["Board/cost"], 355, 27, 44, 44);
            Ui.Number("Cost", _powerTooltip, power.Cost.ToString(), 27, 355, 27, 44, 44);
            var title = Ui.Title("Power name", _powerTooltip, CardLocalization.HeroPowerName(power.Name), 26, 90, 23, 250, 54);
            title.alignment = TMPro.TextAlignmentOptions.MidlineLeft;
            title.characterSpacing = 2;
            title.overflowMode = TMPro.TextOverflowModes.Ellipsis;
            Ui.Line(_powerTooltip, 32, 85, width - 64);
            var description = Ui.Text("Effect", _powerTooltip, PowerDescription(power.Id, _engine.State.Cards), 23, 34, 96, width - 68, 77,
                Ui.Pale, TMPro.TextAlignmentOptions.TopLeft);
            description.overflowMode = TMPro.TextOverflowModes.Ellipsis;
        }

        internal static string PowerDescription(HeroPowerId id, System.Collections.Generic.IReadOnlyDictionary<string, CardDefinition> cards)
        {
            var tokenId = id switch
            {
                HeroPowerId.DragonEgg => "TKN-017",
                HeroPowerId.MeneskNightHarvest => "TKN-002",
                HeroPowerId.WarriorRecruit => "TKN-001",
                HeroPowerId.PakRecruit => "TKN-015",
                HeroPowerId.PakBarricade => "TKN-016",
                HeroPowerId.PeasantCall => "TKN-004",
                HeroPowerId.AncestorCall => "TKN-005",
                HeroPowerId.NecroIdol => "TKN-010",
                HeroPowerId.NecroUndead => "TKN-011",
                _ => null
            };
            if (tokenId != null && cards.TryGetValue(tokenId, out var token))
            {
                var summon = CardLocalization.Text("Призыв", "Прызыў", "Przywołanie", "Summon");
                var extra = id switch
                {
                    HeroPowerId.DragonEgg => CardLocalization.Effect(token),
                    HeroPowerId.PakBarricade or HeroPowerId.NecroIdol =>
                        CardLocalization.Text("Провокация.", "Правакацыя.", "Prowokacja.", "Taunt."),
                    HeroPowerId.NecroUndead =>
                        CardLocalization.Text("Рывок. Исчезает в конце хода.", "Рывок. Знікае ў канцы ходу.", "Szarża. Znika na koniec tury.", "Charge. Expires at end of turn."),
                    _ => ""
                };
                return $"{summon}: {CardLocalization.Title(token)} ({token.Attack}/{token.Health}). {extra}".TrimEnd();
            }
            return id switch
            {
                HeroPowerId.ShishBlade => CardLocalization.Text("Экипируйте Клинок разбойника 1/2.", "Экіпіруйце Клінок разбойніка 1/2.", "Wyposaż bohatera w Ostrze rozbójnika 1/2.", "Equip a 1/2 Bandit's Blade."),
                HeroPowerId.ShishLasso => CardLocalization.Text("Выбранное вражеское существо не может атаковать в свой следующий ход.", "Выбраная варожая істота не можа атакаваць у свой наступны ход.", "Wybrana wroga istota nie może atakować w swojej następnej turze.", "A chosen enemy creature cannot attack during its controller's next turn."),
                HeroPowerId.MeneskMillstone => CardLocalization.Text("Наносит 1 урон выбранному вражескому существу.", "Наносіць 1 страту выбранай варожай істоце.", "Zadaje 1 obrażenie wybranemu wrogiemu stworzeniu.", "Deals 1 damage to a chosen enemy minion."),
                HeroPowerId.WarriorTorch => CardLocalization.Text("Делает день для выбранного своего существа.", "Робіць дзень для выбранай сваёй істоты.", "Zapewnia dzień wybranemu sojusznikowi.", "Makes it day for a chosen friendly minion."),
                HeroPowerId.ForgeWeapon => CardLocalization.Text("Твоё оружие получает +1 к атаке и прочности.", "Твая зброя атрымлівае +1 да атакі і трываласці.", "Twoja broń zyskuje +1 ataku i trwałości.", "Your weapon gains +1 Attack and Durability."),
                HeroPowerId.YaromirShield or HeroPowerId.ForgeArmor => CardLocalization.Text("Твой герой получает 2 брони.", "Твой герой атрымлівае 2 брані.", "Twój bohater zyskuje 2 pancerza.", "Your hero gains 2 Armor."),
                HeroPowerId.TrainingFormation => CardLocalization.Text("Даёт выбранному своему существу +1/+1.", "Дае выбранай сваёй істоце +1/+1.", "Daje wybranemu sojusznikowi +1/+1.", "Give a chosen friendly minion +1/+1."),
                HeroPowerId.TrainingNightWatch => CardLocalization.Text("Даёт выбранному своему существу +2 здоровья.", "Дае выбранай сваёй істоце +2 здароўя.", "Daje wybranemu sojusznikowi +2 zdrowia.", "Give a chosen friendly minion +2 Health."),
                HeroPowerId.YaromirSword or HeroPowerId.VarginClaw => CardLocalization.Text("Твой герой получает 1 атаку на этот ход.", "Твой герой атрымлівае 1 атаку на гэты ход.", "Twój bohater zyskuje 1 ataku na tę turę.", "Your hero gains 1 Attack this turn."),
                HeroPowerId.VarginStealth => CardLocalization.Text("Даёт маскировку выбранному своему существу.", "Дае маскіроўку выбранай сваёй істоце.", "Daje maskowanie wybranemu sojusznikowi.", "Give a chosen friendly minion Stealth."),
                HeroPowerId.WarlockStrike => CardLocalization.Text("Наносит цели 1 урон.", "Наносіць мэце 1 страту.", "Zadaje celowi 1 obrażenie.", "Deal 1 damage to a target."),
                HeroPowerId.WarlockDrain => CardLocalization.Text("Наносит цели 1 урон. Если урон нанесён, лечит твоего героя на 1.", "Наносіць мэце 1 страту. Калі страта нанесена, лечыць твайго героя на 1.", "Zadaje celowi 1 obrażenie. Jeśli zada obrażenia, leczy twojego bohatera o 1.", "Deal 1 damage to a target. If damage is dealt, heal your hero for 1."),
                _ => ""
            };
        }

        private void HidePreview()
        {
            if (_powerTooltip != null)
                Destroy(_powerTooltip.gameObject);
            _powerTooltip = null;
            if (_preview != null)
                Destroy(_preview.gameObject);
            _preview = null;
        }

        private void OnDestroy()
        {
            StopAllCoroutines();
            Tween.StopAll();
        }

        private sealed class Selection
        {
            public SourceKind Kind;
            public string Uid;
            public CardStatus Status;
            public RectTransform Origin;
            public List<Target> Targets;
            public bool IsCreature;
            public int? Position;
        }
    }
}
