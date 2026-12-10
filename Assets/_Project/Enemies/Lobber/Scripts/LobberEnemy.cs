using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>
    /// Lobber. Reposition (back off / close in) -> Windup -> Throw -> ...
    /// Throw spawns a LobbedProjectile that leaves a HazardZone; both outlive the Lobber.
    /// </summary>
    public class LobberEnemy : EnemyBase
    {
        [SerializeField] private LobberConfig config;

        [Header("Placeholder Visual")]
        [Tooltip("Projectile sprite.")]
        [SerializeField] private Sprite projectileSprite;
        [SerializeField] private Material projectileMaterial;
        // Warning and puddle colours: GroundWarningStyle (shared).

        private enum Phase { Reposition, Windup }

        private Phase phase = Phase.Reposition;
        private float phaseTime;
        private float cooldownRemaining;
        private readonly List<HazardZone> myHazards = new List<HazardZone>();

        protected override EnemyConfigBase BaseConfig => config;

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        protected override void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this); // before base.Awake, which checks the config
            base.Awake();
            // No sprite: borrow this enemy's (on Visual/Body).
            SpriteRenderer sr = projectileSprite == null ? GetComponentInChildren<SpriteRenderer>() : null;
            if (sr != null)
            {
                projectileSprite = sr.sprite;
                if (projectileMaterial == null) projectileMaterial = sr.sharedMaterial;
            }
        }

        protected override void Think(float dt)
        {
            phaseTime += dt;
            bool hasTarget = TryGetTargetPoint(out Vector2 targetPoint);
            Vector2 toTarget = targetPoint - BodyCenter;
            float distance = toTarget.magnitude;

            switch (phase)
            {
                case Phase.Reposition:
                    cooldownRemaining -= dt;
                    if (!hasTarget) { DebugState = "Idle"; StopMoving(dt); break; }

                    DebugState = KeepAtRange(targetPoint, config.FleeRange, config.PreferredMaxRange, config.FleeSpeedMultiplier, dt);

                    if (cooldownRemaining <= 0f && !ShotInFlight && distance <= config.AttackRange && TryTakeAttackTurn())
                    {
                        phase = Phase.Windup;
                        phaseTime = 0f;
                        SetAttacking(true);
                    }
                    break;

                case Phase.Windup:
                    DebugState = "Windup";
                    StopMoving(dt);
                    if (hasTarget) TurnToward(toTarget, dt);
                    if (phaseTime >= config.Windup)
                    {
                        GameObject lob = hasTarget ? Throw() : null;
                        ReleaseAttackTurnWhenGone(lob); // turn kept until it lands: Max Attackers caps lobs in the air
                        phase = Phase.Reposition;
                        phaseTime = 0f;
                        SetAttacking(false);
                        cooldownRemaining = RandomizedCooldown(config.Cooldown);
                    }
                    break;
            }
        }

        protected override void OnInterrupted()
        {
            // Interrupted windup: no throw, no full cooldown.
            if (phase == Phase.Windup) cooldownRemaining = config != null ? config.Cooldown * 0.5f : 0f;
            phase = Phase.Reposition;
            phaseTime = 0f;
            SetAttacking(false);
        }

        /// <summary>Returns the projectile.</summary>
        private GameObject Throw()
        {
            // Aim at target's feet, optionally leading.
            Vector2 landing = (Vector2)Target.position;
            if (config.LeadTarget > 0f && Target.TryGetComponent(out Rigidbody2D targetBody))
                landing += targetBody.linearVelocity * (config.FlightTime * config.LeadTarget);

            // Code-built projectile; SpawnHazard is its landing callback.
            var go = new GameObject($"{name}_Projectile");
            var projectile = go.AddComponent<LobbedProjectile>();
            projectile.Init(BodyCenter, landing, config.FlightTime, config.ImpactRadius, config.ImpactDamage, config.ImpactKnockback,
                gameObject, projectileSprite, projectileMaterial, GroundWarningKind.Thrown, SpawnHazard);
            return go;
        }

        private void SpawnHazard(Vector2 position)
        {
            if (this == null) return; // Lobber was destroyed while the projectile was in the air
            if (config.HazardDuration <= 0f || config.HazardRadius <= 0f) return;

            myHazards.RemoveAll(h => h == null);
            while (myHazards.Count > 0 && myHazards.Count >= config.MaxActiveHazards) // Count > 0: can't loop forever if max is 0
            {
                Destroy(myHazards[0].gameObject);
                myHazards.RemoveAt(0);
            }

            var go = new GameObject($"{name}_Hazard");
            go.transform.position = position;
            var hazard = go.AddComponent<HazardZone>();
            hazard.Init(config.HazardRadius, config.HazardDuration, config.HazardTickInterval, config.HazardTickDamage,
                config.HazardHurtsEnemies, gameObject);
            myHazards.Add(hazard);
        }
    }
}
