using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using GarlicGame.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Player
{
    // PlayerAttack, aim: click = cursor (Aim At Mouse On Click), else Aim stick, movement, facing.
    // Lights pick once at start; heavies follow aim while charging.
    // Aim assist: bends toward the likeliest enemy (AimAssistRules). Enemies only. Heavies only with Assist Heavies.
    // On/off: PlayerOptions.AimAssist; strength: AttackInput asset.
    public partial class PlayerAttack
    {
        private InputAction aimStick; // gamepad Aim action; null if unbound
        private readonly List<Hurtbox> assistFound = new List<Hurtbox>();
        private readonly List<Vector2> assistOffsets = new List<Vector2>();
        private readonly List<Hurtbox> assistTargets = new List<Hurtbox>();
        private string lastAssist = "-"; // for the F1 overlay

        private Vector2 Aim()
        {
            if (aimStick == null) aimStick = AimInput.FindAimAction(this);
            if (input.AimAtMouseOnClick && pressWasMouse && TryGetCursorDirection(out Vector2 toCursor)) return toCursor;
            if (AimInput.TryGetStick(aimStick, out Vector2 stick)) return stick;
            if (movement.MoveDirection != Vector2.zero) return movement.MoveDirection.normalized;
            return movement.Facing;
        }

        /// <summary>Light attack start: mouse aim snapped (Mouse Aim Snap), and you face it. Assist from this step.</summary>
        private Vector2 LightDirection(AttackMoveSettings light)
        {
            movement.FaceInputDirection();
            Vector2 direction = Aim();
            if (input.AimAtMouseOnClick && pressWasMouse) direction = Snap(direction, input.MouseAimSnap);
            direction = Assist(direction, light);
            movement.SetFacing(direction); // dodge / guard afterwards face where you attacked
            return direction;
        }

        /// <summary>Heavy release: assisted only with Assist Heavies.</summary>
        private Vector2 HeavyDirection() => input.AssistHeavies ? Assist(Aim(), charging) : Aim();

        /// <summary>Bend `aim` toward the likeliest enemy. Reach / angle from `move`, else Attack Input.</summary>
        private Vector2 Assist(Vector2 aim, AttackMoveSettings move)
        {
            float range = move != null ? move.AssistRangeOr(input.AssistRange) : input.AssistRange;
            float angle = move != null ? move.AssistAngleOr(input.AssistAngle) : input.AssistAngle;
            AimAssistMode mode = PlayerOptions.AimAssist;
            if (mode == AimAssistMode.Off) { lastAssist = "off (player setting)"; return aim; }
            if (mode == AimAssistMode.ControllerOnly && pressWasMouse) { lastAssist = "mouse aim (Controller only)"; return aim; }
            Vector2 from = context.BodyCenter;
            HitScan.Circle(from, range, assistFound);
            assistOffsets.Clear();
            assistTargets.Clear();
            foreach (Hurtbox h in assistFound)
            {
                if (h == null || !h.isActiveAndEnabled || h.Team == Team.Player || h.Team == Team.World) continue;
                if (h.Health != null && h.Health.IsDead) continue;
                Vector2 at = h.Collider != null ? (Vector2)h.Collider.bounds.center : (Vector2)h.transform.position;
                assistOffsets.Add(at - from);
                assistTargets.Add(h);
            }

            Vector2 bent = AimAssistRules.Bend(aim, assistOffsets, angle, range, input.AssistStrength, out int picked);
            if (picked < 0) { lastAssist = $"no enemy within {angle:0}° / {range:0.#} tiles ({assistOffsets.Count} near)"; return aim; }
            float degrees = Vector2.Angle(aim, bent);
            lastAssist = $"bent {degrees:0}° toward {assistTargets[picked].name}";
            if (degrees >= 1f) GameLog.Write(LogCategory.Skills, $"Aim assist: {lastAssist}", this);
            return bent;
        }

        private bool TryGetCursorDirection(out Vector2 direction)
        {
            direction = Vector2.zero;
            if (!AimInput.TryGetCursorWorld(attack, out Vector2 cursor)) return false;
            Vector2 delta = cursor - context.BodyCenter;
            if (delta.sqrMagnitude < 0.01f) return false; // cursor on top of the player: fall back
            direction = delta.normalized;
            return true;
        }

        private static Vector2 Snap(Vector2 direction, AimSnap snap)
        {
            if (snap == AimSnap.Free) return direction;
            float step = snap == AimSnap.EightWay ? 45f : 90f;
            float angle = Mathf.Round(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg / step) * step * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }
    }
}
