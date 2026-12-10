using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Player
{
    // PlayerWindUpSkill, FINE AIM (config: Fine Aim). Two layers:
    //   base   where the cursor or a stick points. Keyboard / mouse players follow the cursor from frame one.
    //   nudge  A / D, ← / →, d-pad turn the base a little (FineAimRules). Kept when the base moves: no snapping.
    // The mouse never takes over from a gamepad player. Off = the old aim (UpdateAim).
    public abstract partial class PlayerWindUpSkill
    {
        private InputAction nudgeAction; // Player/AimNudge: -1 left, +1 right
        private InputAction moveAction;  // only to tell the left stick from WASD
        private FineAimRules.HoldState nudgeHold;
        private Vector2 fineBase;        // where cursor / stick point
        private float fineOffset;        // nudges, deg, counter-clockwise positive
        private bool fineFollowsCursor;  // wind-up started on keyboard / mouse

        private void FindFineAimActions()
        {
            nudgeAction = PlayerControls.Find(this, null, "Player/AimNudge");
            moveAction = PlayerControls.Find(this, null, "Player/Move");
        }

        private void StartFineAim()
        {
            fineBase = AimDirection;
            fineOffset = 0f;
            nudgeHold = default;
            InputDevice device = skill.activeControl?.device;
            fineFollowsCursor = Settings.MouseAim && (device is Keyboard || device is Mouse);
        }

        private void UpdateFineAim()
        {
            CursorValid = false;
            if (fineFollowsCursor && AimInput.TryGetCursorWorld(skill, out Vector2 cursor))
            {
                CursorValid = true;
                CursorPoint = cursor;
                Vector2 toCursor = cursor - FeetCenter;
                if (toCursor.sqrMagnitude > 0.01f) fineBase = toCursor.normalized;
            }
            else if (AimInput.TryGetStick(aimStick, out Vector2 stick))
            {
                fineBase = TurnToward(fineBase, stick);
            }
            else if (TryGetMoveStick(out Vector2 leftStick))
            {
                fineBase = TurnToward(fineBase, leftStick);
            }

            fineOffset += FineAimRules.Turn(ref nudgeHold, ReadNudge(), Time.unscaledDeltaTime, Settings.Nudge);
            fineOffset = Mathf.DeltaAngle(0f, fineOffset); // keep it in -180..180
            AimDirection = Quaternion.Euler(0f, 0f, fineOffset) * fineBase;
        }

        /// <summary>-1 left, +1 right, 0 none.</summary>
        private int ReadNudge()
        {
            float value = nudgeAction != null ? nudgeAction.ReadValue<float>() : 0f;
            return value > 0.5f ? 1 : value < -0.5f ? -1 : 0;
        }

        /// <summary>Left stick only: WASD are nudges here, not a direction.</summary>
        private bool TryGetMoveStick(out Vector2 direction)
        {
            direction = Vector2.zero;
            if (moveAction == null || moveAction.activeControl == null || moveAction.activeControl.device is Keyboard)
                return false;
            return AimInput.TryGetStick(moveAction, out direction);
        }

        private string FineAimSummary =>
            $"{(fineFollowsCursor ? "cursor" : "sticks")} + nudge {fineOffset:+0.0;-0.0;0}°";
    }
}
