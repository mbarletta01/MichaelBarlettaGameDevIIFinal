using System.Collections.Generic;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Explosion in the world: Blast.Spawn(center, blastConfig, source: gameObject).
    /// Delay -> impact. Impact: chain IDetonatables first, then hit Hurtboxes (player / enemy damage by team).
    /// Chain first so an Exploder it kills knows it was already set off: one blast per Exploder.
    /// Shown as a ground warning (Explosion kind): GroundWarningsView draws the countdown and the flash.
    /// TransientEffect: outlives the spawner; arena restart clears pending ones.
    /// </summary>
    public class Blast : TransientEffect, IGroundWarning
    {
        private BlastConfig config;
        private float delay;
        private float elapsed;
        private bool detonated;

        private readonly List<Hurtbox> hurtboxes = new List<Hurtbox>();
        private readonly List<IDetonatable> detonatables = new List<IDetonatable>();

        /// <summary>Any blast went off. Presentation only.</summary>
        public static event System.Action<Vector2, BlastConfig> AnyDetonated;

        /// <param name="source">Never hit or chained by its own blast. May be null.</param>
        /// <param name="delay">Seconds before it goes off. 0 = next frame.</param>
        public static Blast Spawn(Vector2 center, BlastConfig config, GameObject source, float delay = 0f)
        {
            if (config == null)
            {
                Debug.LogError($"Blast from {(source != null ? source.name : "nothing")} has no BlastConfig.", source);
                return null;
            }
            var go = new GameObject("Blast");
            go.transform.position = center;
            var blast = go.AddComponent<Blast>();
            blast.config = config;
            blast.delay = delay;
            blast.Source = source;
            GroundWarnings.Announce(blast);
            return blast;
        }

        // ---------- IGroundWarning ----------

        public GroundWarningKind Kind => GroundWarningKind.Explosion;
        public Vector2 Center => transform.position;
        public float Radius => config != null ? config.Radius : 0f;
        public float Progress => delay > 0f ? Mathf.Clamp01(elapsed / delay) : 1f;
        public float TimeLeft => Mathf.Max(0f, delay - elapsed);
        public bool Locked => true;
        public float FallHeight => -1f; // nothing falling: no shadow

        // Scaled time: hitstop freezes pending blasts.
        private void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= delay) Impact(transform.position);
        }

        // Cleared before going off (arena restart): take the warning down.
        private void OnDestroy()
        {
            if (!detonated) GroundWarnings.End(this, impact: false);
        }

        private void Impact(Vector2 center)
        {
            detonated = true;

            // 1. Chain reactions.
            HitScan.FindInCircle(center, config.Radius, detonatables);
            foreach (IDetonatable d in detonatables)
            {
                if (Source != null && d is Component c && c.gameObject == Source) continue;
                d.Detonate(config.ChainDelay);
            }

            // 2. Damage. HitsAllies reaches both teams.
            HitScan.Circle(center, config.Radius, hurtboxes);
            bool hitPlayer = false;
            foreach (Hurtbox hurtbox in hurtboxes)
            {
                bool isPlayer = hurtbox.Team == Team.Player;
                float damage = isPlayer ? config.PlayerDamage : config.EnemyDamage;
                if (damage <= 0f) continue;

                Vector2 away = (Vector2)hurtbox.transform.position - center;
                HitOutcome outcome = hurtbox.TryReceiveHit(new HitInfo
                {
                    Damage = damage,
                    KnockbackDirection = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.down,
                    KnockbackSpeed = config.KnockbackSpeed,
                    AttackerTeam = Team.Enemy,
                    HitsAllies = true,
                    Source = Source,
                    Origin = center,
                    Unblockable = config.Unblockable,
                    BreaksGuard = config.BreaksGuard,
                    NotParryable = true, // the source is usually already gone; nothing to stun
                    Type = config.DamageType,
                    ApplyDamageOverTime = config.OnHitDamageOverTime,
                });
                if (isPlayer && outcome == HitOutcome.Hit) hitPlayer = true;
            }
            if (hitPlayer) HitStop.RequestForHit(config.Hitstop, config.PlayerDamage);

            GroundWarnings.End(this, impact: true); // the view plays the flash
            SafeEvent.Raise(AnyDetonated, center, config, this);
            Destroy(gameObject);
        }
    }
}
