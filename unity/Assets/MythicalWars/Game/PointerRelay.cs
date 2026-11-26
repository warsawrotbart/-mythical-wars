using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MythicalWars.Game
{
    // Clicks, hover and drag of one view; what they mean is decided by the battle screen.
    internal sealed class PointerRelay : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        // Where the last event happened, in screen coordinates.
        public static Vector2 Position { get; private set; }

        public Action Clicked;
        public Action RightClicked;
        public Action<bool> Hovered;
        public Action DragStarted;
        public Action Dragging;
        public Action<PointerEventData> DragEnded;

        private bool _dragged;

        public void OnPointerClick(PointerEventData data)
        {
            Position = data.position;
            if (_dragged)
                return;
            if (data.button == PointerEventData.InputButton.Left)
                Clicked?.Invoke();
            else if (data.button == PointerEventData.InputButton.Right)
                RightClicked?.Invoke();
        }

        public void OnPointerEnter(PointerEventData data)
        {
            Hovered?.Invoke(true);
        }

        public void OnPointerExit(PointerEventData data)
        {
            Hovered?.Invoke(false);
        }

        public void OnBeginDrag(PointerEventData data)
        {
            Position = data.position;
            _dragged = true;
            if (data.button == PointerEventData.InputButton.Left)
                DragStarted?.Invoke();
        }

        public void OnDrag(PointerEventData data)
        {
            Position = data.position;
            if (data.button == PointerEventData.InputButton.Left)
                Dragging?.Invoke();
        }

        public void OnEndDrag(PointerEventData data)
        {
            Position = data.position;
            _dragged = false;
            if (data.button == PointerEventData.InputButton.Left)
                DragEnded?.Invoke(data);
        }
    }
}
