using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace GarlicGame.Player
{
    /// <summary>The real controls behind an action (remaps applied). Works while the action is off (menus).</summary>
    public static class ActionControls
    {
        private static readonly InputControl[] None = new InputControl[0];

        /// <summary>Every control `action` is bound to now.</summary>
        public static IReadOnlyList<InputControl> Of(InputAction action) =>
            action != null ? (IReadOnlyList<InputControl>)action.controls : None;

        /// <summary>Fills `into` with `action`'s buttons that went down this frame. True if any.</summary>
        public static bool PressedThisFrame(InputAction action, List<InputControl> into)
        {
            into.Clear();
            if (action == null) return false;
            foreach (InputControl control in action.controls)
                if (control is ButtonControl button && button.wasPressedThisFrame) into.Add(control);
            return into.Count > 0;
        }

        /// <summary>Two actions share any control (Interact + slot 2 on Y).</summary>
        public static bool Share(InputAction a, InputAction b) => SharedButtonRules.SharesAny(Of(a), Of(b));
    }
}
