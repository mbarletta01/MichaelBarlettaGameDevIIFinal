using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>
    /// Charger. Approach -> Windup (aim line tracks, then locks) -> Charge (hits once each) -> Skid -> Recovery (punish).
    /// Ran past the player: skids early (Overshoot After Miss) instead of running the full distance.
    /// Walls: limited ricochets, then crash (recoil + daze). Numbers: ChargerConfig. Aim line: ChargerView.
    /// </summary>
    public class ChargerEnemy : EnemyBase
    {
        [SerializeField] private ChargerConfig config;

        private enum Phase { Approach, Windup, Charge, Skid, Recovery }

        private Phase phase = Phase.Approach;
        private float phaseTime;
        private float speed; // current charge/skid speed along Facing
        private float cooldownRemaining;
        private float distanceTravelled;
        private float missedAt = -1f; // distance travelled when it passed the player; -1 = not yet
        private int bouncesUsed;

        private readonly HashSet<Hurtbox> hitThisCharge = new HashSet<Hurtbox>();
        private readonly List<Hurtbox> hurtboxes = new List<Hurtbox>();

        protected override EnemyConfigBase BaseConfig => config;

        /// <summary>Winding up a charge. ChargerView draws the aim line.</summary>
        public bool IsWindingUp => phase == Phase.Windup && !IsDead;
        /// <summary>Aim stopped following the player: the charge goes where Facing points.</summary>
        public bool AimLocked => IsWindingUp && config != null && phaseTime >= config.Windup * config.AimTrackFraction;

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        protected override void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this); // before base.Awake, which checks the config
            base.Awake();
        }

        protected override void Think(float dt)
        {
            phaseTime += dt;
            bool hasTarget = TryGetTargetPoint(out Vector2 targetPoint);
            Vector2 toTarget = targetPoint - BodyCenter;

            switch (phase)
            {
                case Phase.Approach:
                    DebugState = "Approach";
                    cooldownRemaining -= dt;
                    if (!hasTarget) { StopMoving(dt); break; }

                    // Cooldown or no turn: circle.
                    if (cooldownRemaining > 0f || !TryTakeAttackTurn())
                    {
                        DebugState = "Wait";
                        WaitForTurn(targetPoint, dt);
                        break;
                    }

                    TurnToward(toTarget, dt);
                    if (toTarget.magnitude <= config.ChargeTriggerRange)
                        EnterPhase(Phase.Windup);
                    else
                        MoveToward(targetPoint, 1f, dt, stopDistance: 1f);
                    break;

                case Phase.Windup:
                    DebugState = "Windup";
                    StopMoving(dt);
                    bool tracking = phaseTime < config.Windup * config.AimTrackFraction;
                    if (tracking && hasTarget) FaceInstantly(toTarget);
                    if (phaseTime >= config.Windup) EnterPhase(Phase.Charge);
                    break;

                case Phase.Charge:
                    DebugState = "Charge";
                    // Ramp up to full speed.
                    speed = Mathf.MoveTowards(speed, config.ChargeSpeed, config.ChargeAcceleration * dt);
                    Body.linearVelocity = Facing * speed;
                    distanceTravelled += speed * dt;
                    CheckHits();
                    if (phase != Phase.Charge) break;
                    if (distanceTravelled >= config.MaxChargeDistance || OvershotAfterMiss(hasTarget, toTarget)) EnterPhase(Phase.Skid);
                    break;

                case Phase.Skid:
                    DebugState = "Skid";
                    // Skid along the same line; still dangerous while fast.
                    speed = Mathf.MoveTowards(speed, 0f, config.SkidDeceleration * dt);
                    Body.linearVelocity = Facing * speed;
                    if (speed > config.ChargeSpeed * config.SkidHitSpeedFraction) CheckHits();
                    if (phase == Phase.Skid && speed <= 0.01f) EnterPhase(Phase.Recovery);
                    break;

                case Phase.Recovery:
                    DebugState = "Recovery";
                    StopMoving(dt);
                    if (phaseTime >= config.Recovery) EnterPhase(Phase.Approach);
                    break;
            }
        }

        private void EnterPhase(Phase next)
        {
            phase = next;
            phaseTime = 0f;
            SetAttacking(next == Phase.Windup);

            switch (next)
            {
                case Phase.Charge:
                    distanceTravelled = 0f;
                    missedAt = -1f;
                    bouncesUsed = 0;
                    speed = 0f;
                    hitThisCharge.Clear();
                    break;
                case Phase.Recovery:
                    speed = 0f;
                    break;
                case Phase.Approach:
                    ReleaseAttackTurn(); // attack over
                    cooldownRemaining = RandomizedCooldown(config.Cooldown);
                    break;
            }
        }

        /// <summary>Player now behind us (we ran past): skid once Overshoot After Miss further on.</summary>
        private bool OvershotAfterMiss(bool hasTarget, Vector2 toTarget)
        {
            if (missedAt < 0f)
            {
                if (!hasTarget || hitThisCharge.Count > 0 || Vector2.Dot(toTarget, Facing) >= 0f) return false;
                missedAt = distanceTravelled;
                GameLog.Write(LogCategory.State, $"{name} charge missed after {distanceTravelled:0.#} tiles, skidding in {config.OvershootAfterMiss:0.#}", this);
            }
            return distanceTravelled - missedAt >= config.OvershootAfterMiss;
        }

        protected override void OnInterrupted()
        {
            // Stunned: restart from approach, with cooldown.
            if (phase != Phase.Approach) EnterPhase(Phase.Approach);
        }

        private void CheckHits()
        {
            HitScan.Circle(BodyCenter, config.HitRadius, hurtboxes);

            foreach (Hurtbox hurtbox in hurtboxes)
            {
                bool isAlly = hurtbox.Team == Team.Enemy;
                if (isAlly && config.AllyDamageMultiplier <= 0f) continue;
                if (!hitThisCharge.Add(hurtbox)) continue; // already hit by this charge

                Vector2 away = (Vector2)hurtbox.transform.position - (Vector2)transform.position;
                // Shove sideways-forward, out of the charge path.
                Vector2 knockDir = (Facing + (away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.zero)).normalized;

                var hit = new HitInfo
                {
                    Damage = config.Damage * (isAlly ? config.AllyDamageMultiplier : 1f),
                    KnockbackDirection = knockDir.sqrMagnitude > 0.0001f ? knockDir : Facing,
                    KnockbackSpeed = config.KnockbackSpeed,
                    AttackerTeam = Team.Enemy,
                    Source = gameObject,
                    Origin = transform.position,
                    HitsAllies = true,
                };

                HitOutcome outcome = hurtbox.TryReceiveHit(hit);
                if (outcome == HitOutcome.Ignored) { hitThisCharge.Remove(hurtbox); continue; }

                if (outcome == HitOutcome.Hit && !isAlly) HitStop.RequestForHit(config.Hitstop, hit.Damage);
                if (outcome == HitOutcome.PerfectBlocked)
                {
                    // Guard stunned us: stop now.
                    Body.linearVelocity = Vector2.zero;
                    return;
                }
            }
        }

        // Unity calls this when our collider starts touching another non-trigger collider.
        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (phase != Phase.Charge && phase != Phase.Skid) return;
            // Walls = immovable colliders (static / kinematic, e.g. boss base). Moving bodies go through CheckHits.
            if (collision.rigidbody != null && collision.rigidbody.bodyType == RigidbodyType2D.Dynamic) return;

            // Own tracked speed: physics already zeroed velocity.
            Vector2 normal = collision.GetContact(0).normal;

            if (bouncesUsed < config.MaxWallBounces && speed > 0.5f)
            {
                // Ricochet with speed loss; skid out, no re-acceleration.
                bouncesUsed++;
                FaceInstantly(Vector2.Reflect(Facing, normal));
                speed *= config.BounceSpeedRetention;
                Body.linearVelocity = Facing * speed;
                hitThisCharge.Clear(); // a ricochet can hit the same target again
                EnterPhase(Phase.Skid);
            }
            else
            {
                // Crash: recoil off the wall, then dazed.
                float impactSpeed = speed;
                EnterPhase(Phase.Recovery);
                Body.linearVelocity = Vector2.zero;
                if (config.CrashRecoilFraction > 0f) Knockback.Push(normal * (impactSpeed * config.CrashRecoilFraction));
                if (config.WallCrashStun > 0f) Knockback.Stun(config.WallCrashStun, ignoreImmunity: true); // base class interrupts next step
            }
        }
    }
}
