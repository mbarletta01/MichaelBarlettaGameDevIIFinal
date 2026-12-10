using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Helpers for body-relative points and visuals; characters are sized by root scale.
    /// Numbers are written for a 1-tile body and multiplied by scale. Keep scale uniform.
    /// </summary>
    public static class BodyScale
    {
        /// <summary>World size multiplier of a body (its root's scale).</summary>
        public static float Size(Transform body) => Mathf.Abs(body.lossyScale.y);

        /// <summary>Point above the feet, height for a 1-tile body (0.5 = middle).</summary>
        public static Vector2 PointAboveFeet(Transform body, float unscaledHeight) =>
            (Vector2)body.position + Vector2.up * (unscaledHeight * Size(body));

        /// <summary>Set a child visual's world size in tiles, ignoring parent scale.</summary>
        public static void SetWorldSize(Transform child, Vector2 worldSize)
        {
            Vector3 parentScale = child.parent != null ? child.parent.lossyScale : Vector3.one;
            child.localScale = new Vector3(worldSize.x / parentScale.x, worldSize.y / parentScale.y, 1f);
        }
    }
}
