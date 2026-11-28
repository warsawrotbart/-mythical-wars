using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using PrimeTween;
using TMPro;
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
        private const float BotPause = .75f;
        private const float RowGap = 150;

        private static readonly float[] RowY = { 548, 300 };
        private static readonly Color Playable = new Color(.35f, 1, .45f, .9f);
        private static readonly Color Selected = new Color(1, .85f, .3f, 1);
        private static readonly Color Targeted = new Color(1, .35f, .3f, .95f);

        private readonly Dictionary<string, MinionView> _minions = new Dictionary<string, MinionView>();
        private readonly Dictionary<string, CardView> _cards = new Dictionary<string, CardView>();
        private readonly List<Image> _enemyHand = new List<Image>();
        private readonly HeroView[] _heroes = new HeroView[2];

        private BattleEngine _engine;
        private BattleArt _art;
        private BattleField _field;
        private RectTransform _stage;
        private RectTransform _board;
        private RectTransform _hand;
        private RectTransform _effects;
        private RectTransform _arrow;
        private CardView _preview;
        private Action _onAgain;
        private Action _onMenu;
        private bool _busy = true;
        private Selection _selection;

        private enum SourceKind
        {
            Card,
            Attacker,
            HeroPower
        }

        public void Show(BattleEngine engine, BattleArt art, Action onAgain, Action onMenu)
        {
            _engine = engine;
            _art = art;
            _onAgain = onAgain;
            _onMenu = onMenu;
            _stage = (RectTransform)transform;
            _field = new BattleField(_stage, art, EndTurn, onMenu, ClickEmpty);
            _field.SetNight(!BattleEngine.IsBright(engine.State.Time));
            CreateBoardZones();
            _board = Layer("Board");
            CreateHero(Bot, 672, 50);
            CreateHero(Me, 672, 724);
            _arrow = Ui.Panel("Arrow", _stage, null, new Color(1, .8f, .25f, .8f), 0, 0, 10, 8).rectTransform;
            _arrow.pivot = new Vector2(0, .5f);
            _arrow.gameObject.SetActive(false);
            _hand = Layer("Hand");
            _effects = Layer("Effects");
            Refresh();
            BattleDialogs.Mulligan(_stage, art, engine.State.Players[Me].Hand, selected =>
            {
                _engine.ConfirmMulligan(selected);
                AfterAction();
            });
        }

        private RectTransform Layer(string name)
        {
            return Ui.Rect(name, _stage, 0, 0, Ui.Width, Ui.Height);
        }

        private void CreateBoardZones()
        {
            var zone = Ui.Panel("MyRow", _stage, null, new Color(1, 1, 1, 0), 350, 530, 1220, 200, true);
            zone.gameObject.AddComponent<PointerRelay>().Clicked = () => ClickRow(Pointer());
        }

        private void CreateHero(int owner, float x, float y)
        {
            var hero = HeroView.Create(_board, _art, owner, x, y);
            _heroes[owner] = hero;
            hero.Pointer.Clicked = () => ClickHero(owner);
            hero.Pointer.DragStarted = () =>
            {
                if (!IsTarget(Target.Hero(owner)))
                    SelectHeroAttack(owner);
            };
            hero.Pointer.DragEnded = Drop;
            hero.PowerPointer.Hovered = over => HoverPower(owner, over);
            hero.WeaponPointer.Hovered = over => HoverFace(_engine.State.Players[owner].Weapon?.CardId, hero.Rect, over);
            if (owner != Me)
                return;
            hero.PowerPointer.Clicked = ClickPower;
            hero.PowerPointer.DragStarted = ClickPower;
            hero.PowerPointer.DragEnded = Drop;
            hero.WeaponPointer.Clicked = () => SelectHeroAttack(Me);
        }

        // Input.
        private void Update()
        {
            if (_selection != null && (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame ||
                Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame))
                Cancel();
            var aiming = _selection != null && _selection.Targets.Count > 0;
            if (_arrow.gameObject.activeSelf != aiming)
                _arrow.gameObject.SetActive(aiming);
            if (!aiming)
                return;
            var from = _selection.Origin.anchoredPosition;
            if (Mouse.current == null)
                return;
            var delta = ToStage(Mouse.current.position.ReadValue()) - from;
            _arrow.anchoredPosition = from;
            _arrow.sizeDelta = new Vector2(delta.magnitude, 8);
            _arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        // Screen point in the coordinates of anchored positions on the stage.
        private Vector2 ToStage(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_stage, screen, null, out var local);
            return local + new Vector2(Ui.Width / 2, -Ui.Height / 2);
        }

        private Vector2 Pointer()
        {
            return ToStage(PointerRelay.Position);
        }

        private void ClickEmpty()
        {
            if (_selection?.Kind == SourceKind.Card && _selection.Targets.Count == 0 && Pointer().y > -Ui.Height + 330)
                ClickRow(Pointer());
            else
                Cancel();
        }

        // A creature that needs a target takes its place first, then the target is chosen.
        private void ClickRow(Vector2 point)
        {
            if (_selection?.Kind != SourceKind.Card || _selection.Targets.Count > 0 && !_selection.IsCreature)
            {
                Cancel();
                return;
            }
            var board = _engine.State.Players[Me].Board;
            var position = board.Count(minion => _minions[minion.Uid].Rect.anchoredPosition.x < point.x);
            if (_selection.Targets.Count == 0)
                Play(_selection.Uid, null, _selection.Status.Choice, _selection.IsCreature ? position : (int?)null);
            else
            {
                _selection.Position = position;
                _field.Toast("Место выбрано, теперь выберите цель");
            }
        }

        private void ClickCard(string uid)
        {
            if (_busy)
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
                _field.Toast(status.Reason);
                return;
            }
            var hand = _engine.State.Players[Me].Hand.First(card => card.Uid == uid);
            Select(new Selection
            {
                Kind = SourceKind.Card,
                Uid = uid,
                Status = status,
                Origin = _cards[uid].Rect,
                IsCreature = _engine.State.Cards.TryGetValue(hand.CardId, out var definition) && definition.Type == CardType.Creature,
                Targets = status.TargetMode == TargetMode.None
                    ? new List<Target>()
                    : AllTargets().Where(target => _engine.IsCardTarget(Me, hand.CardId, target)).ToList()
            });
        }

        private void ClickMinion(MinionView view)
        {
            if (_busy || IsTarget(Target.Minion(view.Owner, view.Uid)) && TryTarget(Target.Minion(view.Owner, view.Uid)))
                return;
            if (view.Owner == Me && _selection?.Kind == SourceKind.Card && (_selection.Targets.Count == 0 || _selection.IsCreature))
                ClickRow(Pointer());
            else if (!TryTarget(Target.Minion(view.Owner, view.Uid)))
                SelectAttacker(view);
        }

        private void SelectAttacker(MinionView view)
        {
            Cancel();
            if (_busy || view.Owner != Me)
                return;
            var targets = AttackTargets(view.Uid);
            if (targets.Count == 0)
            {
                _field.Toast(AttackProblem(view.Uid));
                return;
            }
            Select(new Selection { Kind = SourceKind.Attacker, Uid = view.Uid, Origin = view.Rect, Targets = targets });
        }

        private void ClickHero(int owner)
        {
            if (_busy || TryTarget(Target.Hero(owner)))
                return;
            SelectHeroAttack(owner);
        }

        private void SelectHeroAttack(int owner)
        {
            Cancel();
            if (_busy || owner != Me || _engine.State.Players[Me].Weapon == null)
                return;
            var targets = AttackTargets(null);
            if (targets.Count == 0)
                _field.Toast(AttackProblem(null));
            else
                Select(new Selection { Kind = SourceKind.Attacker, Origin = _heroes[Me].Rect, Targets = targets });
        }

        private void ClickPower()
        {
            if (_busy)
                return;
            Cancel();
            var power = _engine.HeroPower(Me);
            if (!power.Ok)
            {
                _field.Toast(power.Reason);
                return;
            }
            if (!power.Targeted)
            {
                _engine.UseHeroPower(Me);
                AfterAction();
                return;
            }
            Select(new Selection
            {
                Kind = SourceKind.HeroPower,
                Origin = _heroes[Me].Rect,
                Targets = AllTargets().Where(target => _engine.IsHeroPowerTarget(Me, target)).ToList()
            });
        }

        private void Drop(PointerEventData data)
        {
            if (_selection == null)
                return;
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
            if (_selection.Kind == SourceKind.Card && (_selection.Targets.Count == 0 || _selection.IsCreature) && Pointer().y > -Ui.Height + 330)
                ClickRow(Pointer());
            else
            {
                Cancel();
                Refresh();
            }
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
                _field.Toast("Недопустимая цель");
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
                    StartCoroutine(Attack(selection.Uid, target));
                    break;
                default:
                    Cancel();
                    _engine.UseHeroPower(Me, target);
                    AfterAction();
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
            return _engine.EligibleAttackTargets(Me).Where(target => _engine.AttackStatus(Me, attackerUid, target).Ok).ToList();
        }

        private string AttackProblem(string attackerUid)
        {
            return _engine.EligibleAttackTargets(Me).Select(target => _engine.AttackStatus(Me, attackerUid, target).Reason).FirstOrDefault() ?? "";
        }

        private void Select(Selection selection)
        {
            _selection = selection;
            Refresh();
        }

        private void Cancel()
        {
            if (_selection == null)
                return;
            _selection = null;
            Refresh();
        }

        // Actions.
        private void Play(string uid, Target target, ChoiceSpec choice, int? position)
        {
            Cancel();
            if (choice == null)
            {
                Finish(_engine.PlayCard(Me, uid, target, null, position));
                return;
            }
            _busy = true;
            BattleDialogs.Choose(_stage, _art, choice, choices =>
            {
                if (choices != null)
                {
                    var result = _engine.PlayCard(Me, uid, target, choices, position);
                    if (!result.Ok)
                        return result.Reason;
                }
                AfterAction();
                return null;
            });
        }

        private void Finish(ActionResult result)
        {
            if (!result.Ok)
                _field.Toast(result.Reason);
            AfterAction();
        }

        private void EndTurn()
        {
            if (_busy)
                return;
            Cancel();
            _engine.EndTurn(Me);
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

        private IEnumerator Attack(string attackerUid, Target target)
        {
            _busy = true;
            _field.Show(_engine, false, false);
            try
            {
                yield return Lunge(Me, attackerUid, target);
                _engine.Attack(Me, attackerUid, target);
            }
            finally
            {
                AfterAction();
            }
        }

        private IEnumerator BotTurn()
        {
            _busy = true;
            Refresh();
            yield return new WaitForSeconds(BotPause);
            using var steps = _engine.BotTurn(Bot).GetEnumerator();
            while (NextBotAction(steps))
            {
                var action = steps.Current;
                switch (action.Kind)
                {
                    case BotActionKind.Attack:
                        yield return Lunge(Bot, action.AttackerUid, action.Target);
                        break;
                    case BotActionKind.Play:
                        yield return ShowPlayed(action.CardId);
                        break;
                    case BotActionKind.HeroPower:
                        _field.Toast("Соперник использует силу героя");
                        break;
                }
                Refresh();
                yield return new WaitForSeconds(BotPause);
            }
            AfterAction();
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

        private IEnumerator Lunge(int owner, string attackerUid, Target target)
        {
            var from = ViewOf(attackerUid == null ? Target.Hero(owner) : Target.Minion(owner, attackerUid));
            var to = ViewOf(target);
            if (from == null || to == null)
                yield break;
            from.SetAsLastSibling();
            var start = from.anchoredPosition;
            yield return Tween.UIAnchoredPosition(from, Vector2.Lerp(start, to.anchoredPosition, .75f), .18f, Ease.InQuad).ToYieldInstruction();
            yield return Tween.UIAnchoredPosition(from, start, .2f, Ease.OutQuad).ToYieldInstruction();
        }

        private RectTransform ViewOf(Target target)
        {
            if (target.IsHero)
                return _heroes[target.Owner].Rect;
            return _minions.TryGetValue(target.Uid, out var view) ? view.Rect : null;
        }

        private IEnumerator ShowPlayed(string cardId)
        {
            var card = CardView.Create(_effects, _art, cardId, null, 300);
            Ui.Place(card.Rect, 810, 300);
            card.Rect.localScale = Vector3.one * .3f;
            yield return Tween.Scale(card.Rect, 1, .25f, Ease.OutBack).ToYieldInstruction();
            yield return new WaitForSeconds(1.1f);
            Destroy(card.gameObject);
        }

        private IEnumerator ShowResult()
        {
            _busy = true;
            yield return new WaitForSeconds(1.2f);
            BattleDialogs.Result(_stage, _art, _engine.State.Winner, _onAgain, _onMenu);
        }

        // View.
        private void Refresh()
        {
            var state = _engine.State;
            var myTurn = !_busy && state.Phase == BattlePhase.Battle && state.Turn == Me;
            var hasMoves = false;
            RefreshHand(myTurn, ref hasMoves);
            RefreshEnemyHand();
            RefreshBoard(myTurn, ref hasMoves);
            for (var owner = 0; owner < 2; owner++)
                RefreshHero(owner, myTurn, ref hasMoves);
            _field.Show(_engine, myTurn, hasMoves);
        }

        private void RefreshHand(bool myTurn, ref bool hasMoves)
        {
            var hand = _engine.State.Players[Me].Hand;
            HidePreview();
            foreach (var gone in _cards.Keys.Except(hand.Select(card => card.Uid)).ToList())
            {
                Destroy(_cards[gone].gameObject);
                _cards.Remove(gone);
            }
            var gap = Math.Min(150, 1080f / Math.Max(1, hand.Count));
            for (var i = 0; i < hand.Count; i++)
            {
                var card = hand[i];
                if (!_cards.TryGetValue(card.Uid, out var view))
                {
                    view = CreateCard(card);
                    _cards.Add(card.Uid, view);
                }
                var selected = _selection?.Kind == SourceKind.Card && _selection.Uid == card.Uid;
                var playable = myTurn && _engine.Status(Me, card.Uid).Ok;
                hasMoves |= playable;
                view.Show(card, _engine, selected ? Selected : playable ? Playable : (Color?)null);
                view.transform.SetSiblingIndex(i);
                var x = 960 - (hand.Count - 1) * gap / 2 + i * gap;
                Ui.MoveTo(view.Rect, new Vector2(x, !selected ? -1084 : _selection.Targets.Count > 0 ? -1030 : -930), .2f);
            }
        }

        private CardView CreateCard(HandCard card)
        {
            var view = CardView.Create(_hand, _art, card.CardId, card.Uid);
            view.Rect.anchoredPosition = new Vector2(1740, -900);
            view.Pointer.Clicked = () => ClickCard(card.Uid);
            view.Pointer.Hovered = over => HoverCard(view, card, over);
            view.Pointer.DragStarted = () =>
            {
                if (_selection?.Uid != card.Uid)
                    ClickCard(card.Uid);
            };
            view.Pointer.DragEnded = Drop;
            return view;
        }

        private void RefreshEnemyHand()
        {
            var count = _engine.State.Players[Bot].Hand.Count;
            while (_enemyHand.Count > count)
            {
                Destroy(_enemyHand[_enemyHand.Count - 1].gameObject);
                _enemyHand.RemoveAt(_enemyHand.Count - 1);
            }
            while (_enemyHand.Count < count)
                _enemyHand.Add(Ui.Image("EnemyCard", _board, _art["Board/card_back"], 0, 0, 120, 180));
            var gap = Math.Min(100, 900f / Math.Max(1, count));
            for (var i = 0; i < count; i++)
            {
                _enemyHand[i].rectTransform.anchoredPosition = new Vector2(960 - (count - 1) * gap / 2 + i * gap, 20);
                _enemyHand[i].transform.SetAsFirstSibling();
            }
        }

        private void RefreshBoard(bool myTurn, ref bool hasMoves)
        {
            var alive = _engine.State.Players.SelectMany(player => player.Board).Select(minion => minion.Uid).ToList();
            foreach (var gone in _minions.Keys.Except(alive).ToList())
            {
                Remove(_minions[gone]);
                _minions.Remove(gone);
            }
            for (var owner = 0; owner < 2; owner++)
            {
                var board = _engine.State.Players[owner].Board;
                for (var i = 0; i < board.Count; i++)
                {
                    var minion = board[i];
                    var place = new Vector2(960 - (board.Count - 1) * RowGap / 2 + i * RowGap, -RowY[owner] - MinionView.Height / 2);
                    if (!_minions.TryGetValue(minion.Uid, out var view))
                    {
                        view = CreateMinion(minion, owner);
                        view.Rect.anchoredPosition = place;
                        view.Body.localScale = Vector3.one * .4f;
                        Tween.Scale(view.Body, 1, .3f, Ease.OutBack);
                        _minions.Add(minion.Uid, view);
                    }
                    else
                    {
                        Popup(view.Rect, minion.Health - view.ShownHealth);
                        Ui.MoveTo(view.Rect, place, .25f);
                    }
                    var canAttack = owner == Me && myTurn && AttackTargets(minion.Uid).Count > 0;
                    hasMoves |= canAttack;
                    view.Show(minion, _engine, GlowOf(Target.Minion(owner, minion.Uid), canAttack));
                }
            }
        }

        private MinionView CreateMinion(Minion minion, int owner)
        {
            var view = MinionView.Create(_board, _art, minion, owner);
            view.Pointer.Clicked = () => ClickMinion(view);
            view.Pointer.Hovered = over => HoverFace(view.CardId, view.Rect, over);
            view.Pointer.DragStarted = () =>
            {
                if (!IsTarget(Target.Minion(view.Owner, view.Uid)) && (_selection?.Kind != SourceKind.Attacker || _selection.Uid != view.Uid))
                    SelectAttacker(view);
            };
            view.Pointer.DragEnded = Drop;
            return view;
        }

        private void RefreshHero(int owner, bool myTurn, ref bool hasMoves)
        {
            var view = _heroes[owner];
            var player = _engine.State.Players[owner];
            if (view.ShownLife != 0)
                Popup(view.Rect, player.Health + player.Armor - view.ShownLife);
            var canAttack = owner == Me && myTurn && player.Weapon != null && AttackTargets(null).Count > 0;
            var canPower = owner == Me && myTurn && _engine.HeroPower(Me).Ok;
            hasMoves |= canAttack || canPower;
            view.Show(_engine, GlowOf(Target.Hero(owner), canAttack),
                _selection?.Kind == SourceKind.HeroPower && owner == Me ? Selected : canPower ? Playable : (Color?)null);
        }

        private Color? GlowOf(Target target, bool canAttack)
        {
            if (_selection == null)
                return canAttack ? Playable : (Color?)null;
            if (IsTarget(target))
                return Targeted;
            return _selection.Kind == SourceKind.Attacker && target.Owner == Me && target.Uid == _selection.Uid ? Selected : (Color?)null;
        }

        private void Remove(MinionView view)
        {
            Popup(view.Rect, -view.ShownHealth);
            foreach (var graphic in view.GetComponentsInChildren<Graphic>())
                graphic.raycastTarget = false;
            Tween.Scale(view.Body, 0, .35f, Ease.InBack).OnComplete(view.gameObject, Destroy);
        }

        private void Popup(RectTransform at, int change)
        {
            if (change == 0)
                return;
            var label = Ui.Text("Popup", _effects, (change > 0 ? "+" : "") + change, 64, 0, 0, 160, 90, change > 0 ? Ui.Green : Ui.Red);
            var rect = label.rectTransform;
            rect.anchoredPosition = at.anchoredPosition;
            Tween.UIAnchoredPosition(rect, at.anchoredPosition + new Vector2(0, 70), 1.1f, Ease.OutQuad).OnComplete(label.gameObject, Destroy);
        }

        // Preview of a card under the pointer.
        private void HoverCard(CardView view, HandCard card, bool over)
        {
            HidePreview();
            if (!over || _selection != null)
                return;
            _preview = CardView.Create(_effects, _art, card.CardId, null, 330);
            _preview.Show(card, _engine, null);
            PlacePreview(Mathf.Clamp(view.Rect.anchoredPosition.x - 165, 10, Ui.Width - 340), 430);
        }

        private void HoverFace(string cardId, RectTransform at, bool over)
        {
            HidePreview();
            if (!over || cardId == null || _selection != null)
                return;
            _preview = CardView.Create(_effects, _art, cardId, null, 300);
            var right = at.anchoredPosition.x < Ui.Width / 2;
            PlacePreview(at.anchoredPosition.x + (right ? 80 : -380), Mathf.Clamp(-at.anchoredPosition.y - 225, 10, Ui.Height - 460));
        }

        private void PlacePreview(float x, float y)
        {
            Ui.Place(_preview.Rect, x, y);
            foreach (var graphic in _preview.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;
        }

        private void HoverPower(int owner, bool over)
        {
            if (over)
                _field.Toast(_engine.HeroPower(owner).Name + " — " + _engine.HeroPower(owner).Cost + " маны");
        }

        private void HidePreview()
        {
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
