using System.Collections.Generic;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Finds Hurtboxes in a shape; every attack's overlap query.
    ///     HitScan.Circle(center, radius, results);   // your list, cleared and refilled
    /// De-duplicated per character. Whether a hit lands is the Hurtbox's job.
    /// </summary>
    public static class HitScan
    {
        // Shared scratch list, no allocations. Only used inside a query.
        private static readonly List<Collider2D> Colliders = new List<Collider2D>();

        // Triggers count (e.g. the boss body). Sensors and projectiles never carry a Hurtbox: skipped.
        private static readonly ContactFilter2D Filter = PhysicsLayers.Filter(
            PhysicsLayers.AllExcept(PhysicsLayers.Sensor, PhysicsLayers.Projectile), triggers: true);

        /// <summary>Hurtboxes in a box. `angle` in degrees.</summary>
        public static void Box(Vector2 center, Vector2 size, float angle, List<Hurtbox> results)
        {
            Colliders.Clear();
            Physics2D.OverlapBox(center, size, angle, Filter, Colliders);
            Collect(results);
        }

        /// <summary>Hurtboxes overlapping a circle.</summary>
        public static void Circle(Vector2 center, float radius, List<Hurtbox> results)
        {
            Colliders.Clear();
            Physics2D.OverlapCircle(center, radius, Filter, Colliders);
            Collect(results);
        }

        /// <summary>Any component / interface on things in a circle. De-duplicated.</summary>
        public static void FindInCircle<T>(Vector2 center, float radius, List<T> results) where T : class
        {
            Colliders.Clear();
            Physics2D.OverlapCircle(center, radius, Filter, Colliders);
            results.Clear();
            foreach (Collider2D col in Colliders)
            {
                T found = col.GetComponentInParent<T>();
                if (found != null && !results.Contains(found)) results.Add(found);
            }
        }

        private static void Collect(List<Hurtbox> results)
        {
            results.Clear();
            foreach (Collider2D col in Colliders)
            {
                // Collider may be a child; search upward.
                Hurtbox hurtbox = col.GetComponentInParent<Hurtbox>();
                if (hurtbox != null && !results.Contains(hurtbox)) results.Add(hurtbox);
            }
        }
    }
}
