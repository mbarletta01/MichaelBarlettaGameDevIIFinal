using System;
using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Chain maths, no scene. Tested in RicochetFlowRulesTests.
    ///   Steady hits: same beat, full window. Then: faster beat, narrower window, down to Tightest Window.
    ///   Hop: launch back, then a parabola landing on the beat.
    /// Index = hit the gap leads to, from 0 (gap 0 = release to first hit).
    /// </summary>
    public static class RicochetFlowRules
    {
        /// <summary>Shrink steps so far. 0 during the steady hits.</summary>
        public static int StepsPastSteady(int index, int steadyHits) => Mathf.Max(0, index - Mathf.Max(0, steadyHits) + 1);

        /// <summary>Beat before hit `index + 1`. Steady, then `speedUp` shorter each hit, floored at `fastest`.</summary>
        public static float Gap(int index, int steadyHits, float steadyGap, float speedUp, float fastest)
        {
            int steps = StepsPastSteady(index, steadyHits);
            float gap = steadyGap * Mathf.Pow(1f - Mathf.Clamp01(speedUp), steps);
            return Mathf.Max(gap, Mathf.Min(fastest, steadyGap));
        }

        /// <summary>Press window scale 0..1 for hit `index`. Floor leaves `tightestWidth` s in total.</summary>
        public static float WindowScale(int index, int steadyHits, float shrink, float fullWidth, float tightestWidth)
        {
            if (fullWidth <= 0f) return 1f;
            float floor = Mathf.Clamp01(tightestWidth / fullWidth);
            float scale = Mathf.Pow(1f - Mathf.Clamp01(shrink), StepsPastSteady(index, steadyHits));
            return Mathf.Max(scale, floor);
        }

        // ---------- The hop ----------
        // Constant pull = parabola = quadratic Bezier with control at from + v0·T/2, walked evenly in time.

        /// <summary>
        /// Launch distance: approach × `perTile`, clamped.
        /// A distance, not a speed: the fixed beat turned a speed round at once.
        /// From approach, not arrival speed: speed fed on itself and snowballed. `perTile` under 1 settles.
        /// </summary>
        public static float ReboundDistance(float approachDistance, float perTile, float min, float max) =>
            Mathf.Clamp(Mathf.Max(0f, approachDistance) * Mathf.Max(0f, perTile), Mathf.Max(0f, min), Mathf.Max(min, max));

        /// <summary>
        /// Launch direction: the carom, turned to at least `minAngle` off the next target.
        /// Launching at the target ate the hop: slow, sideways touches. 0 = off. Dead on: turns counter-clockwise.
        /// </summary>
        public static Vector2 SteerLaunchAway(Vector2 carom, Vector2 toTarget, float minAngle)
        {
            if (minAngle <= 0f || carom.sqrMagnitude < 0.0001f || toTarget.sqrMagnitude < 0.0001f) return carom;
            if (Mathf.Abs(Vector2.SignedAngle(toTarget, carom)) >= minAngle) return carom;
            float turn = LeanAway(carom, toTarget); // keep the side the carom already leans to
            return Rotate(toTarget.normalized, turn * Mathf.Min(minAngle, 180f)) * carom.magnitude;
        }

        /// <summary>Which way `dir` leans off `toTarget`: +1 = counter-clockwise. Dead on: +1.</summary>
        public static float LeanAway(Vector2 dir, Vector2 toTarget)
        {
            float signed = Vector2.SignedAngle(toTarget, dir);
            return Mathf.Abs(signed) < 0.5f ? 1f : Mathf.Sign(signed);
        }

        /// <summary>`dir` turned `step` degrees at a time either way, up to `maxTurn`. Nearest first, `lean` side first.</summary>
        public static void FanOut(Vector2 dir, float lean, float step, float maxTurn, List<Vector2> into)
        {
            into.Clear();
            if (step <= 0f || maxTurn <= 0f || dir.sqrMagnitude < 0.0001f) return;
            float first = lean < 0f ? -1f : 1f;
            for (float turn = step; turn <= maxTurn + 0.01f; turn += step)
            {
                into.Add(Rotate(dir, first * turn));
                if (turn < 179.99f) into.Add(Rotate(dir, -first * turn)); // 180 both ways = the same
            }
        }

        /// <summary>
        /// Launches to try when a wall blocks `dir`: `dir` itself, then fanned out, leaning off the target first.
        /// Fanned ones under `minAngle` off the target are dropped.
        /// </summary>
        public static void LaunchFan(Vector2 dir, Vector2 toTarget, float minAngle, float step, float maxTurn, List<Vector2> into)
        {
            FanOut(dir, LeanAway(dir, toTarget), step, maxTurn, into);
            if (minAngle > 0f && toTarget.sqrMagnitude > 0.0001f)
                for (int i = into.Count - 1; i >= 0; i--)
                    if (Vector2.Angle(into[i], toTarget) < minAngle - 0.5f) into.RemoveAt(i);
            into.Insert(0, dir);
        }

        /// <summary>
        /// Pick from LaunchFan: the first with `wanted` room whose curve back stays bent.
        /// None: the most room, earlier wins ties. -1 = no candidates.
        /// </summary>
        public static int PickLaunch(List<Vector2> candidates, float wanted, Func<Vector2, float> roomAlong,
            Func<Vector2, float, bool> curveStaysBent, out float room)
        {
            int best = -1;
            room = 0f;
            for (int i = 0; i < candidates.Count; i++)
            {
                float r = roomAlong(candidates[i]);
                if (r >= wanted - 0.01f && curveStaysBent(candidates[i], r))
                {
                    room = r;
                    return i;
                }
                if (best < 0 || r > room + 0.01f)
                {
                    best = i;
                    room = r;
                }
            }
            return best;
        }

        /// <summary>Touch sides to try round a target, nearest first, turning toward `approach` (target -> us) first.</summary>
        public static void TouchSideFan(Vector2 side, Vector2 approach, float step, float maxTurn, List<Vector2> into)
        {
            float toward = Vector2.SignedAngle(side, approach);
            FanOut(side, Mathf.Abs(toward) < 0.5f ? 1f : Mathf.Sign(toward), step, maxTurn, into);
        }

        private static Vector2 Rotate(Vector2 v, float degrees) => Quaternion.Euler(0f, 0f, degrees) * v;

        /// <summary>
        /// Other bends to try when a hop's curve crosses a body: control pushed sideways off the chord,
        /// `step` tiles at a time, nearest first, the side it already bends to first.
        /// </summary>
        public static void BendCandidates(Vector2 from, Vector2 control, Vector2 to, float step, int steps, List<Vector2> into)
        {
            into.Clear();
            Vector2 chord = to - from;
            if (chord.sqrMagnitude < 0.0001f || step <= 0f) return;
            Vector2 normal = new Vector2(-chord.y, chord.x).normalized;
            float side = Vector2.Dot(control - (from + to) * 0.5f, normal) < 0f ? -1f : 1f;
            for (int k = 1; k <= steps; k++)
            {
                into.Add(control + normal * (side * step * k));
                into.Add(control - normal * (side * step * k));
            }
        }

        /// <summary>Farthest the curve gets from its start along `direction` (tiles).</summary>
        public static float ReachAlong(Vector2 from, Vector2 control, Vector2 to, Vector2 direction, int samples = 24)
        {
            float furthest = 0f;
            for (int i = 1; i <= samples; i++)
                furthest = Mathf.Max(furthest, Vector2.Dot(RicochetRules.Bezier(from, control, to, i / (float)samples) - from, direction));
            return furthest;
        }

        /// <summary>
        /// Bounce velocity along `direction` reaching `distance` out and landing on `to` at `beat`.
        /// Never below the hop's average speed: no slow start.
        /// </summary>
        public static Vector2 BounceForRebound(Vector2 from, Vector2 direction, Vector2 to, float beat, float distance)
        {
            beat = Mathf.Max(beat, 0.0001f);
            float Reach(float speed) => ReachAlong(from, ParabolaControl(from, direction * speed, beat), to, direction);

            float low = Vector2.Distance(from, to) / beat;
            if (Reach(low) >= distance) return direction * low;
            float high = Mathf.Max(low * 2f, 1f);
            for (int i = 0; i < 12 && Reach(high) < distance; i++) high *= 2f;
            for (int i = 0; i < 16; i++)
            {
                float mid = (low + high) * 0.5f;
                if (Reach(mid) < distance) low = mid;
                else high = mid;
            }
            return direction * high;
        }

        /// <summary>Knockback: hit speed × `transfer`, between `min` and `max`. Enemy weight applied later by its KnockbackReceiver.</summary>
        public static float KnockbackFor(float hitSpeed, float transfer, float max, float min = 0f)
        {
            float cap = Mathf.Max(0f, max);
            float speed = Mathf.Max(0f, hitSpeed) * Mathf.Max(0f, transfer);
            return Mathf.Clamp(speed, Mathf.Min(Mathf.Max(0f, min), cap), cap);
        }

        /// <summary>Parabola leaving at `v0`, landing after `beat`, as a Bezier control point.</summary>
        public static Vector2 ParabolaControl(Vector2 from, Vector2 v0, float beat) => from + v0 * (Mathf.Max(0f, beat) * 0.5f);

        /// <summary>Parabola's arrival velocity.</summary>
        public static Vector2 ArrivalVelocity(Vector2 control, Vector2 to, float beat) =>
            beat > 0f ? (to - control) * (2f / beat) : Vector2.zero;
    }
}
