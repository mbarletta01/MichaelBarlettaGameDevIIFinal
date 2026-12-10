using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.World;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Spin: wind up, launch, steer with drift (Steering). Touching things hits and knocks them away; rebound off
    /// enemies and walls. Spin decays, and speed / damage with it. At zero: brief topple.
    /// Shared wind-up: PlayerWindUpSkill. Numbers: SpinSkillConfig.
    /// Whip (timed press in the low zone): spin back up, "WHIP". Too early costs spin, "EARLY". Costs Whip Energy Cost.
    /// Not invulnerable by default; hits knock you out. Cancellable any time (Cancels).
    /// Walls via circle cast; enemies passed through and bounced in HitContacts.
    /// Drawn by SpinSkillView.
    /// </summary>
    public partial class PlayerSpinSkill : PlayerWindUpSkill
    {
        [SerializeField] private SpinSkillConfig config;

        private enum Motion { Spinning, Toppling }

        private Motion motion;
        private float motionTime;
        private float spin; // 0..1
        private readonly Dictionary<Hurtbox, float> lastHitTime = new Dictionary<Hurtbox, float>();
        private readonly List<Hurtbox> scanned = new List<Hurtbox>();
        private readonly List<RaycastHit2D> castHits = new List<RaycastHit2D>();

        protected override WindUpSkillConfig Settings => config;
        public override PlayerState State => PlayerState.Spinning;
        public override string SkillName => "Spin";
        protected override string FallbackActionName => "Player/Skill4";
        public override int ReadoutLine => 4;

        private bool Spinning => IsActive && motion == Motion.Spinning;
        protected override bool PassThroughEnemies => motion == Motion.Spinning;
        protected override bool PassThroughSoftGround => Spinning && config.CanDrill; // .Drilling.cs
        public override float SpinRingAmount => Spinning ? Mathf.Max(0.15f, spin) : 0f;

        // For views (read-only).
        public SpinSkillConfig Config => config;
        /// <summary>Launched and spinning (not winding up or toppling).</summary>
        public bool IsSpinning => Spinning;
        /// <summary>Spin left 0..1; speed and damage follow. Whip zone at the low end.</summary>
        public float SpinAmount => spin;
        protected override string ActiveStatus => motion == Motion.Toppling ? "toppling" : $"spinning {spin * 100f:0}%";

        /// <summary>Cancellable any time per Cancels.</summary>
        protected override bool CanActiveBeCancelledBy(PlayerState next)
        {
            if (motion == Motion.Toppling) return next == PlayerState.Dodging && config.DodgeCancelsTopple;
            if (next == PlayerState.Dodging) return config.DodgeCancelsSpin;
            if (next == PlayerState.Attacking) return config.AttackCancelsSpin;
            return PlayerStateController.IsSkill(next) && config.SkillsCancelSpin;
        }

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        /// <summary>F1 overlay values while spinning.</summary>
        protected override void AppendSkillDebug(System.Text.StringBuilder into)
        {
            into.Append("motion: ").Append(motion).Append("   spin: ").Append((spin * 100f).ToString("0")).Append('%')
                .Append(SpinRules.InWhipZone(spin, config.WhipZone) ? "  (WHIP NOW)" : "").AppendLine();
            into.Append("speed: ").Append(body.linearVelocity.magnitude.ToString("0.0")).Append(" / target ")
                .Append(SpinRules.BySpin(spin, config.SpeedAtNoSpin, config.SpeedAtFullSpin).ToString("0.0"))
                .AppendLine(drilling ? $"   DRILLING (x{config.DrillSpeedMultiplier:0.##})" : "");
        }

        protected override void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this); // before base.Awake, which checks the config
            base.Awake();
        }

        // ---------- Launch ----------

        protected override void Launch()
        {
            spin = Mathf.Lerp(config.SpinAtMinWindUp, 1f, Charge);
            motion = Motion.Spinning;
            motionTime = 0f;
            lastHitTime.Clear();
            SetInvulnerable(config.InvulnerableWhileSpinning);
            body.linearVelocity = AimDirection * SpinRules.BySpin(spin, config.SpeedAtNoSpin, config.SpeedAtFullSpin);
            movement.SetFacing(AimDirection);
        }

        // ---------- Spinning (physics steps) ----------

        protected override void FixedUpdateActive(float dt)
        {
            motionTime += dt;
            if (motion == Motion.Toppling)
            {
                body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, Vector2.zero, config.ToppleDeceleration * dt);
                if (motionTime >= config.ToppleTime) EndSkill();
                return;
            }

            spin -= (config.SpinDecayPerSecond + (drilling ? config.DrillSpinCostPerSecond : 0f)) * dt;
            if (spin <= 0f)
            {
                Topple();
                return;
            }

            Steer(dt);
            HitContacts();
        }

        /// <summary>Head for the held direction, turning at most Steering: the drift.</summary>
        private void Steer(float dt)
        {
            Vector2 velocity = body.linearVelocity;
            float targetSpeed = SpinRules.BySpin(spin, config.SpeedAtNoSpin, config.SpeedAtFullSpin) *
                (drilling ? config.DrillSpeedMultiplier : 1f);
            Vector2 heading = movement.MoveDirection != Vector2.zero ? movement.MoveDirection.normalized
                : velocity.sqrMagnitude > 0.01f ? velocity.normalized // nothing held: keep rolling the way you're going
                : AimDirection;
            velocity = Vector2.MoveTowards(velocity, heading * targetSpeed, config.Steering * dt);
            Drill(velocity, dt); // .Drilling.cs: open the hole before looking for walls

            // Walls: look ahead, bounce, keep Wall Bounce Keep.
            float step = velocity.magnitude * dt;
            if (step > 0.0001f)
            {
                Vector2 dir = velocity / velocity.magnitude;
                if (CastWall(FeetCenter, dir, step, out RaycastHit2D wall))
                {
                    body.position += dir * Mathf.Max(0f, wall.distance - Skin);
                    velocity = Vector2.Reflect(velocity, wall.normal) * config.WallBounceKeep;
                }
            }

            body.linearVelocity = velocity;
            if (velocity.sqrMagnitude > 0.01f) movement.SetFacing(velocity);
        }

        /// <summary>Hit everything touched (once per Rehit Interval), knock away, rebound.</summary>
        private void HitContacts()
        {
            HitScan.Circle(FeetCenter, BodyRadius + config.HitReach, scanned);
            foreach (Hurtbox h in scanned)
            {
                if (!IsTargetable(h)) continue;
                if (lastHitTime.TryGetValue(h, out float last) && Time.time - last < config.RehitInterval) continue;
                lastHitTime[h] = Time.time;

                Vector2 fromTarget = FeetCenter - CenterOf(h.Collider);
                Vector2 normal = fromTarget.sqrMagnitude > 0.0001f ? fromTarget.normalized : -body.linearVelocity.normalized;
                var hit = new HitInfo
                {
                    Damage = SpinRules.BySpin(spin, config.DamageAtNoSpin, config.DamageAtFullSpin),
                    KnockbackDirection = -normal, // away from us
                    KnockbackSpeed = config.Knockback,
                    AttackerTeam = OwnTeam,
                    Source = gameObject,
                    Origin = transform.position,
                    Type = config.DamageType,
                    ApplyDamageOverTime = config.OnHitDamageOverTime,
                    Tag = config.AttackTag,
                };

                HitOutcome outcome = h.TryReceiveHit(hit);
                if (outcome == HitOutcome.Ignored) continue;
                if (outcome == HitOutcome.Hit) HitStop.RequestForHit(config.Hitstop, hit.Damage);

                // Rebound if heading into it; grinding costs spin.
                Vector2 velocity = body.linearVelocity;
                if (Vector2.Dot(velocity, normal) < 0f) body.linearVelocity = Vector2.Reflect(velocity, normal) * config.ReboundKeep;
                spin = Mathf.Max(0f, spin - config.SpinLostPerHit);
            }
        }

        /// <summary>First wall (solid, not a character) along `dir`.</summary>
        private bool CastWall(Vector2 origin, Vector2 dir, float distance, out RaycastHit2D best)
        {
            best = default;
            float bestDistance = float.MaxValue;
            int count = Physics2D.CircleCast(origin, BodyRadius, dir, SolidOnly, castHits, distance + Skin);
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D h = castHits[i];
                if (h.collider == null || h.rigidbody == body) continue;
                if (config.CanDrill && SoftGround.Owns(h.collider)) continue; // dug through, not bounced off
                if (h.rigidbody != null && h.rigidbody.bodyType == RigidbodyType2D.Dynamic) continue; // characters: see HitContacts
                if (Vector2.Dot(dir, h.normal) >= 0f) continue;
                if (h.distance <= 0f && bodyCollider != null && bodyCollider.Distance(h.collider).isOverlapped) continue;
                if (h.distance < bestDistance)
                {
                    best = h;
                    bestDistance = h.distance;
                }
            }
            return bestDistance < float.MaxValue;
        }

        /// <summary>Spin ran out: wobble for Topple Time, sliding to a stop.</summary>
        private void Topple()
        {
            GameLog.Write(LogCategory.Skills, "Spin ran out: toppling", this);
            spin = 0f;
            StopDrilling();
            motion = Motion.Toppling;
            motionTime = 0f;
            SetInvulnerable(false);
            if (config.ToppleTime <= 0f) EndSkill();
        }

        // ---------- Whip ----------

        protected override void UpdateActive(bool pressed)
        {
            if (!pressed || !Spinning || !config.UseWhip) return;

            if (!SpinRules.InWhipZone(spin, config.WhipZone))
            {
                float spinBefore = spin;
                spin = SpinRules.WhippedEarly(spin, config.EarlyWhipPenalty);
                ShowResult("EARLY");
                GameLog.Write(LogCategory.Timing, $"Spin whip EARLY at {spinBefore * 100f:0}% (zone is {config.WhipZone * 100f:0}% or less) -> {spin * 100f:0}%", this);
                return;
            }
            if (!TrySpend(config.WhipEnergyCost))
            {
                ShowResult("NO ENERGY");
                return;
            }
            float before = spin;
            spin = SpinRules.Whipped(spin, config.WhipBoost);
            ShowResult("WHIP");
            GameLog.Write(LogCategory.Timing, $"Spin whip at {before * 100f:0}% -> {spin * 100f:0}%", this);
        }
    }
}
