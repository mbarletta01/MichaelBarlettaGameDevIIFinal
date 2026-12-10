using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Aim assist maths, plain C# (tested): pick the enemy you most likely meant and bend toward it.
    /// Closest to the aim line first, nearness second. Outside Max Angle / Range = never picked.
    /// </summary>
    public static class AimAssistRules
    {
        // Nearness weight vs angle (0 = angle only). Tie-breaker, not a feel number.
        private const float DistanceWeight = 0.35f;

        /// <param name="aim">Aim direction (any length).</param>
        /// <param name="offsets">Enemy positions minus yours.</param>
        /// <param name="maxAngle">Degrees either side of the aim.</param>
        /// <param name="range">Max distance (tiles).</param>
        /// <param name="strength">0 = no bend, 1 = straight at the target.</param>
        /// <param name="picked">Index of the picked enemy (-1 = none).</param>
        /// <returns>Aim to use (unchanged if none qualifies).</returns>
        public static Vector2 Bend(Vector2 aim, IReadOnlyList<Vector2> offsets, float maxAngle, float range, float strength,
            out int picked)
        {
            picked = -1;
            if (aim.sqrMagnitude < 0.0001f || offsets == null || maxAngle <= 0f || range <= 0f || strength <= 0f) return aim;
            aim = aim.normalized;

            float bestScore = float.MaxValue;
            for (int i = 0; i < offsets.Count; i++)
            {
                Vector2 to = offsets[i];
                float distance = to.magnitude;
                if (distance < 0.01f || distance > range) continue;
                float angle = Vector2.Angle(aim, to);
                if (angle > maxAngle) continue;
                float score = angle / maxAngle + DistanceWeight * distance / range;
                if (score < bestScore)
                {
                    bestScore = score;
                    picked = i;
                }
            }
            if (picked < 0) return aim;

            float signed = Vector2.SignedAngle(aim, offsets[picked]) * Mathf.Clamp01(strength);
            float radians = signed * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians), sin = Mathf.Sin(radians);
            return new Vector2(aim.x * cos - aim.y * sin, aim.x * sin + aim.y * cos);
        }
    }
}
