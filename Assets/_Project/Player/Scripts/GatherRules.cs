using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>Gather maths, no scene. Tested in GatherRulesTests.</summary>
    public static class GatherRules
    {
        /// <summary>
        /// Where the throw aims. Cursor: that spot, no farther than `range`. Stick / keys: `range` along the aim.
        /// </summary>
        public static Vector2 ThrowTarget(Vector2 from, Vector2 aim, bool cursorValid, Vector2 cursor, float range)
        {
            if (cursorValid) return from + Vector2.ClampMagnitude(cursor - from, range);
            Vector2 dir = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;
            return from + dir * range;
        }

        /// <summary>
        /// Pull velocity this step: toward the centre at `speed` × `weight`, never overshooting the core.
        /// Inside the core, or weight 0: zero.
        /// </summary>
        public static Vector2 PullVelocity(Vector2 position, Vector2 center, float coreRadius, float speed, float weight, float dt)
        {
            Vector2 toCenter = center - position;
            float gap = toCenter.magnitude - coreRadius;
            if (gap <= 0f || weight <= 0f || speed <= 0f || dt <= 0f) return Vector2.zero;
            float step = Mathf.Min(speed * weight, gap / dt); // land on the core edge, not past it
            return toCenter / toCenter.magnitude * step;
        }
    }
}
