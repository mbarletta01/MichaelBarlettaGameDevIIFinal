using System;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>Scene questions a trip asks. Answered by PlayerRicochetSkill (.Targeting.cs); a fake room in tests.</summary>
    public interface IRicochetTripWorld
    {
        Vector2 TargetCenter(Hurtbox target);

        /// <summary>Our centre when touching `target` from the `approachFrom` side.</summary>
        Vector2 ContactPointOn(Hurtbox target, Vector2 approachFrom);

        /// <summary>Free distance along `dir` before a wall (up to `distance`). `ignoreA/B` aren't walls.</summary>
        float ClearDistance(Vector2 from, Vector2 dir, float distance, Hurtbox ignoreA, Hurtbox ignoreB);

        /// <summary>Curve bend, straightened until it clears walls.</summary>
        Vector2 KeepCurveOffWalls(Vector2 from, Vector2 control, Vector2 to, Hurtbox ignoreA, Hurtbox ignoreB);

        /// <summary>Curve bend, pushed sideways until it clears enemy bodies (walls still clear). None found: unchanged.</summary>
        Vector2 KeepCurveOffBodies(Vector2 from, Vector2 control, Vector2 to, Hurtbox target, Hurtbox lastHit, out BodyPath path);
    }

    /// <summary>How a hop's curve met enemy bodies.</summary>
    public enum BodyPath
    {
        Clear,         // never crossed one
        Bent,          // pushed sideways around one
        PassesThrough, // no clean bend: flies through (collision is off, so safe)
    }

    public enum TripKind
    {
        Launch,   // right after release
        AfterHit, // bounce off the last hit
        Reroute,  // re-aimed mid-flight
    }

    public struct TripRequest
    {
        public TripKind Kind;
        public Vector2 From;
        public Vector2 SetOffDirection;  // carom off the last hit, or the aim
        public Hurtbox Target;
        public Hurtbox LastHit;          // null before the first hit
        public bool FirstHit;
        public float Beat;               // seconds until the hit
        public Vector2 FallbackSide;     // side to touch if unclear
        public Vector2 IncomingVelocity; // re-aim carries on with this
        public float ApproachDistance;   // last trip's farthest from its target: sets the launch
    }

    public struct TripPose
    {
        public Vector2 Position;
        public bool Steering; // false = pulling back, facing the target
    }

    /// <summary>
    /// One hop between hits. The skill fixes the beat; this fills it. No presses, hits or Rigidbody here.
    ///   First hit: pull back, then a straight rush, hit on arrival.
    ///   Every other hop: launch back off the hit, then one parabola, landing on the beat.
    /// Tested in RicochetTripMotionTests. Maths: RicochetFlowRules. Walls near the target: .Walls.cs.
    /// </summary>
    public partial class RicochetTripMotion
    {
        private const int ApproachSamples = 16; // arc measuring resolution
        private const float OverrunAllowed = 0.25f; // run-on past the beat, share of the hop

        private readonly RicochetSkillConfig config;
        private readonly IRicochetTripWorld world;

        private TripRequest request;
        private Vector2 control;  // parabola bend
        private Vector2 side;     // target centre -> touching side
        private Vector2 end;      // touching point, follows the target
        private bool rush;        // first hit: straight rush
        private float pullTime;   // rush pull-back (s)

        public RicochetTripMotion(RicochetSkillConfig config, IRicochetTripWorld world)
        {
            this.config = config;
            this.world = world;
            MakeWallChecks(); // .Walls.cs
        }

        /// <summary>This hop's launch was turned away from its target (Min Launch Angle To Target).</summary>
        public bool LaunchSteered { get; private set; }

        /// <summary>How this hop met enemy bodies (Keep Arcs Off Bodies).</summary>
        public BodyPath BodyPath { get; private set; }

        /// <summary>Hop length in seconds.</summary>
        public float Duration { get; private set; }

        /// <summary>Face this way while pulling back.</summary>
        public Vector2 FacingTarget => -side;

        /// <summary>Velocity at the touch (tiles/s). Knockback uses it.</summary>
        public Vector2 ArrivalVelocity
        {
            get
            {
                if (!rush) return RicochetFlowRules.ArrivalVelocity(control, end, Duration);
                Vector2 start = request.From + side * (pullTime > 0f ? config.LaunchPullBackDistance : 0f);
                return (end - start) / Mathf.Max(Duration - pullTime, 0.0001f);
            }
        }

        /// <summary>Farthest this trip gets from its touching point (tiles). Next launch = a share of it.</summary>
        public float ApproachDistance
        {
            get
            {
                float farthest = Vector2.Distance(request.From, end);
                if (rush) return farthest;
                for (int i = 1; i < ApproachSamples; i++)
                    farthest = Mathf.Max(farthest, Vector2.Distance(RicochetRules.Bezier(request.From, control, end, i / (float)ApproachSamples), end));
                return farthest;
            }
        }

        /// <summary>Plans the trip. Returns a log line.</summary>
        public string Start(TripRequest trip)
        {
            request = trip;
            LaunchSteered = false;
            LaunchTurn = TouchTurn = 0f;
            LaunchDistance = WantedLaunch = 0f;
            BodyPath = BodyPath.Clear;
            Duration = Mathf.Max(trip.Beat, 0.0001f);
            rush = config.FirstHitOnArrival && trip.FirstHit;
            pullTime = rush && trip.Kind == TripKind.Launch ? config.LaunchPullBackTime : 0f;
            string target = trip.Target != null ? trip.Target.name : "target";

            if (rush)
            {
                Aim(trip.From);
                return $"Ricochet first hit on {target}: rush, arriving in {Duration:0.00}s";
            }
            return $"Ricochet hop to {target}: {PlanArc()}";
        }

        /// <summary>Where to be `t` seconds in. The end follows a sliding target.</summary>
        public TripPose Step(float t, float dt)
        {
            end = ContactPoint();
            if (!rush)
                return new TripPose { Position = ArcAt(t), Steering = true };
            if (t < pullTime)
            {
                Vector2 pulled = request.From + side * config.LaunchPullBackDistance;
                float eased = 1f - (1f - t / pullTime) * (1f - t / pullTime); // ease out
                return new TripPose { Position = Vector2.Lerp(request.From, pulled, eased), Steering = false };
            }
            Vector2 start = pullTime > 0f ? request.From + side * config.LaunchPullBackDistance : request.From;
            float along = Mathf.Clamp01((t - pullTime) / Mathf.Max(Duration - pullTime, 0.0001f));
            return new TripPose { Position = Vector2.Lerp(start, end, along), Steering = true };
        }

        // ---------- The arc ----------

        private string PlanArc()
        {
            Vector2 from = request.From;
            float incoming = request.IncomingVelocity.magnitude;
            Vector2 bounce;
            string launch;
            if (request.Kind == TripKind.Reroute && incoming > 0.01f)
            {
                // Re-aim: keep flying, curve to the new target.
                bounce = request.IncomingVelocity;
                Aim(RicochetFlowRules.ParabolaControl(from, bounce, Duration));
                FindRoomBehindTouch(ref bounce, Vector2.zero, 0f); // .Walls.cs
                launch = "re-aimed";
            }
            else
            {
                // Launch back as far as we came; a wall in the way turns it (.Walls.cs).
                Vector2 carom = Direction(request.SetOffDirection);
                Vector2 toTarget = world.TargetCenter(request.Target) - from;
                Vector2 dir = RicochetFlowRules.SteerLaunchAway(carom, toTarget, config.MinLaunchAngleToTarget);
                float steered = Vector2.Angle(carom, dir);
                LaunchSteered = steered > 0.5f;
                float wanted = RicochetFlowRules.ReboundDistance(request.ApproachDistance, config.ReboundPerTile,
                    config.MinRebound, config.MaxRebound);
                float distance = world.ClearDistance(from, dir, wanted, request.Target, request.LastHit);
                if (distance < wanted - 0.01f) dir = TurnOffWall(dir, toTarget, wanted, ref distance);
                WantedLaunch = wanted;
                LaunchDistance = distance;
                bounce = SolveLaunch(dir, distance);
                FindRoomBehindTouch(ref bounce, dir, distance);
                launch = $"launched {distance:0.0} tiles" + (distance < wanted - 0.01f ? $" (wall, wanted {wanted:0.0})" : "") +
                         (LaunchSteered ? $", turned {steered:0}° off the target line" : "") +
                         (LaunchTurn > 0f ? $", turned {LaunchTurn:0}° off a wall" : "") +
                         $" at {bounce.magnitude:0.0} tiles/s";
            }
            if (TouchTurn > 0f) launch += $", touch moved {TouchTurn:0}° round the target (no room behind)";

            Vector2 bend = RicochetFlowRules.ParabolaControl(from, bounce, Duration);
            Vector2 offWalls = world.KeepCurveOffWalls(from, bend, end, request.Target, request.LastHit);
            control = world.KeepCurveOffBodies(from, offWalls, end, request.Target, request.LastHit, out BodyPath bodies);
            BodyPath = bodies;
            return $"came {request.ApproachDistance:0.0} tiles, {launch}" + (offWalls != bend ? " (straightened: wall)" : "") +
                   (bodies == BodyPath.Bent ? $" (bent {Vector2.Distance(offWalls, control):0.0} tiles around a body)" : "") +
                   (bodies == BodyPath.PassesThrough ? " (passes through a body: no clear bend)" : "") +
                   $", {RicochetRules.BezierLength(from, control, end):0.0} tiles in {Duration:0.00}s, " +
                   $"hits at {ArrivalVelocity.magnitude:0.0} tiles/s";
        }

        /// <summary>Touch the target on the side `toward` is on (else ours).</summary>
        private void Aim(Vector2 toward)
        {
            Vector2 center = world.TargetCenter(request.Target);
            Vector2 fromTarget = toward - center;
            if (fromTarget.sqrMagnitude < 0.0001f) fromTarget = request.From - center;
            SetSide(fromTarget.sqrMagnitude > 0.0001f ? fromTarget.normalized : request.FallbackSide);
        }

        private void SetSide(Vector2 touchSide)
        {
            side = touchSide;
            end = ContactPoint();
        }

        private Vector2 ContactPoint() => world.ContactPointOn(request.Target, world.TargetCenter(request.Target) + side);

        /// <summary>Bounce for a launch: solve, then re-solve for the side the curve really arrives on.</summary>
        private Vector2 SolveLaunch(Vector2 dir, float distance)
        {
            Vector2 from = request.From;
            Aim(from + dir * distance);
            Vector2 bounce = RicochetFlowRules.BounceForRebound(from, dir, end, Duration, distance);
            Aim(RicochetFlowRules.ParabolaControl(from, bounce, Duration));
            return RicochetFlowRules.BounceForRebound(from, dir, end, Duration, distance);
        }

        /// <summary>
        /// Bezier walked evenly in time = constant pull: fast off the hit, slow in the turn, fast in.
        /// Runs on past the beat: a stop on the target between physics steps read as a 0-speed hit.
        /// </summary>
        private Vector2 ArcAt(float t) =>
            RicochetRules.Bezier(request.From, control, end, Mathf.Clamp(t / Duration, 0f, 1f + OverrunAllowed));

        private Vector2 Direction(Vector2 v) => v.sqrMagnitude > 0.0001f ? v.normalized : -request.FallbackSide;
    }
}
