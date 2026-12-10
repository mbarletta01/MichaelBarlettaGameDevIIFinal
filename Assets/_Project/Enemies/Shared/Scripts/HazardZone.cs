using System.Collections.Generic;
using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>
    /// Lingering damage circle on a fixed tick. Unblockable, no hitstun: a slow drain.
    /// Spawned by LobberEnemy; self-destroys. Drawn by GroundWarningsView (Lingering).
    /// </summary>
    public class HazardZone : TransientEffect, IGroundWarning
    {
        private float radius;
        private float remaining;
        private float tickInterval;
        private float tickDamage;
        private bool hurtsEnemies;
        private float tickTimer;
        private float duration;
        private Vector2 center;
        private bool ended;

        private readonly List<Hurtbox> hurtboxes = new List<Hurtbox>();

        /// <summary>Runtime object: spawner hands over config numbers right after AddComponent.</summary>
        public void Init(float radius, float duration, float tickInterval, float tickDamage, bool hurtsEnemies,
            GameObject source)
        {
            this.radius = radius;
            remaining = duration;
            this.duration = Mathf.Max(0.01f, duration);
            center = transform.position;
            this.tickInterval = Mathf.Max(0.05f, tickInterval); // guard: 0 would damage every physics step
            this.tickDamage = tickDamage;
            this.hurtsEnemies = hurtsEnemies;
            Source = source; // cleanup only: ticks have no attacker
            tickTimer = 0f;  // tick immediately on landing

            GroundWarnings.Announce(this);
        }

        // ---------- What the warning view reads ----------

        public GroundWarningKind Kind => GroundWarningKind.Lingering;
        public Vector2 Center => center;
        public float Radius => radius;
        public float Progress => Mathf.Clamp01(remaining / duration);
        public float TimeLeft => Mathf.Max(0f, remaining);
        public bool Locked => true;
        public float FallHeight => -1f;

        private void OnDestroy()
        {
            if (ended) return;
            ended = true;
            GroundWarnings.End(this, impact: false);
        }

        private void FixedUpdate()
        {
            remaining -= Time.fixedDeltaTime;
            if (remaining <= 0f) { Destroy(gameObject); return; }

            tickTimer -= Time.fixedDeltaTime;
            if (tickTimer <= 0f)
            {
                tickTimer += tickInterval;
                Tick();
            }
        }

        private void Tick()
        {
            HitScan.Circle(transform.position, radius, hurtboxes);

            foreach (Hurtbox hurtbox in hurtboxes)
            {
                if (hurtbox.Team == Team.Enemy && !hurtsEnemies) continue;

                hurtbox.TryReceiveHit(new HitInfo
                {
                    Damage = tickDamage,
                    KnockbackDirection = Vector2.zero,
                    KnockbackSpeed = 0f,
                    AttackerTeam = Team.Enemy,
                    // No Source: outlives the thrower, and hurts it too.
                    Source = null,
                    Origin = transform.position,
                    Unblockable = true,
                    NotParryable = true,
                    NoHitstun = true,
                    IsDamageOverTime = true, // small repeated ticks: armor ignores them, like other DoT
                    HitsAllies = hurtsEnemies,
                });
            }
        }
    }
}
