using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>One bolt's numbers, filled by whoever fires it.</summary>
    public struct BoltShot
    {
        public Vector2 Direction;      // unit
        public float Speed;            // tiles/s
        public float Radius;           // tiles
        public float Lifetime;         // s
        public float Damage;
        public float Knockback;        // tiles/s
        public DamageType Type;
        public float Hitstop;          // s, on a landed hit
        public bool Reflectable;       // perfect guard sends it back
        public float ReflectSpeedMultiplier;
        public float ReflectDamageMultiplier;
    }

    /// <summary>
    /// Straight-flying projectile. Hits the first other-team Hurtbox, stops at walls, expires.
    /// Perfect-guarded + Reflectable: turns around at its shooter, on the guard's team.
    /// Art is a child prefab (view only).
    /// </summary>
    public class Bolt : TransientEffect
    {
        private BoltShot shot;
        private Team team;
        private GameObject shooter; // original caster, the reflect target
        private float age;
        private bool reflected;
        private readonly List<Hurtbox> hurtboxes = new List<Hurtbox>();

        /// <summary>Fire a bolt from `position`. `art` (optional) is spawned as its child.</summary>
        public static Bolt Fire(Vector2 position, BoltShot shot, GameObject source, Team team, GameObject art)
        {
            var go = new GameObject($"{(source != null ? source.name : "Bolt")}_Bolt") { layer = PhysicsLayers.Projectile };
            go.transform.position = position;
            var bolt = go.AddComponent<Bolt>();
            bolt.shot = shot;
            bolt.team = team;
            bolt.shooter = source;
            bolt.Source = source;
            if (art != null) Instantiate(art, go.transform, false);
            return bolt;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            age += dt;
            if (age >= shot.Lifetime) { End("expired"); return; }

            transform.position += (Vector3)(shot.Direction * (shot.Speed * dt));
            if (Scenery.Overlaps(transform.position, shot.Radius)) { End("hit a wall"); return; }
            TryHit();
        }

        private void TryHit()
        {
            HitScan.Circle(transform.position, shot.Radius, hurtboxes);
            foreach (Hurtbox hurtbox in hurtboxes)
            {
                HitOutcome outcome = hurtbox.TryReceiveHit(new HitInfo
                {
                    Damage = shot.Damage,
                    KnockbackDirection = shot.Direction,
                    KnockbackSpeed = shot.Knockback,
                    AttackerTeam = team,
                    Source = Source,
                    Origin = transform.position,
                    Type = shot.Type,
                    NotParryable = true, // shooter is far away: perfect guard reflects instead of stunning
                });
                if (outcome == HitOutcome.Ignored) continue;

                if (outcome == HitOutcome.PerfectBlocked && shot.Reflectable && !reflected)
                {
                    Reflect(hurtbox);
                    return;
                }
                if (outcome == HitOutcome.Hit) HitStop.RequestForHit(shot.Hitstop, shot.Damage);
                End($"{outcome} on {hurtbox.name}");
                return;
            }
        }

        private void Reflect(Hurtbox by)
        {
            reflected = true;
            team = by.Team;
            Source = by.Health != null ? by.Health.gameObject : by.gameObject;
            Vector2 back = shooter != null ? (Vector2)shooter.transform.position + Vector2.up * 0.5f - (Vector2)transform.position : -shot.Direction;
            shot.Direction = back.sqrMagnitude > 0.0001f ? back.normalized : -shot.Direction;
            shot.Speed *= shot.ReflectSpeedMultiplier;
            shot.Damage *= shot.ReflectDamageMultiplier;
            age = 0f; // full flight time back
            GameLog.Write(LogCategory.Hits, $"{name} reflected by {Source.name}: speed {shot.Speed:0.#}, damage {shot.Damage:0.#}", this);
        }

        private void End(string why)
        {
            if (GameLog.IsOn(LogCategory.Hits)) GameLog.Write(LogCategory.Hits, $"{name} ended: {why}", this);
            Destroy(gameObject);
        }
    }
}
