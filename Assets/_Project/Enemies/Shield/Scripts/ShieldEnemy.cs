using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>
    /// Shield. Advance (chase, or stand between a protected ally and the player) -> Bash windup / active / recovery.
    /// Guard (IHitInterceptor): blockable hits from the front arc do 0 and wear its GuardMeter down.
    /// Worn to 0, or a BreaksGuard hit from the front: guard breaks, stagger (numbers on its CombatantStats).
    /// Guard down while stunned. Turns slowly on purpose. Drawn by ShieldView.
    /// </summary>
    [RequireComponent(typeof(GuardMeter))]
    public class ShieldEnemy : EnemyBase, IHitInterceptor
    {
        [SerializeField] private ShieldEnemyConfig config;
        private GuardMeter guard;

        private enum Phase { Advance, BashWindup, BashActive, BashRecovery }

        private Phase phase = Phase.Advance;
        private float phaseTime;
        private float bashCooldownRemaining;
        private bool bashHitThisSwing;
        private readonly List<Hurtbox> hurtboxes = new List<Hurtbox>();

        protected override EnemyConfigBase BaseConfig => config;

        /// <summary>Guard up: front hits are blocked (down while stunned).</summary>
        public bool IsGuarding => !IsDead && !Knockback.IsStunned && config != null;
        /// <summary>Guard width (degrees, centred on Facing).</summary>
        public float GuardArc => config != null ? config.GuardArc : 0f;
        public bool IsBashWindingUp => phase == Phase.BashWindup && !IsDead;
        public bool IsBashActive => phase == Phase.BashActive && !IsDead;
        /// <summary>A front hit was blocked. Views flash.</summary>
        public event System.Action Blocked;
        /// <summary>Guard number (read-only for views).</summary>
        public GuardMeter Guard => guard;

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        protected override void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this); // before base.Awake, which checks the config
            base.Awake();
            // Older prefabs may lack it: no numbers on it, so adding one changes nothing but the wiring.
            if (!TryGetComponent(out guard)) guard = gameObject.AddComponent<GuardMeter>();
        }

        protected override void Think(float dt)
        {
            phaseTime += dt;
            bool hasTarget = TryGetTargetPoint(out Vector2 targetPoint);
            Vector2 toTarget = targetPoint - BodyCenter;

            switch (phase)
            {
                case Phase.Advance:
                    bashCooldownRemaining -= dt;
                    if (!hasTarget) { DebugState = "Idle"; StopMoving(dt); break; }

                    TurnToward(toTarget, dt);

                    EnemyBase ally = FindAllyToProtect();
                    if (ally != null)
                    {
                        DebugState = "Protect";
                        Vector2 allyToPlayer = targetPoint - ally.BodyCenter;
                        Vector2 guardPoint = ally.BodyCenter + (allyToPlayer.sqrMagnitude > 0.0001f ? allyToPlayer.normalized : Vector2.down) * config.ProtectDistance;
                        MoveToward(guardPoint, 1f, dt, stopDistance: 0.2f);
                    }
                    else if (bashCooldownRemaining <= 0f && TryTakeAttackTurn())
                    {
                        DebugState = "Advance";
                        MoveToward(targetPoint, 1f, dt, stopDistance: config.ApproachStopDistance);
                    }
                    else
                    {
                        DebugState = "Wait";
                        WaitForTurn(targetPoint, dt);
                    }

                    // Reactive: bashes up close with or without a turn.
                    bool inFront = Vector2.Angle(Facing, toTarget) <= config.GuardArc * 0.5f;
                    if (bashCooldownRemaining <= 0f && toTarget.magnitude <= config.BashTriggerRange && inFront)
                        EnterPhase(Phase.BashWindup);
                    break;

                case Phase.BashWindup:
                    DebugState = "Bash!";
                    StopMoving(dt);
                    if (phaseTime >= config.BashWindup) EnterPhase(Phase.BashActive);
                    break;

                case Phase.BashActive:
                    DebugState = "Bash!";
                    StopMoving(dt);
                    if (!bashHitThisSwing) TryBash();
                    if (phaseTime >= config.BashActive) EnterPhase(Phase.BashRecovery);
                    break;

                case Phase.BashRecovery:
                    DebugState = "Recover";
                    StopMoving(dt);
                    if (phaseTime >= config.BashRecovery) EnterPhase(Phase.Advance);
                    break;
            }
        }

        private void EnterPhase(Phase next)
        {
            phase = next;
            phaseTime = 0f;
            SetAttacking(next == Phase.BashWindup || next == Phase.BashActive);
            if (next == Phase.BashWindup) bashHitThisSwing = false;
            if (next == Phase.BashActive) TryBash();
            if (next == Phase.Advance)
            {
                ReleaseAttackTurn();
                bashCooldownRemaining = RandomizedCooldown(config.BashCooldown);
            }
        }

        protected override void OnInterrupted()
        {
            if (phase != Phase.Advance) EnterPhase(Phase.Advance);
        }

        private EnemyBase FindAllyToProtect()
        {
            EnemyBase best = null;
            float bestDistance = config.ProtectSearchRadius;
            foreach (EnemyBase other in Active)
            {
                if (other == this || other.IsDead || !other.WantsProtection) continue;
                float d = Vector2.Distance(other.BodyCenter, BodyCenter);
                if (d <= bestDistance) { best = other; bestDistance = d; }
            }
            return best;
        }

        // ---------- Guard ----------

        public HitOutcome Intercept(ref HitInfo hit)
        {
            if (config == null || IsDead || Knockback.IsStunned || hit.Unblockable) return HitOutcome.Hit;

            Vector2 incoming = hit.Origin - BodyCenter;
            bool fromFront = incoming.sqrMagnitude < 0.0001f || Vector2.Angle(Facing, incoming) <= config.GuardArc * 0.5f;
            if (!fromFront) return HitOutcome.Hit;

            // The guard decides: chip, or break (stagger is applied by the meter).
            GuardBreak broke = guard.Block(hit);
            if (broke == GuardBreak.Flag) return HitOutcome.Hit; // a BreaksGuard hit lands in full

            // Blocked, including the hit that wears the guard to 0: no damage.
            hit.Damage = 0f;
            hit.KnockbackSpeed *= config.BlockedKnockbackFraction;
            if (broke == GuardBreak.None) HitStop.Request(config.BlockHitstop); // a break gets its own freeze (CombatFeedback)
            SafeEvent.Raise(Blocked, this);
            return HitOutcome.Blocked;
        }

        // ---------- Bash ----------

        /// <summary>The bash hit area: center, size (x along Facing, y across), angle in degrees.</summary>
        public void GetBashBox(out Vector2 center, out Vector2 size, out float angle)
        {
            // Near edge at Bash Start Offset (body heights); box extends Reach.
            center = BodyCenter + Facing * (config.BashReach * 0.5f + config.BashStartOffset * BodyScale.Size(transform));
            size = new Vector2(config.BashReach, config.BashWidth); // x along Facing, y across
            angle = Mathf.Atan2(Facing.y, Facing.x) * Mathf.Rad2Deg;
        }

        private void TryBash()
        {
            GetBashBox(out Vector2 center, out Vector2 size, out float angle);
            HitScan.Box(center, size, angle, hurtboxes);

            foreach (Hurtbox hurtbox in hurtboxes)
            {
                if (hurtbox.Team == Team.Enemy) continue;

                HitOutcome outcome = hurtbox.TryReceiveHit(new HitInfo
                {
                    Damage = config.BashDamage,
                    KnockbackDirection = Facing,
                    KnockbackSpeed = config.BashKnockback,
                    AttackerTeam = Team.Enemy,
                    Source = gameObject,
                    Origin = transform.position,
                });
                if (outcome == HitOutcome.Ignored) continue;

                bashHitThisSwing = true;
                if (outcome == HitOutcome.Hit) HitStop.RequestForHit(config.BashHitstop, config.BashDamage);
                return;
            }
        }
    }
}
