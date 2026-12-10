using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>One target candidate, as numbers for PickBest.</summary>
    public struct RouteCandidate
    {
        public float Distance; // tiles, edge to edge (<0 = overlapping); cursor aim: from the cursor
        public float Angle;    // degrees off the preferred direction
        public bool Visited;   // already hit this chain
        public bool Excluded;  // just hit, behind a wall, out of reach...
    }

    /// <summary>Ricochet rules, no scene. Tested in RicochetRulesTests.</summary>
    public static class RicochetRules
    {
        // ---------- Picking targets ----------

        /// <summary>
        /// Best target index, -1 = none.
        /// Unvisited beats visited. Else lowest Distance × (1 + angleWeight × Angle / 180).
        /// </summary>
        public static int PickBest(IReadOnlyList<RouteCandidate> candidates, float maxDistance, float maxAngle,
            float angleWeight, bool allowVisited)
        {
            int best = -1;
            float bestScore = float.MaxValue;
            bool bestVisited = true;

            for (int i = 0; i < candidates.Count; i++)
            {
                RouteCandidate c = candidates[i];
                if (c.Excluded || c.Distance > maxDistance || c.Angle > maxAngle) continue;
                if (c.Visited && !allowVisited) continue;

                float distance = c.Distance > 0f ? c.Distance : 0f;
                float score = (distance + 0.01f) * (1f + angleWeight * c.Angle / 180f); // +0.01: angle still counts at point blank

                bool better = best < 0
                              || (bestVisited && !c.Visited)
                              || (bestVisited == c.Visited && score < bestScore);
                if (!better) continue;
                best = i;
                bestScore = score;
                bestVisited = c.Visited;
            }
            return best;
        }

        // ---------- Puzzle rhythm ----------

        /// <summary>Gap before hit `index + 1`: `speedUp` shorter each hit, never below `fastest`.</summary>
        public static float RhythmGap(int index, float firstGap, float speedUp, float fastest)
        {
            float gap = firstGap * Mathf.Pow(1f - Mathf.Clamp01(speedUp), Mathf.Max(0, index));
            return Mathf.Max(gap, Mathf.Min(fastest, firstGap)); // floor never above the first gap
        }

        // ---------- Curves ----------

        public static Vector2 Bezier(Vector2 from, Vector2 control, Vector2 to, float t)
        {
            float u = 1f - t;
            return u * u * from + 2f * u * t * control + t * t * to;
        }

        public static float BezierLength(Vector2 from, Vector2 control, Vector2 to, int samples = 16)
        {
            float length = 0f;
            Vector2 previous = from;
            for (int i = 1; i <= samples; i++)
            {
                Vector2 p = Bezier(from, control, to, (float)i / samples);
                length += Vector2.Distance(previous, p);
                previous = p;
            }
            return length;
        }

        /// <summary>Bounce off a target: angle in = angle out. Dead centre: straight back.</summary>
        public static Vector2 CaromDirection(Vector2 travel, Vector2 position, Vector2 targetCenter)
        {
            Vector2 normal = position - targetCenter;
            return normal.sqrMagnitude > 0.0001f ? Vector2.Reflect(travel, normal.normalized) : -travel;
        }

        // ---------- Corners ----------

        /// <summary>How much of a body moving along `direction` overlaps a wall point. Small = a corner graze; radius = head-on.</summary>
        public static float CornerOverlap(Vector2 from, Vector2 direction, Vector2 contact, float radius)
        {
            Vector2 offset = contact - from;
            float offLine = Mathf.Abs(direction.x * offset.y - direction.y * offset.x); // distance from the travel line
            return Mathf.Max(0f, radius - offLine);
        }

        /// <summary>
        /// A blocked move turned along the wall, same length: speed kept, so the trip still arrives on the beat.
        /// Zero if the move points straight into the wall.
        /// </summary>
        public static Vector2 SlideAlong(Vector2 move, Vector2 wallNormal)
        {
            float into = Mathf.Min(0f, Vector2.Dot(move, wallNormal));
            Vector2 along = move - into * wallNormal;
            return along.sqrMagnitude > 0.000001f ? along.normalized * move.magnitude : Vector2.zero;
        }
    }

    public enum PressResult
    {
        None,       // no effect (decided already, or a late double-tap)
        Good,       // counts
        Early,      // too early, Early Press Fails on: bounce ruined
        TooEarly,   // too early, ignored: caller locks presses out
        EarlyRetry, // too early, a retry left: no lockout, press again
    }

    /// <summary>
    /// Fight press window split around the beat. Total size never changes; Early Share moves room between the sides.
    /// Tested in RicochetRulesTests.
    /// </summary>
    public static class RicochetPressWindow
    {
        /// <summary>Room before the beat (s). Share 0.5 = centred.</summary>
        public static float Before(float total, float earlyShare) => Mathf.Max(0f, total) * Mathf.Clamp01(earlyShare);

        /// <summary>Room after the beat (s).</summary>
        public static float After(float total, float earlyShare) => Mathf.Max(0f, total) * (1f - Mathf.Clamp01(earlyShare));
    }

    public enum ImpactDecision
    {
        Continue, // pressed already
        Wait,     // late press can still count
        Fail,     // ruined by an early press
    }

    /// <summary>
    /// Timed press for one bounce. Reset() each bounce. Game seconds.
    ///   Before hit: within Window Before = good. Earlier = too early (or a late double-tap for the last hit: ignored).
    ///   Too early: the first `earlyRetries` per bounce leave the beat open; after that, lockout or fail as before.
    ///   After hit: within Window After = good. Later = miss.
    /// </summary>
    public sealed class BounceTiming
    {
        public bool Pressed { get; private set; }
        public bool Failed { get; private set; }

        /// <summary>Too-early presses this bounce.</summary>
        public int EarlyPresses { get; private set; }

        public void Reset()
        {
            Pressed = false;
            Failed = false;
            EarlyPresses = 0;
        }

        public PressResult PressBeforeImpact(float timeToImpact, float sinceHopStart, float windowBefore, float windowAfter,
            bool earlyPressFails, int earlyRetries = 0)
        {
            if (Pressed || Failed) return PressResult.None;
            if (timeToImpact <= windowBefore)
            {
                Pressed = true;
                return PressResult.Good;
            }
            if (sinceHopStart <= windowAfter) return PressResult.None; // late double-tap for the last hit
            EarlyPresses++;
            if (EarlyPresses <= earlyRetries) return PressResult.EarlyRetry;
            if (!earlyPressFails) return PressResult.TooEarly;
            Failed = true;
            return PressResult.Early;
        }

        public ImpactDecision AtImpact()
        {
            if (Pressed) return ImpactDecision.Continue;
            return Failed ? ImpactDecision.Fail : ImpactDecision.Wait;
        }

        public PressResult PressAfterImpact(float sinceImpact, float windowAfter)
        {
            if (Pressed || Failed || sinceImpact > windowAfter) return PressResult.None;
            Pressed = true;
            return PressResult.Good;
        }

        public static bool WindowClosed(float sinceImpact, float windowAfter) => sinceImpact > windowAfter;
    }
}
