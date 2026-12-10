using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Player
{
    /// <summary>
    /// This player's buttons. Player scripts get actions via PlayerControls.Find, never the shared asset directly.
    ///   Player 1: project-wide actions, every device (same as no component).
    ///   Player 2+: own copy from CoopJoin, limited to their pad, same remaps.
    /// </summary>
    public class PlayerControls : MonoBehaviour
    {
        private InputActionAsset ownActions; // a joined player's copy; null = the project-wide actions

        /// <summary>This player's actions.</summary>
        public InputActionAsset Actions => ownActions != null ? ownActions : InputSystem.actions;

        /// <summary>Give a joining player their own actions. Call before enabling the player.</summary>
        public void UseOwnActions(InputActionAsset actions) => ownActions = actions;

        /// <summary>Owner's action: `reference` (found in the owner's copy) if set, else `fallbackName`.</summary>
        public static InputAction Find(Component owner, InputActionReference reference, string fallbackName)
        {
            InputActionAsset actions = ActionsOf(owner);
            if (reference != null && reference.action != null)
            {
                // Copies keep action ids, so the reference resolves in this copy.
                InputAction own = actions != null ? actions.FindAction(reference.action.id) : null;
                return own ?? reference.action;
            }
            return actions != null && !string.IsNullOrEmpty(fallbackName) ? actions.FindAction(fallbackName) : null;
        }

        /// <summary>Actions of `owner`'s player (project-wide without PlayerControls).</summary>
        public static InputActionAsset ActionsOf(Component owner)
        {
            PlayerControls controls = owner != null ? owner.GetComponentInParent<PlayerControls>() : null;
            return controls != null ? controls.Actions : InputSystem.actions;
        }

        /// <summary>Does the mouse belong to `action`'s player? P1 yes; gamepad joiners no.</summary>
        public static bool UsesMouse(InputAction action)
        {
            InputActionAsset actions = action?.actionMap?.asset;
            if (actions == null || actions.devices == null) return true;
            foreach (InputDevice device in actions.devices.Value)
                if (device is Mouse) return true;
            return false;
        }

        private void OnDestroy()
        {
            if (ownActions != null) Destroy(ownActions); // a joined player's copy goes with them
        }
    }
}
