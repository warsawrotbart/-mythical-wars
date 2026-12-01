using System;
using System.Collections.Generic;
using MythicalWars.Engine.Cards;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // Card faces in five columns under a mask. Three rows of views are made once and take the cards of the rows they come to:
    // scrolling neither creates nor destroys anything.
    internal sealed class CardGrid : MonoBehaviour, IScrollHandler
    {
        private const float X = 60;
        private const float Y = 276;
        private const float Width = 1250;
        private const float Height = 720;
        private const float CardWidth = 232;
        private const float ColumnStep = 254;
        private const float RowStep = 372;
        private const int Columns = 5;
        private const int PoolRows = 3;
        private const int VisibleRows = 2;
        private const float BarX = 1318;
        private const float BarWidth = 10;
        private const float ThumbMin = 40;
        private const float Glide = .18f;
        // A card under the pointer rises and grows a little in its slot, in a gold light; the mask leaves room for them.
        private const float Rise = 10;
        private const float Grow = .03f;
        private const float CopiesSize = 56;
        private static readonly Color Lit = new Color(Ui.Gold.r, Ui.Gold.g, Ui.Gold.b, .6f);
        private static readonly Vector4 Room = new Vector4(-28, -12, -28, -16);
        private static readonly Vector2Int Softness = new Vector2Int(0, 8);

        private static readonly Color Dimmed = new Color(.45f, .45f, .45f);

        private readonly CardView[] _views = new CardView[Columns * PoolRows];
        private readonly Image[] _faces = new Image[Columns * PoolRows];
        private readonly GameObject[] _plates = new GameObject[Columns * PoolRows];
        private readonly float[] _lifts = new float[Columns * PoolRows];
        private readonly TextMeshProUGUI[] _counts = new TextMeshProUGUI[Columns * PoolRows];
        private readonly int[] _rows = new int[PoolRows];
        private IReadOnlyList<CardDefinition> _cards = Array.Empty<CardDefinition>();
        private int _rowCount;
        private int _target;
        private float _position;
        private RectTransform _bar;
        private RectTransform _thumb;
        private Camera _camera;
        private float _grab;
        private GameObject _empty;

        public Action<CardDefinition> Clicked;
        public Action<CardDefinition> RightClicked;
        // How many copies of the card the open deck has, and whether the card cannot be added; null — nothing is shown.
        public Func<CardDefinition, int> Copies;
        public Func<CardDefinition, bool> Refused;

        private int Last => Mathf.Max(0, _rowCount - VisibleRows);

        public static CardGrid Create(Transform parent, BattleArt art)
        {
            var window = Ui.Panel("Grid", parent, null, Color.clear, X, Y, Width, Height, true);
            var mask = window.gameObject.AddComponent<RectMask2D>();
            mask.padding = Room;
            mask.softness = Softness;
            var grid = window.gameObject.AddComponent<CardGrid>();
            for (var i = 0; i < grid._views.Length; i++)
            {
                var slot = i;
                var view = CardView.Create(window.transform, art, null, null, CardWidth);
                view.Pointer.Clicked = () => grid.Click(slot, grid.Clicked);
                view.Pointer.RightClicked = () => grid.Click(slot, grid.RightClicked);
                view.Pointer.Hovered = over => grid.Hover(slot, over);
                view.gameObject.SetActive(false);
                grid._views[i] = view;
                grid._faces[i] = view.transform.Find("Face").GetComponent<Image>();
                // The copies sit on a medallion in the lower right corner, over the small print and clear of the rules text.
                var plate = Ui.Plate("Copies", view.transform, CardWidth - 80, 316, CopiesSize, Ui.Gold);
                grid._plates[i] = plate.gameObject;
                grid._counts[i] = Ui.Number("Count", plate, "", 28, 0, -1, CopiesSize, CopiesSize);
            }
            grid._empty = Ui.Text("Empty", window.transform, CardLocalization.Text("Нет карт по выбранным фильтрам.", "Няма карт паводле выбраных фільтраў.", "Brak kart pasujących do filtrów.", "No cards match the selected filters."), 30, 0, 0, Width, Height).gameObject;
            grid._empty.SetActive(false);
            grid._bar = Ui.Panel("Bar", parent, null, new Color(0, 0, 0, .45f), BarX, Y, BarWidth, Height, true).rectTransform;
            grid._thumb = Ui.Panel("Thumb", grid._bar, null, Ui.Bronze, 0, 0, BarWidth, ThumbMin, true).rectTransform;
            // The facet of the thumb, its borders made narrow enough for the thin bar.
            var facet = Ui.Panel("Bevel", grid._thumb, EffectSprites.Bevel, Color.white, 0, 0, BarWidth, ThumbMin);
            facet.type = Image.Type.Sliced;
            facet.pixelsPerUnitMultiplier = EffectSprites.Bevel.border.x * 2 / (BarWidth - 2);
            facet.rectTransform.anchorMin = Vector2.zero;
            facet.rectTransform.anchorMax = Vector2.one;
            facet.rectTransform.sizeDelta = Vector2.zero;
            facet.rectTransform.anchoredPosition = Vector2.zero;
            var drag = grid._thumb.gameObject.AddComponent<PointerRelay>();
            drag.DragStarted = grid.Grab;
            drag.Dragging = grid.Drag;
            drag.DragEnded = _ => grid.Release();
            grid._camera = window.canvas.rootCanvas.worldCamera;
            return grid;
        }

        // A new list starts from its first row.
        public void Show(IReadOnlyList<CardDefinition> cards)
        {
            _cards = cards;
            _rowCount = (cards.Count + Columns - 1) / Columns;
            _target = 0;
            Tween.StopAll(this);
            _empty.SetActive(cards.Count == 0);
            _thumb.sizeDelta = new Vector2(BarWidth, Mathf.Clamp(Height * VisibleRows / Mathf.Max(1, _rowCount), ThumbMin, Height));
            for (var i = 0; i < _rows.Length; i++)
                _rows[i] = -1;
            Layout(0);
        }

        public void OnScroll(PointerEventData data)
        {
            if (data.scrollDelta.y == 0)
                return;
            var target = Mathf.Clamp(_target + (data.scrollDelta.y > 0 ? -1 : 1), 0, Last);
            if (target == _target)
                return;
            _target = target;
            GlideTo(target);
        }

        private void GlideTo(int row)
        {
            Tween.StopAll(this);
            if (GameSettings.ReducedMotion)
                Layout(row);
            else
                Tween.Custom(this, _position, row, Glide, (grid, value) => grid.Layout(value), Ease.OutCubic, useUnscaledTime: true);
        }

        // Position is the row at the top of the window, in rows. Only views whose row changed take new cards.
        private void Layout(float position)
        {
            _position = position;
            var top = Mathf.FloorToInt(position);
            for (var row = top; row < top + PoolRows; row++)
            {
                var slot = row % PoolRows;
                var bind = _rows[slot] != row;
                _rows[slot] = row;
                var y = (row - position) * RowStep;
                for (var column = 0; column < Columns; column++)
                {
                    var view = _views[slot * Columns + column];
                    var index = row * Columns + column;
                    if (bind)
                    {
                        // A view that takes another card is not under the pointer any more.
                        Settle(slot * Columns + column);
                        var shown = index < _cards.Count;
                        if (shown)
                        {
                            view.Bind(_cards[index].CardId);
                            Mark(slot * Columns + column, _cards[index]);
                        }
                        view.gameObject.SetActive(shown);
                    }
                    Ui.Place(view.Rect, column * ColumnStep, y - Rise * _lifts[slot * Columns + column]);
                }
            }
            var room = Height - _thumb.sizeDelta.y;
            Ui.Place(_thumb, 0, Last == 0 ? 0 : room * position / Last);
        }

        // The open deck changed: the copies and the refusals of the cards in view are drawn again.
        public void Refresh()
        {
            for (var i = 0; i < _views.Length; i++)
            {
                var index = _rows[i / Columns] * Columns + i % Columns;
                if (_rows[i / Columns] >= 0 && index < _cards.Count)
                    Mark(i, _cards[index]);
            }
        }

        private void Mark(int view, CardDefinition card)
        {
            var copies = Copies?.Invoke(card) ?? 0;
            _counts[view].text = copies > 0 ? "×" + copies : "";
            if (_plates[view].activeSelf != copies > 0)
                _plates[view].SetActive(copies > 0);
            _faces[view].color = Refused != null && Refused(card) ? Dimmed : Color.white;
        }

        // Less motion keeps only the light.
        private void Hover(int view, bool over)
        {
            var card = _views[view];
            card.Glow(over ? Lit : (Color?)null);
            Tween.StopAll(card);
            if (over)
                card.transform.SetAsLastSibling();
            var to = over && !GameSettings.ReducedMotion ? 1 : 0;
            if (GameSettings.ReducedMotion)
                Lift(view, to);
            else
                Tween.Custom(card, _lifts[view], to, Motion.Lift, (_, value) => Lift(view, value), Ease.OutCubic, useUnscaledTime: true);
        }

        private void Settle(int view)
        {
            var card = _views[view];
            Tween.StopAll(card);
            card.Glow(null);
            _lifts[view] = 0;
            card.Rect.localScale = Vector3.one;
        }

        // The slot is moved, not the card: the layout places it again on every scroll.
        private void Lift(int view, float share)
        {
            _lifts[view] = share;
            var card = _views[view];
            card.Rect.localScale = Vector3.one * (1 + Grow * share);
            var row = _rows[view / Columns];
            if (row >= 0)
                Ui.Place(card.Rect, view % Columns * ColumnStep, (row - _position) * RowStep - Rise * share);
        }

        private void Click(int view, Action<CardDefinition> action)
        {
            var index = _rows[view / Columns] * Columns + view % Columns;
            if (index >= 0 && index < _cards.Count)
                action?.Invoke(_cards[index]);
        }

        // The thumb is held where it was taken.
        private void Grab()
        {
            Tween.StopAll(this);
            var top = -_thumb.anchoredPosition.y - _thumb.sizeDelta.y / 2;
            _grab = Pointer() - top;
        }

        private void Drag()
        {
            var room = Height - _thumb.sizeDelta.y;
            if (room <= 0 || Last == 0)
                return;
            var top = Mathf.Clamp(Pointer() - _grab, 0, room);
            Layout(Last * top / room);
        }

        private void Release()
        {
            _target = Mathf.Clamp(Mathf.RoundToInt(_position), 0, Last);
            GlideTo(_target);
        }

        // The pointer, down from the top of the bar.
        private float Pointer()
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_bar, PointerRelay.Position, _camera, out var local);
            return Height / 2 - local.y;
        }
    }
}
