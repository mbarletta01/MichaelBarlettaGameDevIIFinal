using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>Pinball maths, plain C# (tested in PinballRulesTests). PlayerPinballSkill does the physics.</summary>
    public static class PinballRules
    {
        // Min exit steepness for a bent bounce (dot with normal, ~6°): no skimming into the wall.
        private const float MinAwayFromSurface = 0.1f;

        /// <summary>
        /// Flipped bounce bends toward the aim, up to maxDegrees, unless that skims into the surface.
        /// Zero aim = no bend. Keeps `reflected`'s length.
        /// </summary>
        public static Vector2 BendToward(Vector2 reflected, Vector2 aim, float maxDegrees, Vector2 surfaceNormal)
        {
            if (aim.sqrMagnitude < 0.0001f || maxDegrees <= 0f || reflected.sqrMagnitude < 0.0001f) return reflected;

            float from = Mathf.Atan2(reflected.y, reflected.x) * Mathf.Rad2Deg;
            float to = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            float angle = Mathf.MoveTowardsAngle(from, to, maxDegrees) * Mathf.Deg2Rad;
            var bent = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            return Vector2.Dot(bent, surfaceNormal.normalized) > MinAwayFromSurface ? bent * reflected.magnitude : reflected;
        }

        /// <summary>Speed after a bounce. Flipped: × flipBoost (max maxSpeed). Else × keep.</summary>
        public static float SpeedAfterBounce(float speed, bool flipped, float keep, float flipBoost, float maxSpeed) =>
            flipped ? Mathf.Min(maxSpeed, speed * flipBoost) : speed * keep;
    }

    public enum FlipPress
    {
        None,     // didn't count (leftover tap, or bounce already decided)
        Queued,   // just before a bounce: that bounce will be flipped
        LateFlip, // just after a bounce: flip it now
        Early,    // way too early: no flip on the coming bounce
    }

    public enum FlipBounce
    {
        NotFlipped, // no press (yet — a late press can still flip it)
        Flipped,    // a press was queued: flipped
        Early,      // ruined by an early press
    }

    /// <summary>
    /// Flipper timing for a whole flight (game seconds).
    ///   Press just before a bounce: queued, flips it.
    ///   Press just after: late flip, if not flipped yet.
    ///   Press long before (mashing): ruins that flip, if Early Press Fails.
    ///   Re-tap right after a flipped bounce: ignored.
    /// </summary>
    public sealed class FlipperTiming
    {
        private readonly BounceTiming next = new BounceTiming(); // presses aimed at the coming bounce
        private float lastBounceTime;
        private bool lateFlipOpen;

        /// <summary>A press is queued for the coming bounce.</summary>
        public bool Queued => next.Pressed;

        /// <summary>Next bounce can't flip (too early).</summary>
        public bool Ruined => next.Failed;

        public float SinceLastBounce(float now) => now - lastBounceTime;

        /// <summary>Flight start. A press right after launch is a leftover tap, not early.</summary>
        public void Begin(float now)
        {
            next.Reset();
            lastBounceTime = now;
            lateFlipOpen = false;
        }

        /// <param name="timeToNextBounce">Seconds to the next bounce (large if none).</param>
        public FlipPress Press(float now, float timeToNextBounce, float windowBefore, float windowAfter, bool earlyPressFails)
        {
            float since = now - lastBounceTime;
            if (lateFlipOpen && since <= windowAfter)
            {
                lateFlipOpen = false;
                return FlipPress.LateFlip;
            }

            switch (next.PressBeforeImpact(timeToNextBounce, since, windowBefore, windowAfter, earlyPressFails))
            {
                case PressResult.Good: return FlipPress.Queued;
                case PressResult.Early: return FlipPress.Early;
                default: return FlipPress.None;
            }
        }

        /// <summary>Bounce now: flipped or not; ready for the next.</summary>
        public FlipBounce Bounce(float now)
        {
            ImpactDecision decision = next.AtImpact();
            next.Reset();
            lastBounceTime = now;
            lateFlipOpen = decision == ImpactDecision.Wait; // no press yet: a late one can still flip it
            switch (decision)
            {
                case ImpactDecision.Continue: return FlipBounce.Flipped;
                case ImpactDecision.Fail: return FlipBounce.Early;
                default: return FlipBounce.NotFlipped;
            }
        }
    }
}
