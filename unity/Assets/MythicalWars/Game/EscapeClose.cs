using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MythicalWars.Game
{
    // Esc closes the top window only: the one opened last.
    internal sealed class EscapeClose : MonoBehaviour
    {
        private static readonly List<EscapeClose> Open = new List<EscapeClose>();
        private static int _closedFrame = -1;

        private Action _close;

        public static void Add(GameObject window, Action close)
        {
            window.AddComponent<EscapeClose>()._close = close;
        }

        private void OnEnable()
        {
            Open.Add(this);
        }

        private void OnDisable()
        {
            Open.Remove(this);
        }

        private void Update()
        {
            if (Open[Open.Count - 1] != this || _closedFrame == Time.frameCount)
                return;
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
                return;
            _closedFrame = Time.frameCount;
            _close?.Invoke();
        }
    }
}
