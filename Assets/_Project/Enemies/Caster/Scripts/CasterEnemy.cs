using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>
    /// Caster. Reposition (keep distance) -> Aim (tracks, then locks) -> fire a Bolt -> ...
    /// Aim is announced (IsAiming / AimDirection / AimLocked); CasterView draws it. Rules: CasterConfig.
    /// </summary>
    public class CasterEnemy : EnemyBase, IDebugInfo
    {
        [SerializeField] private CasterConfig config;

        private enum Phase { Reposition, Aim }

        private Phase phase = Phase.Reposition;
        private float phaseTime;
        private float cooldownRemaining;

        protected override EnemyConfigBase BaseConfig => config;

        // ---------- What the view reads ----------

        public bool IsAiming => phase == Phase.Aim && !IsDead;
        /// <summary>Where the bolt will go (unit).</summary>
        public Vector2 AimDirection { get; private set; } = Vector2.down;
        /// <summary>Stopped tracking: the shot is committed.</summary>
        public bool AimLocked => IsAiming && config != null && phaseTime >= config.Windup * config.AimTracking;
        /// <summary>0 at aim start, 1 at the shot.</summary>
        public float AimProgress => IsAiming && config != null ? Mathf.Clamp01(phaseTime / config.Windup) : 0f;
        public float AttackRange => config != null ? config.AttackRange : 0f;

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        protected override void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            base.Awake();
        }

        protected override void Think(float dt)
        {
            phaseTime += dt;
            bool hasTarget = TryGetTargetPoint(out Vector2 targetPoint);
            Vector2 toTarget = targetPoint - BodyCenter;

            switch (phase)
            {
                case Phase.Reposition:
                    cooldownRemaining -= dt;
                    if (!hasTarget) { DebugState = "Idle"; StopMoving(dt); break; }
                    DebugState = KeepAtRange(targetPoint, config.FleeRange, config.PreferredMaxRange, config.FleeSpeedMultiplier, dt);
                    if (cooldownRemaining <= 0f && !ShotInFlight && toTarget.magnitude <= config.AttackRange && TryTakeAttackTurn())
                        EnterPhase(Phase.Aim, toTarget);
                    break;

                case Phase.Aim:
                    DebugState = AimLocked ? "Locked" : "Aim";
                    StopMoving(dt);
                    if (hasTarget && !AimLocked && toTarget.sqrMagnitude > 0.0001f) AimDirection = toTarget.normalized;
                    FaceInstantly(AimDirection);
                    if (phaseTime >= config.Windup)
                    {
                        ReleaseAttackTurnWhenGone(Cast()); // turn kept until the bolt hits / expires
                        cooldownRemaining = RandomizedCooldown(config.Cooldown);
                        EnterPhase(Phase.Reposition, toTarget);
                    }
                    break;
            }
        }

        private void EnterPhase(Phase next, Vector2 toTarget)
        {
            phase = next;
            phaseTime = 0f;
            SetAttacking(next == Phase.Aim);
            if (next == Phase.Aim && toTarget.sqrMagnitude > 0.0001f) AimDirection = toTarget.normalized;
        }

        protected override void OnInterrupted()
        {
            // Interrupted aim: no shot, half cooldown.
            if (phase == Phase.Aim) cooldownRemaining = config != null ? config.Cooldown * 0.5f : 0f;
            EnterPhase(Phase.Reposition, Vector2.zero);
        }

        /// <summary>Returns the bolt.</summary>
        private GameObject Cast()
        {
            Bolt bolt = Bolt.Fire(BodyCenter, new BoltShot
            {
                Direction = AimDirection,
                Speed = config.BoltSpeed,
                Radius = config.BoltRadius,
                Lifetime = config.BoltLifetime,
                Damage = config.BoltDamage,
                Knockback = config.BoltKnockback,
                Type = config.BoltDamageType,
                Hitstop = config.Hitstop,
                Reflectable = config.PerfectGuardReflects,
                ReflectSpeedMultiplier = config.ReflectSpeedMultiplier,
                ReflectDamageMultiplier = config.ReflectDamageMultiplier,
            }, gameObject, Team.Enemy, config.BoltArt);

            GameLog.Write(LogCategory.State, $"{name} cast a bolt: {config.BoltDamage:0.#} " +
                $"{(config.BoltDamageType != null ? config.BoltDamageType.name : "untyped")} dmg at {config.BoltSpeed:0.#} tiles/s", this);
            return bolt.gameObject;
        }

        public string DebugTitle => "Caster";

        public void AppendDebugInfo(StringBuilder into)
        {
            into.Append("phase: ").Append(phase).Append(AimLocked ? " (locked)" : "")
                .Append("   cooldown ").AppendLine(Mathf.Max(0f, cooldownRemaining).ToString("0.0"));
            into.Append("bolt: ").Append(config != null ? config.BoltDamage.ToString("0.#") : "-").Append(" dmg, ")
                .AppendLine(config != null && config.PerfectGuardReflects ? "reflectable" : "not reflectable");
        }
    }
}
