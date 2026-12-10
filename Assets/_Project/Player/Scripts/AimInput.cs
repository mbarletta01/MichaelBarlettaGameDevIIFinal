using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Player
{
    /// <summary>
    /// Shared aim inputs: world cursor and the Aim stick (rebindable). Skills choose which wins.
    /// Co-op: `mine` picks the asking player's actions, so P2 never reads P1's mouse.
    /// </summary>
    public static class AimInput
    {
        /// <summary>The owner's Player/Aim action, or null.</summary>
        public static InputAction FindAimAction(Component owner) => PlayerControls.Find(owner, null, "Player/Aim");

        /// <summary>Aim stick direction, past its dead zone.</summary>
        public static bool TryGetStick(InputAction aim, out Vector2 direction)
        {
            direction = aim != null ? aim.ReadValue<Vector2>() : Vector2.zero;
            if (direction.sqrMagnitude < 0.0001f) return false;
            direction.Normalize();
            return true;
        }

        /// <summary>Mouse moved more than `threshold` (px²) this frame, and it's this player's?</summary>
        public static bool MouseMoved(InputAction mine, float threshold) =>
            Mouse.current != null && PlayerControls.UsesMouse(mine) && Mouse.current.delta.ReadValue().sqrMagnitude > threshold;

        /// <summary>Cursor world position, if over the game view and this player's.</summary>
        public static bool TryGetCursorWorld(InputAction mine, out Vector2 world)
        {
            world = Vector2.zero;
            Camera cam = Camera.main;
            if (Mouse.current == null || cam == null || !PlayerControls.UsesMouse(mine)) return false;

            // Outside or zero-size view: ScreenToWorldPoint would log errors.
            Vector2 screen = Mouse.current.position.ReadValue();
            Rect view = cam.pixelRect;
            if (view.width <= 0f || view.height <= 0f || !view.Contains(screen)) return false;

            world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
            return true;
        }
    }
}
