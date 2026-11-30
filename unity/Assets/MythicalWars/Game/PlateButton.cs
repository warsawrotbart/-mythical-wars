using System;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // A button that tells its state instead of tinting itself: any change of interactable, the pointer or the choice reaches the look.
    internal sealed class PlateButton : Button
    {
        private ButtonState _state;
        private bool _chosen;

        // The state and whether it is set at once, without motion.
        public Action<ButtonState, bool> Changed;

        public bool Chosen
        {
            get => _chosen;
            set
            {
                if (_chosen == value)
                    return;
                _chosen = value;
                Changed?.Invoke(_state, false);
            }
        }

        // Called by Selectable from OnEnable on, before the look is bound: then there is no one to tell.
        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            switch (state)
            {
                case SelectionState.Highlighted:
                    _state = ButtonState.Hover;
                    break;
                case SelectionState.Pressed:
                    _state = ButtonState.Press;
                    break;
                case SelectionState.Disabled:
                    _state = ButtonState.Off;
                    break;
                // A clicked button stays selected in the event system: it looks at rest.
                default:
                    _state = ButtonState.Rest;
                    break;
            }
            Changed?.Invoke(_state, instant);
        }
    }
}
