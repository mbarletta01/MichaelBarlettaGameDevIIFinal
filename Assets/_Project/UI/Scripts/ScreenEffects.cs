using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// What the full-screen effects should show this frame. Views report here (per source, so co-op players
    /// don't overwrite each other); ScreenEffectsRendererFeature reads it and draws.
    ///   Low health: a darkened edge. Strongest report wins.
    ///   Focus:      everything dimmed except a few circles (bullet time). Strongest report wins; circles add up.
    /// </summary>
    public static class ScreenEffects
    {
        public const int MaxFocusPoints = 4;

        public struct FocusPoint
        {
            public Vector2 World;
            public float Radius; // tiles
        }

        private static readonly Dictionary<Object, float> LowHealthReports = new Dictionary<Object, float>();
        private static readonly Dictionary<Object, (float amount, FocusPoint[] points)> FocusReports =
            new Dictionary<Object, (float, FocusPoint[])>();
        private static readonly List<FocusPoint> FocusScratch = new List<FocusPoint>();

        /// <summary>0..1 from this source. 0 = nothing to show.</summary>
        public static void SetLowHealth(Object source, float amount)
        {
            if (amount <= 0f) LowHealthReports.Remove(source);
            else LowHealthReports[source] = Mathf.Clamp01(amount);
        }

        /// <summary>0..1 from this source, with the circles kept bright.</summary>
        public static void SetFocus(Object source, float amount, params FocusPoint[] points)
        {
            if (amount <= 0f) FocusReports.Remove(source);
            else FocusReports[source] = (Mathf.Clamp01(amount), points);
        }

        public static float LowHealth => Strongest(LowHealthReports.Values);

        public static float Focus
        {
            get
            {
                float best = 0f;
                foreach (var report in FocusReports.Values) best = Mathf.Max(best, report.amount);
                return best;
            }
        }

        /// <summary>Bright circles from every focus report, up to MaxFocusPoints.</summary>
        public static IReadOnlyList<FocusPoint> FocusPoints
        {
            get
            {
                FocusScratch.Clear();
                foreach (var report in FocusReports.Values)
                    foreach (FocusPoint p in report.points)
                        if (FocusScratch.Count < MaxFocusPoints) FocusScratch.Add(p);
                return FocusScratch;
            }
        }

        public static bool AnyActive => LowHealth > 0f || Focus > 0f;

        private static float Strongest(IEnumerable<float> values)
        {
            float best = 0f;
            foreach (float v in values) best = Mathf.Max(best, v);
            return best;
        }

        // Reset each Play (domain reload may be off).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            LowHealthReports.Clear();
            FocusReports.Clear();
        }
    }
}
