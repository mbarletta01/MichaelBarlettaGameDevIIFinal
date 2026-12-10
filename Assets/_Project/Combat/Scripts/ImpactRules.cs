using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Hit-size multiplier for freeze-frame and shake (tested).
    ///     multiplier = √(damage ÷ reference), clamped to smallest..biggest
    /// Square root: 2x damage ≈ 1.4x freeze, so big-hit strings don't become a slideshow.
    /// </summary>
    public static class ImpactRules
    {
        public static float SizeMultiplier(float damage, float referenceDamage, float smallest, float biggest)
        {
            if (referenceDamage <= 0f) return 1f;
            float multiplier = Mathf.Sqrt(Mathf.Max(0f, damage) / referenceDamage);
            return Mathf.Clamp(multiplier, smallest, Mathf.Max(smallest, biggest));
        }
    }
}
