using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Player
{
    // PlayerRicochetSkill, TRIP: drives RicochetTripMotion each physics step. Late-press miss, re-aim, hit on the beat,
    // facing, wall stop / corner slip, chain slow motion.
    public partial class PlayerRicochetSkill
    {
        private RicochetTripMotion trip; // made in Awake
        private float tripStartTime;
        private float chainSlowStart;    // real time
        private Vector2 tripVelocity;    // last step's velocity: a re-aim carries on with it
        private bool wallStopReported;   // log once per trip
        private bool cornerSlipReported; // log once per trip
        private int cornerSlips;         // this chain, for F1
        private int steeredLaunches;     // this chain, for F1
        private int bodyBends, bodyPassThroughs; // this chain, for F1
        private int wallStops;           // this chain, for F1
        private int turnedLaunches, touchSidesSkipped; // this chain, for F1

        /// <summary>Fly to `target`, touching it at `nextHitTime`.</summary>
        private void StartTrip(TripKind kind, Vector2 setOffDirection)
        {
            tripStartTime = Time.time;
            wallStopReported = false;
            cornerSlipReported = false;
            if (hitsDone == 0)
                cornerSlips = wallStops = steeredLaunches = bodyBends = bodyPassThroughs = turnedLaunches = touchSidesSkipped = 0;
            string summary = trip.Start(new TripRequest
            {
                Kind = kind,
                From = FeetCenter,
                SetOffDirection = setOffDirection,
                Target = target,
                LastHit = lastHit,
                FirstHit = hitsDone == 0,
                Beat = Mathf.Max(nextHitTime - tripStartTime, Time.fixedDeltaTime),
                FallbackSide = -travelDirection,
                IncomingVelocity = tripVelocity,
                ApproachDistance = trip.ApproachDistance, // trip that just landed
            });
            if (trip.LaunchSteered) steeredLaunches++;
            if (trip.LaunchTurn > 0f) turnedLaunches++;
            if (trip.TouchTurn > 0f) touchSidesSkipped++;
            if (trip.BodyPath == BodyPath.Bent) bodyBends++;
            if (trip.BodyPath == BodyPath.PassesThrough) bodyPassThroughs++;
            if (setOffDirection.sqrMagnitude > 0.0001f) movement.SetFacing(setOffDirection);
            GameLog.Write(LogCategory.Skills, summary, this);
        }

        private void TripStep(float dt)
        {
            float now = Time.time;

            // Late window closed with no press.
            if (awaitingLatePress && now - lastImpactTime > LandedWindowAfter)
            {
                Record(LandedWindowAfter, Verdict.Miss);
                missWasLate = true;
                Miss("MISS");
                return;
            }

            if (!IsTargetable(target) && !Reroute()) return; // target gone: another, same beat
            if (now >= nextHitTime)
            {
                HitOnBeat();
                return;
            }

            if (replaying)
            {
                QuickReplayStep(now, dt); // .Replay.cs
                return;
            }

            // Collision is off: never step into a wall. Corners are slid round; the beat never moves.
            TripPose pose = trip.Step(now + dt - tripStartTime, dt);
            Vector2 to = MoveAroundWalls(FeetCenter, pose.Position, ColliderOf(target), ColliderOf(lastHit), out WallResult wall);
            ReportWall(wall, to);
            Vector2 velocity = (to - FeetCenter) / dt;
            body.linearVelocity = velocity;
            tripVelocity = velocity;
            if (pose.Steering && velocity.sqrMagnitude > 0.01f) travelDirection = velocity.normalized;
            movement.SetFacing(pose.Steering ? travelDirection : trip.FacingTarget);
        }

        /// <summary>Log once per trip: a wall stop, or a corner slip.</summary>
        private void ReportWall(WallResult wall, Vector2 at)
        {
            if (wall == WallResult.SlippedPastCorner)
            {
                cornerSlips++;
                if (cornerSlipReported) return;
                cornerSlipReported = true;
                GameLog.Write(LogCategory.Skills, $"Ricochet slipped past a corner at {at.x:0.0},{at.y:0.0} " +
                                                  $"(Corner Slip {config.CornerSlip:0.00} tiles), beat unchanged", this);
            }
            else if (wall == WallResult.Stopped && !wallStopReported)
            {
                wallStopReported = true;
                wallStops++; // trips stopped, not steps
                GameLog.Write(LogCategory.Skills, $"Ricochet stopped at a wall at {at.x:0.0},{at.y:0.0}", this);
            }
        }

        /// <summary>First hit time: pull-back + rush at Launch Speed. Shared with the preview.</summary>
        private float FirstHitDelay(Hurtbox h, Vector2 from)
        {
            float distance = Vector2.Distance(from, ContactPointOn(h, from)) + config.LaunchPullBackDistance;
            float rush = Mathf.Max(distance / Mathf.Max(config.LaunchSpeed, 0.1f), config.FirstHitMinDelay);
            return config.LaunchPullBackTime + rush;
        }

        /// <summary>Ease into Chain Time Scale while flying. Every frame. Through HitStop.</summary>
        private void UpdateChainSlowMotion()
        {
            if (config.ChainTimeScale >= 0.999f || replaying) return; // replay runs in real time
            if (!Tripping)
            {
                HitStop.ReleaseSlowMotion(this);
                return;
            }
            float ease = config.ChainSlowEase;
            float amount = ease > 0f ? Mathf.Clamp01((Time.unscaledTime - chainSlowStart) / ease) : 1f;
            HitStop.HoldSlowMotion(this, Mathf.Lerp(1f, config.ChainTimeScale, Mathf.SmoothStep(0f, 1f, amount)));
        }
    }
}
