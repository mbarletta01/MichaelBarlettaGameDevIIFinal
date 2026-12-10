using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>Is there wall here? Walls / tilemaps = static or bodiless solid colliders. Characters and triggers aren't.</summary>
    public static class Scenery
    {
        public static bool Overlaps(Vector2 point, float radius)
        {
            foreach (Collider2D hit in Physics2D.OverlapCircleAll(point, radius))
            {
                if (hit.isTrigger) continue;
                Rigidbody2D body = hit.attachedRigidbody;
                if (body == null || body.bodyType == RigidbodyType2D.Static) return true;
            }
            return false;
        }

        /// <summary>Wall between two points.</summary>
        public static bool LineBlocked(Vector2 from, Vector2 to)
        {
            foreach (RaycastHit2D hit in Physics2D.LinecastAll(from, to))
            {
                if (hit.collider.isTrigger) continue;
                Rigidbody2D body = hit.collider.attachedRigidbody;
                if (body == null || body.bodyType == RigidbodyType2D.Static) return true;
            }
            return false;
        }
    }
}
