using GarlicGame.Player;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>RicochetFlowRules: steady, then faster and tighter; launch and parabola.</summary>
    public class RicochetFlowRulesTests
    {
        private const int Steady = 4;

        [Test]
        public void Gap_IsTheSameForTheSteadyHits()
        {
            for (int i = 0; i < Steady; i++)
                Assert.AreEqual(0.5f, RicochetFlowRules.Gap(i, Steady, 0.5f, 0.04f, 0.3f), 1e-5f, $"gap {i}");
        }

        [Test]
        public void Gap_SpeedsUpAfterTheSteadyHits_DownToTheFastest()
        {
            Assert.AreEqual(0.48f, RicochetFlowRules.Gap(Steady, Steady, 0.5f, 0.04f, 0.3f), 1e-5f);
            Assert.AreEqual(0.4608f, RicochetFlowRules.Gap(Steady + 1, Steady, 0.5f, 0.04f, 0.3f), 1e-5f);
            Assert.AreEqual(0.3f, RicochetFlowRules.Gap(200, Steady, 0.5f, 0.04f, 0.3f), 1e-5f);
        }

        [Test]
        public void Gap_FastestAboveSteady_NeverSlowsDown()
        {
            Assert.AreEqual(0.5f, RicochetFlowRules.Gap(10, Steady, 0.5f, 0.1f, 0.9f), 1e-5f);
        }

        [Test]
        public void Window_IsFullForTheSteadyHits_ThenShrinks()
        {
            Assert.AreEqual(1f, RicochetFlowRules.WindowScale(Steady - 1, Steady, 0.2f, 0.35f, 0.017f), 1e-5f);
            Assert.AreEqual(0.8f, RicochetFlowRules.WindowScale(Steady, Steady, 0.2f, 0.35f, 0.017f), 1e-5f);
            Assert.AreEqual(0.64f, RicochetFlowRules.WindowScale(Steady + 1, Steady, 0.2f, 0.35f, 0.017f), 1e-5f);
        }

        [Test]
        public void Window_EndsFramePerfect_NeverNarrower()
        {
            float scale = RicochetFlowRules.WindowScale(500, Steady, 0.2f, 0.35f, 0.017f);
            Assert.AreEqual(0.017f, scale * 0.35f, 1e-5f, "the whole window is Tightest Window wide");
        }

        [Test]
        public void Rebound_IsAsFarAsHowHardItHit_WithinLimits()
        {
            Assert.AreEqual(2.4f, RicochetFlowRules.ReboundDistance(16f, 0.15f, 0.75f, 5f), 1e-4f);
            Assert.AreEqual(0.75f, RicochetFlowRules.ReboundDistance(2f, 0.15f, 0.75f, 5f), 1e-4f, "never below the minimum");
            Assert.AreEqual(5f, RicochetFlowRules.ReboundDistance(100f, 0.15f, 0.75f, 5f), 1e-4f, "never above the maximum");
        }

        [Test]
        public void BounceForRebound_ReachesThatFarBack_AndStillLands()
        {
            // Target 4 right; launch 3 left; 0.5 s.
            Vector2 from = Vector2.zero, to = new Vector2(4f, 0f);
            Vector2 bounce = RicochetFlowRules.BounceForRebound(from, Vector2.left, to, 0.5f, 3f);
            Vector2 control = RicochetFlowRules.ParabolaControl(from, bounce, 0.5f);
            Assert.AreEqual(3f, RicochetFlowRules.ReachAlong(from, control, to, Vector2.left), 0.01f, "launched 3 tiles back");
            Assert.AreEqual(0f, Vector2.Angle(Vector2.left, bounce), 0.01f, "along the bounce");

            Vector2 further = RicochetFlowRules.BounceForRebound(from, Vector2.left, to, 0.5f, 4.5f);
            Assert.Greater(further.magnitude, bounce.magnitude, "further back in the same beat = faster");
        }

        [Test]
        public void BounceForRebound_NeverLeavesSlowerThanTheHopNeeds()
        {
            // Bounce straight at a target 4 away: launch adds nothing, but leaves at the average 8 tiles/s.
            Vector2 bounce = RicochetFlowRules.BounceForRebound(Vector2.zero, Vector2.right, new Vector2(4f, 0f), 0.5f, 1f);
            Assert.AreEqual(8f, bounce.magnitude, 1e-3f);
        }

        [Test]
        public void Knockback_IsAShareOfTheHitSpeed_Capped()
        {
            Assert.AreEqual(10f, RicochetFlowRules.KnockbackFor(20f, 0.5f, 20f), 1e-4f);
            Assert.AreEqual(20f, RicochetFlowRules.KnockbackFor(60f, 0.5f, 20f), 1e-4f);
        }

        [Test]
        public void Knockback_NeverBelowTheMinimum_MinimumNeverAboveTheCap()
        {
            Assert.AreEqual(6f, RicochetFlowRules.KnockbackFor(4f, 0.5f, 20f, 6f), 1e-4f, "slow hit still pushes");
            Assert.AreEqual(10f, RicochetFlowRules.KnockbackFor(20f, 0.5f, 20f, 6f), 1e-4f, "fast hit unchanged");
            Assert.AreEqual(5f, RicochetFlowRules.KnockbackFor(0f, 0.5f, 5f, 6f), 1e-4f, "cap wins");
        }

        [Test]
        public void SteerLaunch_LeavesALaunchAlreadyWideOfTheTarget()
        {
            Vector2 carom = Vector2.up;
            Assert.AreEqual(carom, RicochetFlowRules.SteerLaunchAway(carom, Vector2.right, 90f));
        }

        [Test]
        public void SteerLaunch_TurnsALaunchAtTheTargetOutToTheMinimumAngle()
        {
            // Target dead ahead-ish, slightly to the right of the carom: turn left, away from it.
            Vector2 toTarget = Vector2.right;
            Vector2 carom = Quaternion.Euler(0f, 0f, 20f) * Vector2.right;
            Vector2 steered = RicochetFlowRules.SteerLaunchAway(carom, toTarget, 90f);
            Assert.AreEqual(90f, Vector2.Angle(toTarget, steered), 0.01f);
            Assert.Greater(Vector2.SignedAngle(toTarget, steered), 0f, "same side the carom leaned to");
            Assert.AreEqual(1f, steered.magnitude, 1e-4f);
        }

        [Test]
        public void SteerLaunch_DeadOn_PicksASide()
        {
            Vector2 steered = RicochetFlowRules.SteerLaunchAway(Vector2.right, Vector2.right, 90f);
            Assert.AreEqual(90f, Vector2.Angle(Vector2.right, steered), 0.01f);
        }

        [Test]
        public void BendCandidates_StepOutSideways_NearestFirst_SameSideFirst()
        {
            var bends = new System.Collections.Generic.List<Vector2>();
            // Chord along +x, curve bending up (+y): first try further up, then down.
            RicochetFlowRules.BendCandidates(Vector2.zero, new Vector2(2f, 1f), new Vector2(4f, 0f), 0.5f, 2, bends);
            Assert.AreEqual(4, bends.Count);
            Assert.AreEqual(new Vector2(2f, 1.5f), bends[0]);
            Assert.AreEqual(new Vector2(2f, 0.5f), bends[1]);
            Assert.AreEqual(new Vector2(2f, 2f), bends[2]);
            Assert.AreEqual(new Vector2(2f, 0f), bends[3]);
        }

        [Test]
        public void SteerLaunch_ZeroIsOff()
        {
            Assert.AreEqual(Vector2.right, RicochetFlowRules.SteerLaunchAway(Vector2.right, Vector2.right, 0f));
        }

        [Test]
        public void Parabola_LeavesAtTheBounce_LandsOnTheBeat_UnderAConstantPull()
        {
            Vector2 from = Vector2.zero, to = new Vector2(4f, 0f), v0 = new Vector2(0f, 10f);
            const float beat = 0.5f;
            Vector2 control = RicochetFlowRules.ParabolaControl(from, v0, beat);
            Vector2 At(float t) => RicochetRules.Bezier(from, control, to, t / beat);

            const float h = 0.001f;
            Vector2 startVelocity = (At(h) - At(0f)) / h;
            Assert.Less(Vector2.Distance(v0, startVelocity), 0.1f, "leaves at the bounce velocity");
            Assert.Less(Vector2.Distance(to, At(beat)), 1e-4f, "lands on the beat");

            // Constant pull: same acceleration throughout.
            const float slice = 0.01f; // wider than h: a second difference over a tiny slice is float noise
            Vector2 Accel(float t) => (At(t + slice) - 2f * At(t) + At(t - slice)) / (slice * slice);
            Assert.Less(Vector2.Distance(Accel(0.1f), Accel(0.4f)), 0.5f);

            Vector2 arrival = RicochetFlowRules.ArrivalVelocity(control, to, beat);
            Assert.Less(Vector2.Distance(arrival, (At(beat) - At(beat - h)) / h), 0.1f, "arrival velocity matches");
        }

        // ---------- Room off walls ----------

        private static float AngleOf(Vector2 v) => Vector2.SignedAngle(Vector2.right, v);

        [Test]
        public void FanOut_NearestFirst_LeanSideFirst()
        {
            var fan = new System.Collections.Generic.List<Vector2>();
            RicochetFlowRules.FanOut(Vector2.right, -1f, 30f, 90f, fan);
            float[] expected = { -30f, 30f, -60f, 60f, -90f, 90f };
            Assert.AreEqual(expected.Length, fan.Count);
            for (int i = 0; i < expected.Length; i++) Assert.AreEqual(expected[i], AngleOf(fan[i]), 0.01f, $"candidate {i}");
        }

        [Test]
        public void FanOut_ZeroMaxTurn_IsOff()
        {
            var fan = new System.Collections.Generic.List<Vector2> { Vector2.up };
            RicochetFlowRules.FanOut(Vector2.right, 1f, 15f, 0f, fan);
            Assert.AreEqual(0, fan.Count);
        }

        [Test]
        public void LaunchFan_OriginalFirst_LeansOffTheTarget_DropsOnesTooCloseToIt()
        {
            // Launch up, target right: lean is counter-clockwise (further from the target). 60° / 30° / 0° are too close.
            var fan = new System.Collections.Generic.List<Vector2>();
            RicochetFlowRules.LaunchFan(Vector2.up, Vector2.right, 90f, 30f, 90f, fan);
            float[] expected = { 90f, 120f, 150f, 180f };
            Assert.AreEqual(expected.Length, fan.Count);
            for (int i = 0; i < expected.Length; i++)
                Assert.AreEqual(expected[i], Mathf.Abs(AngleOf(fan[i])), 0.01f, $"candidate {i}");
        }

        [Test]
        public void PickLaunch_TakesTheFirstWithFullRoom()
        {
            var fan = new System.Collections.Generic.List<Vector2> { Vector2.up, Vector2.left, Vector2.down };
            int pick = RicochetFlowRules.PickLaunch(fan, 2f, d => d == Vector2.up ? 0.3f : 2f, (d, r) => true, out float room);
            Assert.AreEqual(1, pick);
            Assert.AreEqual(2f, room, 1e-4f);
        }

        [Test]
        public void PickLaunch_SkipsOnesWhoseCurveWouldBeStraightened()
        {
            var fan = new System.Collections.Generic.List<Vector2> { Vector2.up, Vector2.left, Vector2.down };
            int pick = RicochetFlowRules.PickLaunch(fan, 2f, d => d == Vector2.up ? 0.3f : 2f, (d, r) => d != Vector2.left, out _);
            Assert.AreEqual(2, pick);
        }

        [Test]
        public void PickLaunch_NoneWithFullRoom_TakesTheMostRoom_EarlierWinsTies()
        {
            var fan = new System.Collections.Generic.List<Vector2> { Vector2.up, Vector2.left, Vector2.down, Vector2.right };
            float Room(Vector2 d) => d == Vector2.left || d == Vector2.right ? 1.2f : 0.4f;
            int pick = RicochetFlowRules.PickLaunch(fan, 2f, Room, (d, r) => true, out float room);
            Assert.AreEqual(1, pick);
            Assert.AreEqual(1.2f, room, 1e-4f);
        }

        [Test]
        public void TouchSideFan_TurnsTowardWhereWeComeFromFirst()
        {
            // Touching on top, coming from the left: try top-left before top-right.
            var fan = new System.Collections.Generic.List<Vector2>();
            RicochetFlowRules.TouchSideFan(Vector2.up, Vector2.left, 15f, 30f, fan);
            Assert.AreEqual(105f, AngleOf(fan[0]), 0.01f);
            Assert.AreEqual(75f, AngleOf(fan[1]), 0.01f);
        }

        [Test]
        public void NoSteadyHits_ShrinksFromTheFirstHit()
        {
            Assert.AreEqual(0.8f, RicochetFlowRules.WindowScale(0, 0, 0.2f, 0.35f, 0.017f), 1e-5f);
            Assert.AreEqual(0.48f, RicochetFlowRules.Gap(0, 0, 0.5f, 0.04f, 0.3f), 1e-5f);
        }
    }
}
