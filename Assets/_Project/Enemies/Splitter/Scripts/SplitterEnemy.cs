using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>
    /// Splitter. WakeUp -> Chase -> Windup (ground warning) -> Slam (hits all around once) -> Recovery.
    /// Death: Split Into copies pop out (SplitterEnemy.Split.cs). Rules: SplitterConfig.
    /// </summary>
    public partial class SplitterEnemy : EnemyBase, IDebugInfo
    {
        [SerializeField] private SplitterConfig config;

        private enum Phase { WakeUp, Chase, Windup, Recovery }

        private Phase phase = Phase.WakeUp;
        private float phaseTime;
        private float cooldownRemaining;
        private readonly List<Hurtbox> hurtboxes = new List<Hurtbox>();

        protected override EnemyConfigBase BaseConfig => config;

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        protected override void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            base.Awake();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Health.Died += Split;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Health.Died -= Split;
            EndWarning(impact: false);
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
                    StopMoving(dt); // also bleeds off the split pop
                    if (phaseTime >= config.WakeUpDelay) EnterPhase(Phase.Chase);
                    break;

                case Phase.Chase:
                    if (!hasTarget) { DebugState = "Idle"; StopMoving(dt); break; }
                    if (cooldownRemaining > 0f || !TryTakeAttackTurn())
                    {
                        DebugState = "Wait";
                        WaitForTurn(targetPoint, dt);
                        break;
                    }
                    DebugState = "Chase";
                    TurnToward(toTarget, dt);
                    if (toTarget.magnitude <= config.SlamRange) EnterPhase(Phase.Windup);
                    else MoveToward(targetPoint, 1f, dt, stopDistance: 0.3f);
                    break;

                case Phase.Windup:
                    DebugState = "Windup";
                    StopMoving(dt);
                    if (phaseTime >= config.Windup) { Slam(); EnterPhase(Phase.Recovery); }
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
            Phase previous = phase;
            phase = next;
            phaseTime = 0f;
            SetAttacking(next == Phase.Windup);

            if (next == Phase.Windup) StartWarning();
            if (next == Phase.Recovery) cooldownRemaining = RandomizedCooldown(config.Cooldown);
            if (next == Phase.Chase && previous != Phase.WakeUp) ReleaseAttackTurn(); // attack over
        }

        protected override void OnInterrupted()
        {
            EndWarning(impact: false);
            if (config == null) return;
            if (phase == Phase.Windup) cooldownRemaining = RandomizedCooldown(config.Cooldown);
            if (phase != Phase.WakeUp) EnterPhase(Phase.Chase);
        }

        private void Slam()
        {
            EndWarning(impact: true);
            Vector2 center = transform.position; // feet: it lands on the ground
            HitScan.Circle(center, config.SlamRadius, hurtboxes);
            int landed = 0;
            foreach (Hurtbox hurtbox in hurtboxes)
            {
                if (hurtbox.Team == Team.Enemy) continue;
                Vector2 away = (Vector2)hurtbox.transform.position - center;
                HitOutcome outcome = hurtbox.TryReceiveHit(new HitInfo
                {
                    Damage = config.Damage,
                    KnockbackDirection = away.sqrMagnitude > 0.0001f ? away.normalized : Facing,
                    KnockbackSpeed = config.Knockback,
                    AttackerTeam = Team.Enemy,
                    Source = gameObject,
                    Origin = center,
                });
                if (outcome == HitOutcome.Hit) { landed++; HitStop.RequestForHit(config.Hitstop, config.Damage); }
            }
            GameLog.Write(LogCategory.State, $"{name} slammed: radius {config.SlamRadius:0.#}, hit {landed}", this);
        }

        public string DebugTitle => "Splitter";

        public void AppendDebugInfo(StringBuilder into)
        {
            into.Append("phase: ").Append(phase).Append("   cooldown ").AppendLine(Mathf.Max(0f, cooldownRemaining).ToString("0.0"));
            into.Append("splits into: ").AppendLine(config != null && config.SplitCount > 0
                ? $"{config.SplitCount} x {config.SplitInto.name}" : "nothing");
        }
    }
}
