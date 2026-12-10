using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>One ricochet trip in a fake room: one target (round or box), optional straight walls.</summary>
    public class RicochetTripMotionTests
    {
        /// <summary>Open floor, one target, walls as half-planes.</summary>
        private class FakeRoom : IRicochetTripWorld
        {
            public Vector2 Center = new Vector2(5f, 0f);
            public float TargetRadius = 0.5f;
            public Vector2? BoxSize; // set: a box target, touched like the real ContactPointOn
            public const float BodyRadius = 0.4f;

            private readonly List<(Vector2 outward, float at)> walls = new List<(Vector2, float)>();

            /// <summary>Solid where dot(p, outward) > at.</summary>
            public void AddWall(Vector2 outward, float at) => walls.Add((outward.normalized, at));

            public Vector2 TargetCenter(Hurtbox h) => Center;

            public Vector2 ContactPointOn(Hurtbox h, Vector2 approachFrom)
            {
                Vector2 side = (approachFrom - Center).normalized;
                if (BoxSize == null) return Center + side * (TargetRadius + BodyRadius);
                Vector2 half = BoxSize.Value * 0.5f;
                Vector2 probe = Center + side * (Mathf.Max(half.x, half.y) + 1f);
                Vector2 outline = Vector2.Max(Center - half, Vector2.Min(Center + half, probe));
                return outline + side * BodyRadius;
            }

            public float ClearDistance(Vector2 from, Vector2 dir, float distance, Hurtbox a, Hurtbox b)
            {
                foreach ((Vector2 outward, float at) in walls)
                {
                    float toward = Vector2.Dot(dir, outward);
                    if (toward <= 0f) continue;
                    distance = Mathf.Min(distance, Mathf.Max(0f, (at - BodyRadius - Vector2.Dot(from, outward)) / toward));
                }
                return distance;
            }

            /// <summary>Halve the bow until the curve fits, like the real one.</summary>
            public Vector2 KeepCurveOffWalls(Vector2 from, Vector2 control, Vector2 to, Hurtbox a, Hurtbox b)
            {
                for (int attempt = 0; attempt < 4; attempt++)
                {
                    if (CurveFits(from, control, to)) return control;
                    control = Vector2.Lerp(from, control, 0.5f);
                }
                return CurveFits(from, control, to) ? control : from;
            }

            private bool CurveFits(Vector2 from, Vector2 control, Vector2 to)
            {
                for (int i = 1; i <= 8; i++)
                    if (!BodyFits(RicochetRules.Bezier(from, control, to, i / 8f))) return false;
                return true;
            }

            /// <summary>A body centred at `p` doesn't overlap any wall.</summary>
            public bool BodyFits(Vector2 p, float slack = 0.001f)
            {
                foreach ((Vector2 outward, float at) in walls)
                    if (Vector2.Dot(p, outward) + BodyRadius > at + slack) return false;
                return true;
            }

            public Vector2? BodyBend; // set: pretend a body was in the way and this bend clears it
            public Vector2 KeepCurveOffBodies(Vector2 from, Vector2 control, Vector2 to, Hurtbox target, Hurtbox lastHit, out BodyPath path)
            {
                path = BodyBend.HasValue ? BodyPath.Bent : BodyPath.Clear;
                return BodyBend ?? control;
            }
        }

        private TestAssets assets;
        private GameObject targetObject;
        private Hurtbox target;
        private FakeRoom room;
        private RicochetSkillConfig config;

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            targetObject = new GameObject("Target");
            target = targetObject.AddComponent<Hurtbox>();
            room = new FakeRoom();
            config = assets.Make<RicochetSkillConfig>();
            SetFloat("launchPullBackTime", 0.18f);
            SetFloat("launchPullBackDistance", 0.3f);
            SetFloat("reboundPerTile", 0.4f);
            SetFloat("minRebound", 0.75f);
            SetFloat("maxRebound", 2.5f);
            var so = new SerializedObject(config);
            so.FindProperty("firstHitOnArrival").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(targetObject);
            assets.DestroyAll();
        }

        private RicochetTripMotion Trip(TripKind kind, Vector2 setOff, float beat, bool firstHit = false, float approach = 0f)
        {
            var trip = new RicochetTripMotion(config, room);
            trip.Start(new TripRequest
            {
                Kind = kind, From = Vector2.zero, SetOffDirection = setOff, Target = target, LastHit = null,
                FirstHit = firstHit, Beat = beat, FallbackSide = Vector2.left, ApproachDistance = approach,
            });
            return trip;
        }

        private void SetFloat(string field, float value)
        {
            var so = new SerializedObject(config);
            so.FindProperty(field).floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static float HighestY(RicochetTripMotion trip, float beat)
        {
            float highest = 0f;
            for (int i = 1; i <= 40; i++) highest = Mathf.Max(highest, trip.Step(beat * i / 40f, 0.001f).Position.y);
            return highest;
        }

        private static void AssertNear(Vector2 expected, Vector2 actual, float tolerance, string message = null)
        {
            Assert.LessOrEqual(Vector2.Distance(expected, actual), tolerance, $"{message} expected {expected}, got {actual}");
        }

        [Test]
        public void ComingFromFarther_LaunchesFurther()
        {
            // Bounce up, target to the right: farther approach, higher arc.
            RicochetTripMotion near = Trip(TripKind.AfterHit, Vector2.up, beat: 0.5f, approach: 2f);
            RicochetTripMotion far = Trip(TripKind.AfterHit, Vector2.up, beat: 0.5f, approach: 8f);
            Assert.Greater(HighestY(far, 0.5f), HighestY(near, 0.5f) + 0.5f);
        }

        [Test]
        public void ApproachDistance_CountsTheLaunch_ButSettles()
        {
            SetFloat("maxRebound", 50f);
            RicochetTripMotion trip = Trip(TripKind.AfterHit, Vector2.left, beat: 0.5f, approach: 5f);
            Assert.Greater(trip.ApproachDistance, 4.1f + 1.5f, "launch out the back counts");

            float approach = 5f;
            for (int i = 0; i < 12; i++)
                approach = Trip(TripKind.AfterHit, Vector2.left, beat: 0.5f, approach: approach).ApproachDistance;
            Assert.Less(approach, 4.1f / (1f - 0.4f) + 0.2f, "settles at chord / (1 - per tile)");
        }

        [Test]
        public void KeepsMovingThroughTheBeat_NeverSitsStillOnTheTarget()
        {
            // The step straddling the beat moves at ~arrival speed (a stop read as a 0-speed hit).
            RicochetTripMotion trip = Trip(TripKind.AfterHit, Vector2.up, beat: 0.5f, approach: 5f);
            const float step = 0.02f;
            float lastStepSpeed = Vector2.Distance(trip.Step(0.5f + step * 0.5f, step).Position,
                                                   trip.Step(0.5f - step * 0.5f, step).Position) / step;
            Assert.AreEqual(trip.ArrivalVelocity.magnitude, lastStepSpeed, trip.ArrivalVelocity.magnitude * 0.1f);
        }

        [Test]
        public void LaunchesAsFarBackAsItCameFrom()
        {
            // Bounce straight back (left), target right. 0.4 per tile: 3.75 → 1.5 back, 10 → 4.
            SetFloat("maxRebound", 5f);
            float FurthestBack(float cameFrom)
            {
                RicochetTripMotion trip = Trip(TripKind.AfterHit, Vector2.left, beat: 0.5f, approach: cameFrom);
                float furthest = 0f;
                for (int i = 1; i <= 50; i++) furthest = Mathf.Min(furthest, trip.Step(0.5f * i / 50f, 0.001f).Position.x);
                return -furthest;
            }
            Assert.AreEqual(1.5f, FurthestBack(3.75f), 0.1f);
            Assert.AreEqual(4f, FurthestBack(10f), 0.1f);
        }

        [Test]
        public void WallBehind_FanOff_ShortensTheLaunch()
        {
            SetFloat("launchFanMaxTurn", 0f);
            room.AddWall(Vector2.right, 1.4f); // wall just behind a launch to the right
            room.Center = new Vector2(-5f, 0f);
            RicochetTripMotion trip = Trip(TripKind.AfterHit, Vector2.right, beat: 0.5f, approach: 10f);
            float furthest = 0f;
            for (int i = 1; i <= 50; i++) furthest = Mathf.Max(furthest, trip.Step(0.5f * i / 50f, 0.001f).Position.x);
            Assert.LessOrEqual(furthest, 1.0f + 0.05f, "stops short of the wall (wall - body radius)");
        }

        [Test]
        public void IsFastOffTheHit_SlowerThroughTheTurn_FastIntoTheNext()
        {
            RicochetTripMotion trip = Trip(TripKind.AfterHit, Vector2.up, beat: 1f, approach: 8f);
            float SpeedAt(float t) => Vector2.Distance(trip.Step(t + 0.01f, 0.001f).Position, trip.Step(t, 0.001f).Position) / 0.01f;
            float start = SpeedAt(0f), middle = SpeedAt(0.5f), end = SpeedAt(0.98f);
            Assert.Less(middle, start * 0.7f, "slows through the turn");
            Assert.Less(middle, end * 0.7f, "speeds up into the hit");
            Assert.Greater(trip.ArrivalVelocity.magnitude, middle, "arrival is the fast end");
        }

        [Test]
        public void FliesTheWholeBeat_AndTouchesOnTheBeat()
        {
            SetFloat("minLaunchAngleToTarget", 0f); // straight-line hop: easy to check
            RicochetTripMotion trip = Trip(TripKind.AfterHit, Vector2.right, beat: 1f);
            Assert.AreEqual(1f, trip.Duration, 1e-4f);

            float lastX = float.NegativeInfinity;
            for (int i = 1; i < 10; i++)
            {
                TripPose pose = trip.Step(i * 0.1f, 0.001f);
                Assert.IsTrue(pose.Steering, $"still flying at {i * 0.1f:0.0}s");
                Assert.Greater(pose.Position.x, lastX, "always moving on, never waiting");
                lastX = pose.Position.x;
            }
            AssertNear(new Vector2(4.1f, 0f), trip.Step(1f, 0.001f).Position, 1e-3f, "touching the target on the beat");
        }

        [Test]
        public void EndFollowsASlidingTarget()
        {
            SetFloat("minLaunchAngleToTarget", 0f); // straight-line hop: easy to check
            RicochetTripMotion trip = Trip(TripKind.AfterHit, Vector2.right, beat: 1f);
            room.Center = new Vector2(6f, 0f); // knocked back a tile
            AssertNear(new Vector2(5.1f, 0f), trip.Step(1f, 0.02f).Position, 1e-3f, "lands on it where it is now");
        }

        [Test]
        public void BodyInTheWay_FliesTheBentCurve_StillTouchingOnTheBeat()
        {
            room.BodyBend = new Vector2(2f, 3f);
            RicochetTripMotion trip = Trip(TripKind.AfterHit, Vector2.up, beat: 0.5f, approach: 3f);
            Assert.AreEqual(BodyPath.Bent, trip.BodyPath);
            Vector2 middle = trip.Step(0.25f, 0.001f).Position;
            AssertNear(RicochetRules.Bezier(Vector2.zero, new Vector2(2f, 3f), trip.Step(0.5f, 0.001f).Position, 0.5f), middle, 1e-3f,
                "flies the bent curve");
            Assert.AreEqual(0.9f, Vector2.Distance(trip.Step(0.5f, 0.001f).Position, room.Center), 1e-3f, "still touches on the beat");
        }

        [Test]
        public void LaunchAtTheTarget_IsTurnedAside_AndHitsHarder()
        {
            // Bounce straight at the target: the launch eats the hop. Turned 90° it swings out and comes back in fast.
            SetFloat("minLaunchAngleToTarget", 0f);
            RicochetTripMotion straight = Trip(TripKind.AfterHit, Vector2.right, beat: 0.5f, approach: 3f);
            SetFloat("minLaunchAngleToTarget", 90f);
            RicochetTripMotion turned = Trip(TripKind.AfterHit, Vector2.right, beat: 0.5f, approach: 3f);

            Assert.IsFalse(straight.LaunchSteered);
            Assert.IsTrue(turned.LaunchSteered);
            Assert.Greater(turned.ArrivalVelocity.magnitude, straight.ArrivalVelocity.magnitude * 1.2f);
            Assert.AreEqual(0.9f, Vector2.Distance(turned.Step(0.5f, 0.001f).Position, room.Center), 1e-3f, "still touches on the beat");
        }

        [Test]
        public void Launch_PullsBack_ThenRushesIn_ArrivingOnTheBeat()
        {
            RicochetTripMotion trip = Trip(TripKind.Launch, Vector2.right, beat: 1f, firstHit: true);

            TripPose pulling = trip.Step(0.09f, 0.02f);
            Assert.IsFalse(pulling.Steering, "pulling back, facing the target");
            Assert.Less(pulling.Position.x, 0f, "away from the target");

            TripPose onBeat = trip.Step(1f, 0.02f);
            Assert.IsTrue(onBeat.Steering);
            AssertNear(new Vector2(4.1f, 0f), onBeat.Position, 1e-3f, "touching the target on the beat");
        }

        // ---------- Room off walls ----------

        /// <summary>Lone target hit again: from a touch point, bouncing `setOff`. 4.5 tiles came = 1.8 wanted.</summary>
        private RicochetTripMotion Hop(Vector2 from, Vector2 setOff, float approach = 4.5f)
        {
            var trip = new RicochetTripMotion(config, room);
            trip.Start(new TripRequest
            {
                Kind = TripKind.AfterHit, From = from, SetOffDirection = setOff.normalized, Target = target, LastHit = target,
                Beat = 0.5f, FallbackSide = -setOff.normalized, ApproachDistance = approach,
            });
            return trip;
        }

        private float RoomBehindTouch(RicochetTripMotion trip) => room.ClearDistance(trip.TouchPoint, trip.TouchSide, 10f, null, null);

        private void AssertKeepsLaunchAndTouchRoom(RicochetTripMotion trip, string where)
        {
            Assert.Greater(trip.WantedLaunch, 0f, $"{where}: launched");
            Assert.AreEqual(trip.WantedLaunch, trip.LaunchDistance, 0.02f, $"{where}: launch kept its wanted length");
            Assert.GreaterOrEqual(RoomBehindTouch(trip), 1f - 0.02f, $"{where}: room behind the touch");
        }

        [Test]
        public void WallBehind_TurnsTheLaunch_KeepingItsLength()
        {
            room.AddWall(Vector2.right, 1.4f);
            room.Center = new Vector2(-5f, 0f);
            RicochetTripMotion trip = Trip(TripKind.AfterHit, Vector2.right, beat: 0.5f, approach: 10f);
            Assert.Greater(trip.LaunchTurn, 0f, "turned");
            Assert.LessOrEqual(trip.LaunchTurn, 90f, "within Launch Fan Max Turn");
            Assert.AreEqual(trip.WantedLaunch, trip.LaunchDistance, 0.02f, "full length");
            float furthest = 0f;
            for (int i = 1; i <= 50; i++) furthest = Mathf.Max(furthest, trip.Step(0.5f * i / 50f, 0.001f).Position.x);
            Assert.LessOrEqual(furthest, 1.0f + 0.05f, "never into the wall");
        }

        [TestCase(0f)]
        [TestCase(90f)]
        [TestCase(180f)]
        [TestCase(270f)]
        public void LoneTarget_OneTileFromAWall_KeepsLaunchAndTouchRoom(float wallAngle)
        {
            // 1 x 1 target, wall one tile off its face. Start touching it near that face, bouncing toward the wall.
            SetFloat("minRoomBehindTouch", 1f);
            Quaternion turn = Quaternion.Euler(0f, 0f, wallAngle);
            Vector2 up = turn * Vector2.up;
            room.BoxSize = Vector2.one;
            room.AddWall(up, Vector2.Dot(room.Center, up) + 1.5f);
            Vector2 startSide = turn * new Vector2(-1f, 0.35f).normalized;
            Vector2 from = room.ContactPointOn(target, room.Center + startSide);
            RicochetTripMotion trip = Hop(from, turn * new Vector2(-0.3f, 1f));
            AssertKeepsLaunchAndTouchRoom(trip, $"wall at {wallAngle}°");
        }

        // Boss base: 9 x 2.5 slab flush under the top wall (PT_07_Boss).
        private void SlabUnderWall()
        {
            SetFloat("minRoomBehindTouch", 1f);
            room.Center = new Vector2(5f, 6.75f);
            room.BoxSize = new Vector2(9f, 2.5f);
            room.AddWall(Vector2.up, 8f);
        }

        [Test]
        public void Slab_FromBelow_KeepsLaunchAndTouchRoom()
        {
            SlabUnderWall();
            AssertKeepsLaunchAndTouchRoom(Hop(new Vector2(3f, 5.1f), new Vector2(0.3f, -1f)), "below");
        }

        [TestCase(-1f)]
        [TestCase(1f)]
        public void Slab_FromEachEnd_KeepsLaunchAndTouchRoom(float end)
        {
            SlabUnderWall();
            Vector2 from = new Vector2(5f + end * 4.9f, 6.75f);
            AssertKeepsLaunchAndTouchRoom(Hop(from, new Vector2(end, 0.3f)), end < 0f ? "left end" : "right end");
        }

        [TestCase(-1f)]
        [TestCase(1f)]
        public void Slab_NearEachTopCorner_TurnsOffTheWall_KeepsLaunchAndTouchRoom(float end)
        {
            // Bouncing up-and-out off the end, right under the wall: the old launch was ~0.1 tiles.
            SlabUnderWall();
            Vector2 from = new Vector2(5f + end * 4.9f, 7.55f);
            RicochetTripMotion trip = Hop(from, new Vector2(end * 0.6f, 0.8f));
            Assert.Greater(trip.LaunchTurn, 0f, "turned off the wall");
            AssertKeepsLaunchAndTouchRoom(trip, end < 0f ? "top-left corner" : "top-right corner");
        }

        [Test]
        public void TouchSideFacingAWall_IsMovedRoundTheTarget()
        {
            // Launch has room; the curve would touch the target's top-left, right under a wall.
            room.BoxSize = Vector2.one;
            room.AddWall(Vector2.up, 1.3f);
            Vector2 from = new Vector2(2f, -1f), setOff = new Vector2(-0.5f, 0.86f);

            SetFloat("minRoomBehindTouch", 0f);
            RicochetTripMotion off = Hop(from, setOff);
            Assert.Less(RoomBehindTouch(off), 1f, "setup: with the check off, the touch faces the wall");
            Assert.AreEqual(0f, off.TouchTurn, "0 = off");

            SetFloat("minRoomBehindTouch", 1f);
            RicochetTripMotion on = Hop(from, setOff);
            Assert.Greater(on.TouchTurn, 0f, "moved");
            Assert.GreaterOrEqual(RoomBehindTouch(on), 1f - 0.02f, "room behind the touch");
            AssertNear(on.TouchPoint, on.Step(0.5f, 0.001f).Position, 1e-3f, "lands on the moved touch point on the beat");
        }

        // ---------- Whole chain: garlic between a wall and the target ----------
        // Playtest bug: dummy ~1.5 tiles from a wall, garlic on the wall side. Each launch goes back toward the wall
        // with < 1.8 tiles of room; with the fan off it was "launched 0.0 tiles".

        private const int ChainHops = 10;

        /// <summary>Shipped rebound numbers (RicochetSkillConfig.asset) so wanted launches match the game.</summary>
        private void UseShippedRebound()
        {
            SetFloat("reboundPerTile", 0.556f);
            SetFloat("minRebound", 1.77f);
            SetFloat("maxRebound", 2.5f);
            SetFloat("minLaunchAngleToTarget", 90f);
        }

        /// <summary>1 x 1 dummy at the origin, wall 1.5 tiles off its left face; optional wall 1.5 tiles over its top.</summary>
        private void DummyNearWall(bool corner)
        {
            UseShippedRebound();
            room.Center = Vector2.zero;
            room.BoxSize = Vector2.one;
            room.AddWall(Vector2.left, 2f);
            if (corner) room.AddWall(Vector2.up, 2f);
        }

        /// <summary>
        /// Hop after hop on the one target, chained like the real skill / path preview:
        /// next hop sets off from the touch point, caromed off the target, carrying ApproachDistance.
        /// </summary>
        private List<RicochetTripMotion> Chain(Vector2 startSide)
        {
            var hops = new List<RicochetTripMotion>();
            Vector2 from = room.ContactPointOn(target, room.Center + startSide);
            Vector2 setOff = startSide.normalized;
            float approach = 4.5f;
            for (int i = 0; i < ChainHops; i++)
            {
                RicochetTripMotion hop = Hop(from, setOff, approach);
                hops.Add(hop);
                Vector2 end = hop.Step(hop.Duration, 0.001f).Position;
                Vector2 heading = hop.ArrivalVelocity.sqrMagnitude > 0.0001f ? hop.ArrivalVelocity : room.Center - from;
                setOff = RicochetRules.CaromDirection(heading.normalized, end, room.Center);
                from = end;
                approach = hop.ApproachDistance;
            }
            return hops;
        }

        private void AssertWholeChainHasRoom(List<RicochetTripMotion> hops, string where)
        {
            for (int i = 0; i < hops.Count; i++)
            {
                RicochetTripMotion hop = hops[i];
                AssertKeepsLaunchAndTouchRoom(hop, $"{where}, hop {i + 1}");
                for (int s = 1; s <= 40; s++)
                {
                    Vector2 p = hop.Step(hop.Duration * s / 40f, 0.001f).Position;
                    Assert.IsTrue(room.BodyFits(p, 0.05f), $"{where}, hop {i + 1}: inside a wall at {p}");
                }
            }
        }

        private static float ShortestLaunch(List<RicochetTripMotion> hops)
        {
            float shortest = float.MaxValue;
            foreach (RicochetTripMotion hop in hops) shortest = Mathf.Min(shortest, hop.LaunchDistance);
            return shortest;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Chain_BetweenWallAndDummy_FanOff_ReproducesTheShortLaunch(bool corner)
        {
            // Setup check: proves this room really is the bug case.
            DummyNearWall(corner);
            SetFloat("launchFanMaxTurn", 0f);
            SetFloat("minRoomBehindTouch", 0f);
            List<RicochetTripMotion> hops = Chain(corner ? new Vector2(-1f, 0.4f) : Vector2.left);
            Assert.Less(ShortestLaunch(hops), 1f, "with the fix off, some launch is pinned short against the wall");
        }

        [Test]
        public void Chain_BetweenWallAndDummy_EveryHopKeepsLaunchAndTouchRoom()
        {
            DummyNearWall(corner: false);
            SetFloat("launchFanMaxTurn", 90f);
            SetFloat("minRoomBehindTouch", 1f);
            List<RicochetTripMotion> hops = Chain(Vector2.left);
            AssertWholeChainHasRoom(hops, "wall");
            Assert.Greater(hops[0].LaunchTurn, 0f, "first launch, straight at the wall, is turned");
        }

        [TestCase(90f)]
        public void Chain_InACorner_NoLaunchIsPinned(float maxTurn)
        {
            // Corner pocket: first launch gets ~1.2 of 2.5 tiles (no full-length direction in the fan); must still clear 1.
            DummyNearWall(corner: true);
            SetFloat("launchFanMaxTurn", maxTurn);
            SetFloat("minRoomBehindTouch", 1f);
            List<RicochetTripMotion> hops = Chain(new Vector2(-1f, 0.4f));
            var launches = new StringBuilder();
            foreach (RicochetTripMotion hop in hops)
                launches.Append($"{hop.LaunchDistance:0.00}/{hop.WantedLaunch:0.00} (turn {hop.LaunchTurn:0}°)  ");
            TestContext.WriteLine($"max turn {maxTurn}: {launches}");
            Assert.GreaterOrEqual(ShortestLaunch(hops), 1f, $"a launch was pinned: {launches}");
            for (int i = 0; i < hops.Count; i++)
                for (int s = 1; s <= 40; s++)
                    Assert.IsTrue(room.BodyFits(hops[i].Step(hops[i].Duration * s / 40f, 0.001f).Position, 0.05f),
                        $"corner, hop {i + 1}: inside a wall");
        }
    }
}
