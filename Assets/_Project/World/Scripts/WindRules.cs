using UnityEngine;

namespace GarlicGame.World
{
    public enum GustPhase { Calm, Warning, Blowing }

    /// <summary>One gust cycle: calm, warning, blowing (ramps in and out). Times in seconds.</summary>
    public readonly struct GustTiming
    {
        public readonly float Calm, Warning, Blow, RampIn, RampOut;
        public readonly bool AlwaysOn;

        public GustTiming(float calm, float warning, float blow, float rampIn, float rampOut, bool alwaysOn)
        {
            Calm = Mathf.Max(0f, calm);
            Warning = Mathf.Max(0f, warning);
            Blow = Mathf.Max(0.01f, blow);
            RampIn = Mathf.Clamp(rampIn, 0f, Blow);
            RampOut = Mathf.Clamp(rampOut, 0f, Blow - RampIn);
            AlwaysOn = alwaysOn;
        }

        public float CycleLength => Calm + Warning + Blow;
    }

    /// <summary>Wind rules: where a gust is in its cycle, and taking last step's push back off a velocity.</summary>
    public static class WindRules
    {
        /// <summary>Phase and push strength (0..1) at this time. Each cycle starts with Calm.</summary>
        public static GustPhase Evaluate(GustTiming timing, float time, out float strength, out float phaseTimeLeft)
        {
            if (timing.AlwaysOn) { strength = 1f; phaseTimeLeft = float.PositiveInfinity; return GustPhase.Blowing; }

            float t = Mathf.Repeat(time, timing.CycleLength);
            if (t < timing.Calm) { strength = 0f; phaseTimeLeft = timing.Calm - t; return GustPhase.Calm; }
            t -= timing.Calm;
            if (t < timing.Warning) { strength = 0f; phaseTimeLeft = timing.Warning - t; return GustPhase.Warning; }
            t -= timing.Warning;

            phaseTimeLeft = timing.Blow - t;
            if (timing.RampIn > 0f && t < timing.RampIn) strength = t / timing.RampIn;
            else if (timing.RampOut > 0f && phaseTimeLeft < timing.RampOut) strength = phaseTimeLeft / timing.RampOut;
            else strength = 1f;
            return GustPhase.Blowing;
        }

        /// <summary>
        /// Velocity minus the wind added last step. Only what's left of the push comes off:
        /// a wall that stopped it must not turn it into a push the other way.
        /// </summary>
        public static Vector2 RemovePush(Vector2 velocity, Vector2 lastPush)
        {
            float pushSpeed = lastPush.magnitude;
            if (pushSpeed < 0.0001f) return velocity;
            Vector2 direction = lastPush / pushSpeed;
            float along = Vector2.Dot(velocity, direction);
            return velocity - direction * Mathf.Clamp(along, 0f, pushSpeed);
        }
    }
}
