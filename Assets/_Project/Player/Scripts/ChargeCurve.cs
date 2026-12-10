using System;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Maps hold progress (0..1) to power (0..1) for hold-to-charge skills.
    /// Default ease-in (progress²): rewards a full hold.
    ///   diagonal    = even (same as Use Curve off)
    ///   bowed down  = slow start, big finish (default)
    ///   bowed up    = power early
    ///   flat steps  = charge tiers (Constant tangents)
    /// Start (0, 0), end (1, 1); clamped.
    /// </summary>
    [Serializable]
    public class ChargeCurve
    {
        [Tooltip("Off: power grows in a straight line with hold time.")]
        [SerializeField] private bool useCurve = true;
        [Tooltip("Across: hold progress (0 = min, 1 = full). Up: power. Default ease-in.")]
        [SerializeField] private AnimationCurve curve = EaseIn();

        /// <summary>Power (0..1) for a hold progress (0..1).</summary>
        public float Power(float progress)
        {
            progress = Mathf.Clamp01(progress);
            if (!useCurve || curve == null || curve.length == 0) return progress;
            return Mathf.Clamp01(curve.Evaluate(progress));
        }

        /// <summary>Hold progress: 0 until `minSeconds`, linear to 1 at `fullSeconds`. Shared by charge configs.</summary>
        public static float Progress(float heldSeconds, float minSeconds, float fullSeconds)
        {
            if (fullSeconds <= minSeconds) return heldSeconds >= minSeconds ? 1f : 0f;
            return Mathf.Clamp01((heldSeconds - minSeconds) / (fullSeconds - minSeconds));
        }

        // power = progress²: flat start, slope 2 at the end.
        private static AnimationCurve EaseIn() =>
            new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(1f, 1f, 2f, 2f));
    }
}
