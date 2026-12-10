using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Fine aim nudges: a tap turns one step, a hold turns slowly then faster.
    /// Degrees, counter-clockwise positive. Input: -1 = left (counter-clockwise), +1 = right (clockwise).
    /// </summary>
    public static class FineAimRules
    {
        public struct Settings
        {
            public float Step;          // deg per tap
            public float RepeatDelay;   // real s held before turning
            public float HoldSpeed;     // deg / real s when turning starts
            public float HoldMaxSpeed;  // deg / real s after the ramp
            public float RampTime;      // real s from Hold Speed to Hold Max Speed
        }

        /// <summary>The held nudge, carried between frames.</summary>
        public struct HoldState
        {
            public int Direction; // 0 = nothing held
            public float HeldFor; // real s
        }

        /// <summary>Degrees to turn this frame.</summary>
        public static float Turn(ref HoldState hold, int input, float dt, Settings settings)
        {
            if (input == 0)
            {
                hold = default;
                return 0f;
            }

            float sign = input < 0 ? 1f : -1f; // left turns counter-clockwise
            if (input != hold.Direction)
            {
                // New press (or switched side): one step now.
                hold = new HoldState { Direction = input };
                return sign * settings.Step;
            }

            float before = hold.HeldFor;
            hold.HeldFor += dt;
            float turning = hold.HeldFor - Mathf.Max(before, settings.RepeatDelay); // this frame's part past the delay
            if (turning <= 0f) return 0f;
            return sign * SpeedAt(hold.HeldFor - settings.RepeatDelay, settings) * turning;
        }

        /// <summary>Hold turn speed (deg / real s), `t` s after the repeat delay.</summary>
        public static float SpeedAt(float t, Settings settings) =>
            settings.RampTime > 0f
                ? Mathf.Lerp(settings.HoldSpeed, settings.HoldMaxSpeed, t / settings.RampTime)
                : settings.HoldMaxSpeed;
    }
}
