using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>Spin whip and scaling rules, plain C# (tested in SpinRulesTests). Spin 0..1: 1 = full, 0 = toppled.</summary>
    public static class SpinRules
    {
        /// <summary>Whip counts only at or below `zone`.</summary>
        public static bool InWhipZone(float spin, float zone) => spin <= zone;

        /// <summary>Good whip: spin + boost, max full.</summary>
        public static float Whipped(float spin, float boost) => Mathf.Min(1f, spin + Mathf.Max(0f, boost));

        /// <summary>Early whip penalty, min empty.</summary>
        public static float WhippedEarly(float spin, float penalty) => Mathf.Max(0f, spin - Mathf.Max(0f, penalty));

        /// <summary>Spin-scaled value: `atNoSpin` at 0, `atFullSpin` at 1.</summary>
        public static float BySpin(float spin, float atNoSpin, float atFullSpin) =>
            Mathf.Lerp(atNoSpin, atFullSpin, Mathf.Clamp01(spin));
    }
}
