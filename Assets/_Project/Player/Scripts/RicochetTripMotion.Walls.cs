using System;
using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Player
{
    // RicochetTripMotion, WALLS: keep the garlic from getting pinned between a target and a wall.
    //   Blocked launch: turned (Launch Fan Step / Max Turn) instead of shortened.
    //   Touch side with no room behind it for the next launch (Min Room Behind Touch): moved round the target.
    // Picking rules: RicochetFlowRules.LaunchFan / PickLaunch / TouchSideFan.
    public partial class RicochetTripMotion
    {
        private readonly List<Vector2> fan = new List<Vector2>();
        private Func<Vector2, float> roomAlong;          // made once: no garbage per hop
        private Func<Vector2, float, bool> curveStaysBent;
        private float fanWanted;                         // launch length the fan is asked for

        /// <summary>Degrees this hop's launch was turned off a wall. 0 = not turned.</summary>
        public float LaunchTurn { get; private set; }

        /// <summary>Degrees this hop's touch side was moved round the target for room. 0 = not moved.</summary>
        public float TouchTurn { get; private set; }

        /// <summary>Launch length flown and wanted (tiles). 0 on rushes and re-aims.</summary>
        public float LaunchDistance { get; private set; }
        public float WantedLaunch { get; private set; }

        /// <summary>Where and on which side (target centre -> us) this hop touches.</summary>
        public Vector2 TouchPoint => end;
        public Vector2 TouchSide => side;

        private void MakeWallChecks()
        {
            roomAlong = dir => world.ClearDistance(request.From, dir, fanWanted, request.Target, request.LastHit);
            curveStaysBent = CurveStaysBent;
        }

        /// <summary>Wall in the way of `dir`: try fanned launches. Returns the pick; `distance` = its room.</summary>
        private Vector2 TurnOffWall(Vector2 dir, Vector2 toTarget, float wanted, ref float distance)
        {
            if (config.LaunchFanMaxTurn <= 0f) return dir;
            RicochetFlowRules.LaunchFan(dir, toTarget, config.MinLaunchAngleToTarget, config.LaunchFanStep,
                config.LaunchFanMaxTurn, fan);
            fanWanted = wanted;
            int pick = RicochetFlowRules.PickLaunch(fan, wanted, roomAlong, curveStaysBent, out float room);
            if (pick <= 0 || room <= distance + 0.01f) return dir; // 0 = the original
            LaunchTurn = Vector2.Angle(dir, fan[pick]);
            distance = room;
            return fan[pick];
        }

        /// <summary>The curve back from this launch isn't straightened by walls (KeepCurveOffWalls).</summary>
        private bool CurveStaysBent(Vector2 dir, float distance)
        {
            Vector2 bend = RicochetFlowRules.ParabolaControl(request.From, SolveLaunch(dir, distance), Duration);
            return world.KeepCurveOffWalls(request.From, bend, end, request.Target, request.LastHit) == bend;
        }

        /// <summary>
        /// Touch side has no room for the next launch: move it round the target, nearest first.
        /// Skips sides met more than Bend Max Arrival Angle off-centre. None roomy: as it was.
        /// `launchDir` zero = re-aim: the bounce stays.
        /// </summary>
        private void FindRoomBehindTouch(ref Vector2 bounce, Vector2 launchDir, float launchDistance)
        {
            float needed = config.MinRoomBehindTouch;
            if (needed <= 0f || config.LaunchFanMaxTurn <= 0f || RoomBehind(side, needed) >= needed - 0.01f) return;

            Vector2 center = world.TargetCenter(request.Target);
            Vector2 original = side;
            RicochetFlowRules.TouchSideFan(side, request.From - center, config.LaunchFanStep, config.LaunchFanMaxTurn, fan);
            foreach (Vector2 candidate in fan)
            {
                SetSide(candidate);
                Vector2 tried = launchDir != Vector2.zero
                    ? RicochetFlowRules.BounceForRebound(request.From, launchDir, end, Duration, launchDistance)
                    : bounce;
                Vector2 bend = RicochetFlowRules.ParabolaControl(request.From, tried, Duration);
                if (Vector2.Angle(end - bend, center - end) > config.BendMaxArrivalAngle) continue; // sideways touch
                if (RoomBehind(candidate, needed) < needed - 0.01f) continue;
                bounce = tried;
                TouchTurn = Vector2.Angle(original, candidate);
                return;
            }
            SetSide(original);
        }

        /// <summary>Free space out from the touch point on `touchSide` (tiles, up to `needed`).</summary>
        private float RoomBehind(Vector2 touchSide, float needed) => world.ClearDistance(end, touchSide, needed, request.Target, null);
    }
}
