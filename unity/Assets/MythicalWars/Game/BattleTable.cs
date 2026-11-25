using System;
using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Battle;
using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // Heroes, creatures and hands as a snapshot shows them.
    internal sealed class BattleTable
    {
        // Seven creatures fill the row; the signs of neighbours touch and do not overlap.
        private const float RowGap = 170;

        private static readonly float[] RowY = { 532, 291 };

        private readonly BattleArt _art;
        private readonly RectTransform _board;
        private readonly RectTransform _hand;
        private readonly Dictionary<string, MinionView> _minions = new Dictionary<string, MinionView>();
        private readonly Dictionary<string, CardView> _cards = new Dictionary<string, CardView>();
        private readonly Dictionary<string, Vector2> _arrivals = new Dictionary<string, Vector2>();
        private readonly List<Image> _enemyHand = new List<Image>();
        private readonly HeroView[] _heroes = new HeroView[2];

        private BattleSnapshot _shown;
        private BattleHighlights _highlights = BattleHighlights.None;

        public BattleTable(RectTransform board, RectTransform hand, BattleArt art)
        {
            _board = board;
            _hand = hand;
            _art = art;
            _heroes[1] = HeroView.Create(_board, art, 1, 672, 50);
            _heroes[0] = HeroView.Create(_board, art, 0, 672, 724);
        }

        public Action<CardView> CardCreated { get; set; }
        public Action<MinionView> MinionCreated { get; set; }
        public string Hovered { get; private set; }
        public string Dragged { get; private set; }
        public int? Gap { get; private set; }

        public HeroView Hero(int owner)
        {
            return _heroes[owner];
        }

        public MinionView Minion(string uid)
        {
            return uid != null && _minions.TryGetValue(uid, out var view) ? view : null;
        }

        public CardView Card(string uid)
        {
            return uid != null && _cards.TryGetValue(uid, out var view) ? view : null;
        }

        public Vector2? At(Target target)
        {
            return target == null ? (Vector2?)null : target.IsHero ? _heroes[target.Owner].Rect.anchoredPosition : Minion(target.Uid)?.Rect.anchoredPosition;
        }

        public static Vector2 Deck(int owner)
        {
            return new Vector2(1744, owner == 0 ? -904 : -144);
        }

        public static Vector2 HandCenter(int owner)
        {
            return new Vector2(960, owner == 0 ? -1084 : 20);
        }

        // Where a new creature will stand.
        public Vector2 Place(BattleSnapshot snapshot, int owner, string uid)
        {
            var board = snapshot.Sides[owner].Board;
            var index = 0;
            while (index < board.Count - 1 && board[index].Uid != uid)
                index++;
            return Place(owner, index, board.Count);
        }

        private static Vector2 Place(int owner, int index, int count)
        {
            return new Vector2(960 - (count - 1) * RowGap / 2 + index * RowGap, -RowY[owner] - MinionView.Height / 2);
        }

        public int RowIndex(float x)
        {
            return _shown.Sides[0].Board.Count(minion => Minion(minion.Uid) is MinionView view && view.Rect.anchoredPosition.x < x);
        }

        // The view leaves the table and is animated by the caller.
        public MinionView TakeMinion(string uid)
        {
            var view = Minion(uid);
            if (view == null)
                return null;
            _minions.Remove(uid);
            foreach (var graphic in view.GetComponentsInChildren<Graphic>())
                graphic.raycastTarget = false;
            return view;
        }

        public CardView TakeCard(string uid)
        {
            var view = Card(uid);
            if (view == null)
                return null;
            _cards.Remove(uid);
            if (Dragged == uid)
            {
                Dragged = null;
                Gap = null;
            }
            if (Hovered == uid)
                Hovered = null;
            foreach (var graphic in view.GetComponentsInChildren<Graphic>())
                graphic.raycastTarget = false;
            view.Show(null);
            return view;
        }

        // The next view of the card starts from here.
        public void Arrive(string uid, Vector2 at)
        {
            _arrivals[uid] = at;
        }

        public void Hover(string uid)
        {
            Hovered = uid;
            LayoutHand();
        }

        public void Drag(string uid)
        {
            Dragged = uid;
            Gap = null;
            LayoutHand();
            LayoutBoard();
        }

        public void OpenGap(int? index)
        {
            if (Gap == index)
                return;
            Gap = index;
            LayoutBoard();
        }

        public void Show(BattleSnapshot snapshot, BattleHighlights highlights)
        {
            _shown = snapshot;
            _highlights = highlights;
            ShowHand();
            ShowEnemyHand();
            ShowBoard();
            for (var owner = 0; owner < 2; owner++)
                _heroes[owner].Show(snapshot.Sides[owner], snapshot.Time, highlights.Heroes[owner], owner == 0 ? highlights.Power : null);
        }

        private void ShowHand()
        {
            var hand = _shown.Sides[0].Hand;
            foreach (var gone in _cards.Keys.Except(hand.Select(card => card.Uid)).ToList())
                UnityEngine.Object.Destroy(TakeCard(gone).gameObject);
            for (var i = 0; i < hand.Count; i++)
            {
                var card = hand[i];
                if (!_cards.TryGetValue(card.Uid, out var view))
                {
                    view = CardView.Create(_hand, _art, card.CardId, card.Uid);
                    view.Rect.anchoredPosition = _arrivals.TryGetValue(card.Uid, out var at) ? at : HandCenter(0);
                    _arrivals.Remove(card.Uid);
                    _cards.Add(card.Uid, view);
                    CardCreated(view);
                }
                view.Show(card);
                view.Glow(BattleHighlights.Of(_highlights.Cards, card.Uid));
            }
            LayoutHand();
        }

        // A fan; the hovered and the selected cards rise out of it.
        private void LayoutHand()
        {
            var hand = _shown.Sides[0].Hand;
            var gap = Math.Min(150, 1080f / Math.Max(1, hand.Count));
            var order = 0;
            for (var i = 0; i < hand.Count; i++)
            {
                var view = _cards[hand[i].Uid];
                view.transform.SetSiblingIndex(order++);
                if (view.Uid == Dragged)
                    continue;
                var offset = i - (hand.Count - 1) / 2f;
                var x = 960 + offset * gap;
                if (view.Uid == _highlights.RaisedCard)
                    view.MoveTo(new Vector2(x, _highlights.RaisedLow ? -1010 : -930), 0);
                else if (view.Uid == Hovered)
                    view.MoveTo(new Vector2(x, -1040), 0);
                else
                    view.MoveTo(new Vector2(x, -1084 - offset * offset * gap * .014f), -offset * Math.Min(3.5f, 18f / hand.Count));
            }
            if (Dragged != null && _cards.TryGetValue(Dragged, out var dragged))
                dragged.transform.SetAsLastSibling();
        }

        private void ShowEnemyHand()
        {
            var count = _shown.Sides[1].HandCount;
            while (_enemyHand.Count > count)
            {
                UnityEngine.Object.Destroy(_enemyHand[_enemyHand.Count - 1].gameObject);
                _enemyHand.RemoveAt(_enemyHand.Count - 1);
            }
            while (_enemyHand.Count < count)
            {
                var card = Ui.Image("EnemyCard", _board, _art["Board/card_back"], 0, 0, 120, 180);
                card.rectTransform.anchoredPosition = HandCenter(1);
                _enemyHand.Add(card);
            }
            var gap = Math.Min(100, 900f / Math.Max(1, count));
            for (var i = 0; i < count; i++)
            {
                var offset = i - (count - 1) / 2f;
                var rect = _enemyHand[i].rectTransform;
                rect.SetAsFirstSibling();
                rect.localRotation = Quaternion.Euler(0, 0, offset * Math.Min(3, 16f / count));
                var place = new Vector2(960 + offset * gap, 20 + offset * offset * gap * .012f);
                if ((rect.anchoredPosition - place).sqrMagnitude > 1)
                    Ui.MoveTo(rect, place, Motion.Layout);
            }
        }

        private void ShowBoard()
        {
            var alive = _shown.Sides.SelectMany(side => side.Board).Select(minion => minion.Uid).ToList();
            foreach (var gone in _minions.Keys.Except(alive).ToList())
                UnityEngine.Object.Destroy(TakeMinion(gone).gameObject);
            for (var owner = 0; owner < 2; owner++)
            {
                foreach (var minion in _shown.Sides[owner].Board)
                {
                    if (!_minions.TryGetValue(minion.Uid, out var view))
                    {
                        view = MinionView.Create(_board, _art, minion, owner);
                        view.Rect.anchoredPosition = Place(_shown, owner, minion.Uid);
                        _minions.Add(minion.Uid, view);
                        MinionCreated(view);
                    }
                    view.Show(minion);
                    view.Glow(BattleHighlights.Of(_highlights.Minions, minion.Uid));
                }
            }
            LayoutBoard();
        }

        private void LayoutBoard()
        {
            for (var owner = 0; owner < 2; owner++)
            {
                var board = _shown.Sides[owner].Board;
                var gap = owner == 0 ? Gap : null;
                var count = board.Count + (gap == null ? 0 : 1);
                for (var i = 0; i < board.Count; i++)
                    if (_minions.TryGetValue(board[i].Uid, out var view))
                        view.MoveTo(Place(owner, gap != null && i >= gap ? i + 1 : i, count));
            }
        }

        public void StopMotion()
        {
            foreach (var view in _minions.Values)
                view.Rest();
            foreach (var hero in _heroes)
                hero.Rest();
            Tween.StopAll(_board);
            _board.localPosition = Vector3.zero;
        }
    }
}
