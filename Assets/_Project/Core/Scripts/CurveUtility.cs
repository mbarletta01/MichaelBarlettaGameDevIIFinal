using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>Helpers for AnimationCurves used as speed-over-time shapes.</summary>
    public static class CurveUtility
    {
        /// <summary>
        /// Approximate average of a curve over 0..1.
        /// Lets any curve shape still cover an exact distance: scale = distance / (duration x average).
        /// </summary>
        public static float AverageValue(AnimationCurve curve, int samples = 32)
        {
            float sum = 0f;
            for (int i = 0; i < samples; i++)
                sum += curve.Evaluate((i + 0.5f) / samples);
            return sum / samples;
        }

        /// <summary>Curve-to-speed multiplier so the move covers `distance` in `duration`. 0 if the curve is flat zero.</summary>
        public static float SpeedScaleForDistance(AnimationCurve curve, float distance, float duration)
        {
            float average = AverageValue(curve);
            return average > 0.0001f && duration > 0f ? distance / (duration * average) : 0f;
        }
    }
}
