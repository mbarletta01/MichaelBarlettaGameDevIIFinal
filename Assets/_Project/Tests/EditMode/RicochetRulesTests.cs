using System.Collections.Generic;
using GarlicGame.Player;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>RicochetRules: target picks, press judging, puzzle rhythm, carom.</summary>
    public class RicochetRulesTests
    {
        private static RouteCandidate C(float distance, float angle = 0f, bool visited = false, bool excluded = false) =>
            new RouteCandidate { Distance = distance, Angle = angle, Visited = visited, Excluded = excluded };

        private static int Pick(float maxDistance, float angleWeight, bool allowVisited, params RouteCandidate[] candidates) =>
            RicochetRules.PickBest(new List<RouteCandidate>(candidates), maxDistance, 180f, angleWeight, allowVisited);

        // ---------- Picking targets ----------

        [Test]
        public void NoBias_PicksNearest()
        {
            Assert.AreEqual(1, Pick(10f, 0f, true, C(3f), C(1f), C(2f)));
        }

        [Test]
        public void NothingInRange_PicksNothing()
        {
            Assert.AreEqual(-1, Pick(2f, 0f, true, C(3f), C(5f)));
            Assert.AreEqual(-1, Pick(2f, 0f, true), "no candidates at all");
        }

        [Test]
        public void Excluded_IsNeverPicked()
        {
            Assert.AreEqual(1, Pick(10f, 0f, true, C(1f, excluded: true), C(2f)));
        }

        [Test]
        public void NotYetHit_BeatsACloserOneAlreadyHit()
        {
            Assert.AreEqual(1, Pick(10f, 0f, true, C(1f, visited: true), C(4f)));
        }

        [Test]
        public void AlreadyHit_IsUsedWhenNothingElseIsLeft()
        {
            Assert.AreEqual(0, Pick(10f, 0f, true, C(1f, visited: true)));
        }

        [Test]
        public void AlreadyHit_IsNotUsedWhenRevisitsAreOff()
        {
            Assert.AreEqual(-1, Pick(10f, 0f, false, C(1f, visited: true)));
        }

        [Test]
        public void ForwardBias_FarTargetAhead_BeatsNearTargetToTheSide()
        {
            // 2 ahead vs 1.5 at 90°. Weight 1: side one scores 2.25.
            Assert.AreEqual(0, Pick(10f, 1f, true, C(2f, 0f), C(1.5f, 90f)));
            Assert.AreEqual(1, Pick(10f, 0f, true, C(2f, 0f), C(1.5f, 90f)), "no bias: simply the nearest");
        }

        [Test]
        public void AimCone_ExcludesTargetsOutsideIt()
        {
            var candidates = new List<RouteCandidate> { C(1f, 60f), C(3f, 20f) };
            Assert.AreEqual(1, RicochetRules.PickBest(candidates, 10f, 45f, 1f, true));
        }

        [Test]
        public void Overlapping_CountsAsDistanceZero()
        {
            Assert.AreEqual(0, Pick(10f, 0f, true, C(-0.3f), C(0.05f)));
        }

        // ---------- Timed press ----------

        private const float Before = 0.12f, After = 0.15f;

        [Test]
        public void PressJustBeforeImpact_ContinuesWithoutWaiting()
        {
            var timing = new BounceTiming();
            Assert.AreEqual(PressResult.Good, timing.PressBeforeImpact(0.05f, 1f, Before, After, true));
            Assert.AreEqual(ImpactDecision.Continue, timing.AtImpact());
        }

        [Test]
        public void PressWayTooEarly_RuinsTheBounce_AndCantBeFixed()
        {
            var timing = new BounceTiming();
            Assert.AreEqual(PressResult.Early, timing.PressBeforeImpact(0.5f, 1f, Before, After, true));
            Assert.AreEqual(PressResult.None, timing.PressBeforeImpact(0.05f, 1f, Before, After, true), "no second chance");
            Assert.AreEqual(ImpactDecision.Fail, timing.AtImpact());
            Assert.AreEqual(PressResult.None, timing.PressAfterImpact(0.05f, After));
        }

        [Test]
        public void PressTooEarly_IsOnlyIgnoredWhenEarlyPressFailsIsOff()
        {
            var timing = new BounceTiming();
            Assert.AreEqual(PressResult.TooEarly, timing.PressBeforeImpact(0.5f, 1f, Before, After, false));
            Assert.IsFalse(timing.Failed, "not ruined");
            Assert.AreEqual(PressResult.Good, timing.PressBeforeImpact(0.05f, 1f, Before, After, false));
        }

        // ---------- Early retries ----------

        [Test]
        public void EarlyPress_WithARetry_ThenGoodPress_SameBeat()
        {
            var timing = new BounceTiming();
            Assert.AreEqual(PressResult.EarlyRetry, timing.PressBeforeImpact(0.3f, 1f, Before, After, false, earlyRetries: 1));
            Assert.IsFalse(timing.Pressed || timing.Failed, "beat still open");
            Assert.AreEqual(PressResult.Good, timing.PressBeforeImpact(0.05f, 1f, Before, After, false, earlyRetries: 1));
            Assert.AreEqual(ImpactDecision.Continue, timing.AtImpact());
        }

        [Test]
        public void EarlyRetriesUsedUp_BackToLockout()
        {
            var timing = new BounceTiming();
            Assert.AreEqual(PressResult.EarlyRetry, timing.PressBeforeImpact(0.4f, 1f, Before, After, false, earlyRetries: 1));
            Assert.AreEqual(PressResult.TooEarly, timing.PressBeforeImpact(0.3f, 1f, Before, After, false, earlyRetries: 1),
                "second early press: today's lockout");
            Assert.AreEqual(2, timing.EarlyPresses);
        }

        [Test]
        public void EarlyRetriesUsedUp_WithEarlyPressFails_RuinsTheBounce()
        {
            var timing = new BounceTiming();
            timing.PressBeforeImpact(0.4f, 1f, Before, After, true, earlyRetries: 1);
            Assert.AreEqual(PressResult.Early, timing.PressBeforeImpact(0.3f, 1f, Before, After, true, earlyRetries: 1));
            Assert.IsTrue(timing.Failed);
        }

        [Test]
        public void ZeroRetries_IsTheOldRule()
        {
            var timing = new BounceTiming();
            Assert.AreEqual(PressResult.TooEarly, timing.PressBeforeImpact(0.5f, 1f, Before, After, false, earlyRetries: 0));
        }

        [Test]
        public void EarlyRetries_ResetEachBounce()
        {
            var timing = new BounceTiming();
            timing.PressBeforeImpact(0.5f, 1f, Before, After, false, earlyRetries: 1);
            timing.Reset();
            Assert.AreEqual(PressResult.EarlyRetry, timing.PressBeforeImpact(0.5f, 1f, Before, After, false, earlyRetries: 1));
        }

        // ---------- Window split (Early Share) ----------

        [Test]
        public void EarlyShareHalf_IsCentred()
        {
            Assert.AreEqual(0.25f, RicochetPressWindow.Before(0.5f, 0.5f), 0.0001f);
            Assert.AreEqual(0.25f, RicochetPressWindow.After(0.5f, 0.5f), 0.0001f);
        }

        [Test]
        public void EarlyShare06_MovesRoomToTheEarlySide()
        {
            Assert.AreEqual(0.3f, RicochetPressWindow.Before(0.5f, 0.6f), 0.0001f);
            Assert.AreEqual(0.2f, RicochetPressWindow.After(0.5f, 0.6f), 0.0001f);
            // At the 205 ms chain step: 123 before, 82 after (was 90 / 115).
            Assert.AreEqual(0.123f, RicochetPressWindow.Before(0.205f, 0.6f), 0.0001f);
            Assert.AreEqual(0.082f, RicochetPressWindow.After(0.205f, 0.6f), 0.0001f);
        }

        [Test]
        public void EarlyShare_NeverChangesTheTotal()
        {
            foreach (float total in new[] { 0.5f, 0.205f, 0.017f })
                foreach (float share in new[] { 0f, 0.44f, 0.5f, 0.6f, 1f })
                    Assert.AreEqual(total, RicochetPressWindow.Before(total, share) + RicochetPressWindow.After(total, share), 0.0001f,
                        $"total {total}, share {share}");
        }

        // ---------- The rhythm ----------

        [Test]
        public void Rhythm_FirstGapIsTheMostForgiving_ThenSpeedsUp()
        {
            Assert.AreEqual(1f, RicochetRules.RhythmGap(0, 1f, 0.07f, 0.55f), 1e-4f);
            Assert.AreEqual(0.93f, RicochetRules.RhythmGap(1, 1f, 0.07f, 0.55f), 1e-4f);
            Assert.AreEqual(0.8649f, RicochetRules.RhythmGap(2, 1f, 0.07f, 0.55f), 1e-4f);
            Assert.Less(RicochetRules.RhythmGap(5, 1f, 0.07f, 0.55f), RicochetRules.RhythmGap(4, 1f, 0.07f, 0.55f),
                "every gap is shorter than the one before: harder as the chain goes on");
        }

        [Test]
        public void Rhythm_NeverFasterThanTheFastestGap()
        {
            Assert.AreEqual(0.55f, RicochetRules.RhythmGap(30, 1f, 0.07f, 0.55f), 1e-4f);
        }

        [Test]
        public void Rhythm_NoSpeedUp_IsASteadyBeat()
        {
            Assert.AreEqual(0.8f, RicochetRules.RhythmGap(7, 0.8f, 0f, 0.4f), 1e-4f);
        }

        [Test]
        public void Rhythm_FloorAboveTheFirstGap_DoesNotSlowItDown()
        {
            Assert.AreEqual(0.5f, RicochetRules.RhythmGap(3, 0.5f, 0.1f, 0.9f), 1e-4f);
        }

        // ---------- The curved path ----------

        [Test]
        public void Curve_ControlOnTheStart_IsTheStraightLine()
        {
            Vector2 a = Vector2.zero, b = new Vector2(4f, 0f);
            Assert.AreEqual(4f, RicochetRules.BezierLength(a, a, b), 1e-3f);
            Vector2 middle = RicochetRules.Bezier(a, a, b, 0.5f);
            Assert.AreEqual(0f, middle.y, 1e-3f);
        }

        [Test]
        public void LateDoubleTapFromThePreviousBounce_IsIgnored()
        {
            var timing = new BounceTiming();
            // 0.5 s to the next hit, 0.05 s since the last: leftover tap.
            Assert.AreEqual(PressResult.None, timing.PressBeforeImpact(0.5f, 0.05f, Before, After, true));
            Assert.AreEqual(ImpactDecision.Wait, timing.AtImpact(), "not ruined");
        }

        [Test]
        public void NoPress_Waits_ThenALatePressInsideTheWindowContinues()
        {
            var timing = new BounceTiming();
            Assert.AreEqual(ImpactDecision.Wait, timing.AtImpact());
            Assert.IsFalse(BounceTiming.WindowClosed(0.1f, After));
            Assert.AreEqual(PressResult.Good, timing.PressAfterImpact(0.1f, After));
        }

        [Test]
        public void PressAfterTheWindow_DoesNothing()
        {
            var timing = new BounceTiming();
            Assert.IsTrue(BounceTiming.WindowClosed(0.2f, After));
            Assert.AreEqual(PressResult.None, timing.PressAfterImpact(0.2f, After));
        }

        [Test]
        public void Reset_StartsTheNextBounceClean()
        {
            var timing = new BounceTiming();
            timing.PressBeforeImpact(0.5f, 1f, Before, After, true); // ruined
            timing.Reset();
            Assert.AreEqual(ImpactDecision.Wait, timing.AtImpact());
        }

        [Test]
        public void Carom_HeadOn_GoesStraightBack()
        {
            Vector2 carom = RicochetRules.CaromDirection(Vector2.right, Vector2.zero, new Vector2(1f, 0f));
            Assert.AreEqual(-1f, carom.x, 1e-4f);
            Assert.AreEqual(0f, carom.y, 1e-4f);
        }

        [Test]
        public void Carom_Glancing_MirrorsTheAngle()
        {
            // In down-right onto a target below: out up-right.
            Vector2 carom = RicochetRules.CaromDirection(new Vector2(1f, -1f).normalized, Vector2.zero, new Vector2(0f, -1f));
            Assert.AreEqual(new Vector2(1f, 1f).normalized.x, carom.x, 1e-4f);
            Assert.AreEqual(new Vector2(1f, 1f).normalized.y, carom.y, 1e-4f);
        }

        [Test]
        public void Carom_DeadOnTheCentre_GoesStraightBack()
        {
            Vector2 carom = RicochetRules.CaromDirection(Vector2.up, Vector2.zero, Vector2.zero);
            Assert.AreEqual(Vector2.down, carom);
        }

        // ---------- Corners ----------

        [Test]
        public void CornerOverlap_HeadOn_IsTheWholeRadius()
        {
            Assert.AreEqual(0.4f, RicochetRules.CornerOverlap(Vector2.zero, Vector2.right, new Vector2(1f, 0f), 0.4f), 1e-4f);
        }

        [Test]
        public void CornerOverlap_Graze_IsSmall()
        {
            // Corner 0.3 off the travel line, radius 0.4: 0.1 overlap.
            Assert.AreEqual(0.1f, RicochetRules.CornerOverlap(Vector2.zero, Vector2.right, new Vector2(1f, 0.3f), 0.4f), 1e-4f);
            Assert.AreEqual(0f, RicochetRules.CornerOverlap(Vector2.zero, Vector2.right, new Vector2(1f, -0.5f), 0.4f), "clear");
        }

        [Test]
        public void SlideAlong_KeepsTheLength_SoTimingHolds()
        {
            // Moving right into a corner whose normal points down-left: turned down, same distance.
            Vector2 move = new Vector2(0.2f, 0f);
            Vector2 slide = RicochetRules.SlideAlong(move, new Vector2(-1f, -1f).normalized);
            Assert.AreEqual(move.magnitude, slide.magnitude, 1e-4f);
            Assert.Less(slide.y, 0f, "slides away from the corner");
            Assert.Greater(slide.x, 0f, "still moving forward");
        }

        [Test]
        public void SlideAlong_StraightIntoTheWall_IsZero()
        {
            Assert.AreEqual(Vector2.zero, RicochetRules.SlideAlong(Vector2.right, Vector2.left));
        }

        [Test]
        public void SlideAlong_MovingAway_IsUnchanged()
        {
            Vector2 move = new Vector2(0.3f, 0.1f);
            Vector2 slide = RicochetRules.SlideAlong(move, Vector2.right);
            Assert.AreEqual(move.x, slide.x, 1e-4f);
            Assert.AreEqual(move.y, slide.y, 1e-4f);
        }
    }
}
