using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>WakeUp -> Chase -> Windup -> Lunge (hits once) -> Skid -> Recovery. Spawned by the boss or placed.</summary>
    public class SwarmerEnemy : EnemyBase
    {
        [SerializeField] private SwarmerConfig config;

        private enum Phase { WakeUp, Chase, Windup, Lunge, Skid, Recovery }

        private Phase phase = Phase.WakeUp;
        private float phaseTime;
        private float cooldownRemaining;
        private float speed;
        private bool hitThisLunge;

        private readonly List<Hurtbox> hurtboxes = new List<Hurtbox>();

        protected override EnemyConfigBase BaseConfig => config;

        /// <summary>Winding up a lunge. SwarmerView draws the line.</summary>
        public bool IsWindingUp => phase == Phase.Windup && !IsDead;
        /// <summary>How far the lunge carries (tiles).</summary>
        public float LungeDistance => config != null ? config.LungeSpeed * config.LungeDuration : 0f;

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        protected override void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            base.Awake();
        }

        protected override void Think(float dt)
        {
            phaseTime += dt;
            cooldownRemaining -= dt;
            bool hasTarget = TryGetTargetPoint(out Vector2 targetPoint);
            Vector2 toTarget = targetPoint - BodyCenter;

            switch (phase)
            {
                case Phase.WakeUp:
                    DebugState = "...";
                    StopMoving(dt);
                    if (phaseTime >= config.WakeUpDelay) EnterPhase(Phase.Chase);
                    break;

                case Phase.Chase:
                    DebugState = "Chase";
                    if (!hasTarget) { StopMoving(dt); break; }
                    // Cooldown or no turn: circle (swarms surround).
                    if (cooldownRemaining > 0f || !TryTakeAttackTurn())
                    {
                        DebugState = "Wait";
                        WaitForTurn(targetPoint, dt);
                        break;
                    }
                    TurnToward(toTarget, dt);
                    if (toTarget.magnitude <= config.AttackRange) EnterPhase(Phase.Windup);
                    else MoveToward(targetPoint, 1f, dt, stopDistance: 0.6f);
                    break;

                case Phase.Windup:
                    DebugState = "Windup";
                    StopMoving(dt);
                    if (hasTarget) FaceInstantly(toTarget);
                    if (phaseTime >= config.Windup) EnterPhase(Phase.Lunge);
                    break;

                case Phase.Lunge:
                    DebugState = "Lunge";
                    Body.linearVelocity = Facing * speed;
                    if (!hitThisLunge) TryHit();
                    if (phaseTime >= config.LungeDuration) EnterPhase(Phase.Skid);
                    break;

                case Phase.Skid:
                    DebugState = "Lunge";
                    speed = Mathf.MoveTowards(speed, 0f, config.LungeSkidDeceleration * dt);
                    Body.linearVelocity = Facing * speed;
                    if (speed <= 0.01f) EnterPhase(Phase.Recovery);
                    break;

                case Phase.Recovery:
                    DebugState = "Recover";
                    StopMoving(dt);
                    if (phaseTime >= config.Recovery) EnterPhase(Phase.Chase);
                    break;
            }
        }

        private void EnterPhase(Phase next)
        {
            phase = next;
            phaseTime = 0f;
            SetAttacking(next == Phase.Windup || next == Phase.Lunge);
            if (next == Phase.Lunge)
            {
                speed = config.LungeSpeed;
                hitThisLunge = false;
            }
            if (next == Phase.Recovery) cooldownRemaining = RandomizedCooldown(config.Cooldown);
            if (next == Phase.Chase) ReleaseAttackTurn(); // back to chasing = the last attack is over
        }

        protected override void OnInterrupted()
        {
            if (phase != Phase.WakeUp && config != null) EnterPhase(Phase.Chase);
            cooldownRemaining = config != null ? RandomizedCooldown(config.Cooldown) : 0f;
        }

        private void TryHit()
        {
            HitScan.Circle(BodyCenter, config.HitRadius, hurtboxes);
            foreach (Hurtbox hurtbox in hurtboxes)
            {
                if (hurtbox.Team == Team.Enemy) continue;

                HitOutcome outcome = hurtbox.TryReceiveHit(new HitInfo
                {
                    Damage = config.Damage,
                    KnockbackDirection = Facing,
                    KnockbackSpeed = config.KnockbackSpeed,
                    AttackerTeam = Team.Enemy,
                    Source = gameObject,
                    Origin = transform.position,
                });
                if (outcome == HitOutcome.Ignored) continue;

                hitThisLunge = true;
                if (outcome == HitOutcome.Hit) HitStop.RequestForHit(config.Hitstop, config.Damage);
                if (outcome == HitOutcome.PerfectBlocked) { speed = 0f; Body.linearVelocity = Vector2.zero; }
                return;
            }
        }
    }
}
