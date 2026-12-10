using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>
    /// Bow light arrow: flies at Arrow Speed, hits enemies once each (up to Pierce), stops at walls or Arrow Range.
    /// Drawn by ArrowView.
    /// </summary>
    public class Arrow : TransientEffect
    {
        private static readonly ContactFilter2D SolidOnly = new ContactFilter2D { useTriggers = false };

        private ShotMoveSettings settings;
        private MoveHits hits;
        private Vector2 direction;
        private float damage, knockback, travelled;
        private readonly List<Hurtbox> found = new List<Hurtbox>();
        private readonly List<Collider2D> overlaps = new List<Collider2D>();

        public Vector2 Direction => direction;

        /// <summary>Element it was fired with. Null = plain.</summary>
        public ElementDefinition Element => hits != null ? hits.Element : null;

        public static Arrow Spawn(Vector2 from, Vector2 direction, ShotMoveSettings settings, MoveHits hits, float damage,
            float knockback)
        {
            var go = new GameObject("Arrow") { layer = PhysicsLayers.Projectile };
            go.transform.position = from;
            var arrow = go.AddComponent<Arrow>();
            arrow.settings = settings;
            arrow.hits = hits;
            arrow.direction = direction.normalized;
            arrow.damage = damage;
            arrow.knockback = knockback;
            go.AddComponent<ArrowView>();
            return arrow;
        }

        private void FixedUpdate()
        {
            float step = settings.ArrowSpeed * Time.fixedDeltaTime;
            transform.position += (Vector3)(direction * step);
            travelled += step;
            Vector2 at = transform.position;

            HitScan.Circle(at, settings.ArrowRadius, found);
            foreach (Hurtbox target in found)
                if (hits.TryHit(target, damage, direction, knockback, at - direction) && hits.Count > settings.Pierce)
                {
                    Destroy(gameObject);
                    return;
                }

            if (travelled >= settings.ArrowRange || HitsWall(at)) Destroy(gameObject);
        }

        private bool HitsWall(Vector2 at)
        {
            Physics2D.OverlapCircle(at, settings.ArrowRadius * 0.5f, SolidOnly, overlaps);
            foreach (Collider2D c in overlaps)
            {
                if (c.attachedRigidbody != null && c.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic) continue;
                if (c.GetComponentInParent<Hurtbox>() != null) continue; // targets are hit, not walls
                return true;
            }
            return false;
        }
    }
}
