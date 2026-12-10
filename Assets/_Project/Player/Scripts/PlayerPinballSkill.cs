using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Pinball: wind up, aim, launch. Fly straight, bounce off walls and enemies (angle in = out), slowing,
    /// until too slow; then land with control. Each enemy bounce hits, harder when faster. Single-target bank shots.
    /// Shared wind-up: PlayerWindUpSkill. Numbers: PinballSkillConfig.
    /// Flipper (timed press near a bounce, FlipperTiming):
    ///   flipped    -> speed up, bend toward aim (Flip Aim Angle)   "FLIP"
    ///   too early  -> no flip on that bounce                       "EARLY"
    /// Wind-up line previews the bank shot (a guide; enemies move). Drawn by PinballSkillView.
    /// Movement: circle cast ahead each step (CastAhead); move to contact and reflect ourselves. Enemy bodies passed through.
    /// </summary>
    public class PlayerPinballSkill : PlayerWindUpSkill
    {
        [SerializeField] private PinballSkillConfig config;

        [Header("Next Bounce")]
        [Tooltip("Next-bounce look-ahead (s of flight); marker lead. Timing always looks at least Window Before ahead.")]
        [SerializeField, Min(0.05f)] private float bounceLookahead = 0.35f;

        // Max bounces per physics step (corners can need two).
        private const int MaxBouncesPerStep = 3;

        private Vector2 direction = Vector2.down;
        private float speed;
        private float launchSpeed;
        private float flightTime;
        private int bounces;
        private float lastKeep = 1f;  // share of speed the last bounce kept (a late flip undoes it)
        private Vector2 lastNormal;   // last bounce surface (late flips mustn't bend into it)
        private bool nextBounceKnown;
        private Vector2 nextBouncePoint;
        private float timeToNextBounce = float.MaxValue;
        private readonly FlipperTiming flipper = new FlipperTiming();
        private readonly Dictionary<Hurtbox, float> lastHitTime = new Dictionary<Hurtbox, float>();
        private readonly List<RaycastHit2D> castHits = new List<RaycastHit2D>();
        private readonly List<Vector2> previewPoints = new List<Vector2>();

        protected override WindUpSkillConfig Settings => config;
        public override PlayerState State => PlayerState.Pinballing;
        public override string SkillName => "Pinball";
        protected override string FallbackActionName => "Player/Skill3";
        public override int ReadoutLine => 3;
        public override float SpinRingAmount =>
            IsActive && launchSpeed > 0f ? Mathf.Clamp(speed / launchSpeed, 0.2f, 1.5f) : 0f; // spins slower as you slow
        protected override string ActiveStatus => $"flying {speed:0} tiles/s, {bounces} bounces";

        // ---------- For views (read-only) ----------

        public PinballSkillConfig Config => config;

        /// <summary>Wind-up bank-shot line: start, bounces, end. Rebuilt each frame.</summary>
        public IReadOnlyList<Vector2> PreviewPoints => previewPoints;

        /// <summary>Bounces so far this flight.</summary>
        public int Bounces => bounces;

        /// <summary>In flight: upcoming bounce within look-ahead, where and in how many seconds.</summary>
        public bool NextBounceKnown => nextBounceKnown;
        public Vector2 NextBouncePoint => nextBouncePoint;
        public float TimeToNextBounce => timeToNextBounce;

        /// <summary>Flip press queued / next bounce can't flip (too early).</summary>
        public bool FlipQueued => flipper.Queued;
        public bool FlipRuined => flipper.Ruined;

        /// <summary>Dodge / attack / skills per Cancels; default only right after a bounce.</summary>
        protected override bool CanActiveBeCancelledBy(PlayerState next)
        {
            bool allowed = next == PlayerState.Dodging ? config.DodgeCancelsFlight
                : next == PlayerState.Attacking ? config.AttackCancelsFlight
                : PlayerStateController.IsSkill(next) && config.SkillsCancelFlight;
            if (!allowed) return false;
            return !config.CancelOnlyAfterBounce ||
                   (bounces > 0 && flipper.SinceLastBounce(Time.time) <= config.WindowAfter);
        }

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        /// <summary>F1 overlay values in flight.</summary>
        protected override void AppendSkillDebug(System.Text.StringBuilder into)
        {
            into.Append("speed: ").Append(speed.ToString("0.0")).Append(" / launch ").Append(launchSpeed.ToString("0.0"))
                .Append("   stop below ").AppendLine(config.StopSpeed.ToString("0.0"));
            into.Append("bounces: ").Append(bounces).Append("   flight: ").Append(flightTime.ToString("0.00")).AppendLine("s");
            into.Append("next bounce in: ").AppendLine(nextBounceKnown ? $"{timeToNextBounce:0.00}s" : "-");
            into.Append("flip: ").AppendLine(flipper.Queued ? "queued" : flipper.Ruined ? "ruined (early)" : "waiting");
        }

        protected override void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this); // before base.Awake, which checks the config
            base.Awake();
        }

        // ---------- Wind-up and launch ----------

        protected override void UpdateWindUp() => BuildPreview(AimDirection);

        protected override void Launch()
        {
            launchSpeed = Mathf.Lerp(config.LaunchSpeedMin, config.LaunchSpeedMax, Charge);
            speed = launchSpeed;
            direction = AimDirection;
            flightTime = 0f;
            bounces = 0;
            lastKeep = 1f;
            lastHitTime.Clear();
            flipper.Begin(Time.time);
            SetInvulnerable(config.InvulnerableDuringFlight);
            movement.SetFacing(direction);
            body.linearVelocity = direction * speed;
            PredictNextBounce();
        }

        protected override void OnStopped()
        {
            nextBounceKnown = false;
        }

        // ---------- Flight (physics steps) ----------

        protected override void FixedUpdateActive(float dt)
        {
            flightTime += dt;
            speed -= config.Friction * dt;
            if (speed <= config.StopSpeed || flightTime >= config.MaxDuration ||
                (config.MaxBounces > 0 && bounces >= config.MaxBounces))
            {
                Land();
                return;
            }

            // Look ahead; bounce at the first contact (corners: two).
            float remaining = speed * dt;
            Vector2 start = FeetCenter;
            Vector2 position = start;
            for (int i = 0; i < MaxBouncesPerStep && remaining > 0f; i++)
            {
                if (!CastAhead(position, direction, remaining, out RaycastHit2D hit)) break;
                float travel = Mathf.Max(0f, hit.distance - Skin);
                position += direction * travel;
                remaining -= travel;
                Bounce(hit);
            }

            // Bounced: move to contact, continue in the new direction.
            if (position != start) body.position += position - start;
            body.linearVelocity = direction * speed;
            PredictNextBounce();
        }

        private void Bounce(RaycastHit2D hit)
        {
            bounces++;
            Hurtbox struck = hit.collider.GetComponentInParent<Hurtbox>();
            bool isTarget = IsTargetable(struck);
            float impactSpeed = speed;

            // Flipper hears every bounce (also times cancels); verdict counts only if on.
            FlipBounce flip = flipper.Bounce(Time.time);
            bool flipped = config.UseFlipper && flip == FlipBounce.Flipped;
            if (config.UseFlipper && flip == FlipBounce.Early) ShowResult("EARLY");

            lastKeep = isTarget ? config.EnemyBounceKeep : config.WallBounceKeep;
            lastNormal = hit.normal;
            Vector2 reflected = Vector2.Reflect(direction, hit.normal);
            if (flipped)
            {
                reflected = PinballRules.BendToward(reflected, LiveAim(), config.FlipAimAngle, hit.normal);
                ShowResult("FLIP");
            }
            speed = PinballRules.SpeedAfterBounce(speed, flipped, lastKeep, config.FlipSpeedBoost, config.MaxSpeed);
            GameLog.Write(LogCategory.Skills, $"Pinball bounce {bounces} off {(isTarget ? struck.name : hit.collider.name)}: " +
                $"speed {impactSpeed:0.0} -> {speed:0.0}{(flipped ? " (FLIPPED)" : flip == FlipBounce.Early ? " (early, no flip)" : "")}", this);
            direction = reflected.normalized;
            movement.SetFacing(direction);

            if (isTarget) DealHit(struck, -hit.normal, impactSpeed);
            else if (config.WallHitstop > 0f) HitStop.Request(config.WallHitstop);
        }

        private void DealHit(Hurtbox struck, Vector2 knockDirection, float impactSpeed)
        {
            float damage = Mathf.Lerp(config.DamageMin, config.DamageMax, Charge);
            if (config.SpeedScalesDamage && launchSpeed > 0.01f) damage *= impactSpeed / launchSpeed;

            var hit = new HitInfo
            {
                Damage = damage,
                KnockbackDirection = knockDirection, // straight away from us, like a billiard ball
                KnockbackSpeed = config.Knockback,
                AttackerTeam = OwnTeam,
                Source = gameObject,
                Origin = transform.position, // origin for guards (Shield blocks its front)
                BreaksGuard = config.BreaksGuard && Charge >= config.GuardBreakMinCharge,
                Type = config.DamageType,
                ApplyDamageOverTime = config.OnHitDamageOverTime,
                Tag = config.AttackTag,
            };

            lastHitTime[struck] = Time.time;
            if (struck.TryReceiveHit(hit) == HitOutcome.Hit) HitStop.RequestForHit(config.Hitstop, damage);
        }

        /// <summary>Too slow, out of time or bounces: return control, keeping some momentum.</summary>
        private void Land()
        {
            body.linearVelocity = direction * Mathf.Clamp(speed, 0f, config.ExitSpeed);
            EndSkill();
        }

        /// <summary>Next bounce point and time at current speed: flipper window and marker.</summary>
        private void PredictNextBounce()
        {
            float lookahead = speed * Mathf.Max(bounceLookahead, config.WindowBefore * 1.5f);
            RaycastHit2D hit = default;
            nextBounceKnown = speed > 0.01f && CastAhead(FeetCenter, direction, lookahead, out hit);
            if (nextBounceKnown)
            {
                timeToNextBounce = Mathf.Max(0f, hit.distance - Skin) / speed;
                nextBouncePoint = hit.point;
            }
            else
            {
                timeToNextBounce = float.MaxValue;
            }
        }

        /// <summary>
        /// First thing the feet circle would touch along `dir`: walls, bounceable enemies.
        /// Skips self, things we're leaving or stuck in, allies, dead, and the last-bounced enemy (Same Target Rehit Delay).
        /// </summary>
        private bool CastAhead(Vector2 origin, Vector2 dir, float distance, out RaycastHit2D best)
        {
            best = default;
            float bestDistance = float.MaxValue;
            int count = Physics2D.CircleCast(origin, BodyRadius, dir, SolidOnly, castHits, distance + Skin);
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D h = castHits[i];
                if (h.collider == null || h.rigidbody == body) continue;
                if (Vector2.Dot(dir, h.normal) >= 0f) continue;
                if (h.distance <= 0f && bodyCollider != null && bodyCollider.Distance(h.collider).isOverlapped) continue;
                Hurtbox hurtbox = h.collider.GetComponentInParent<Hurtbox>();
                if (hurtbox != null && !CanBounceOff(hurtbox)) continue;
                if (h.distance < bestDistance)
                {
                    best = h;
                    bestDistance = h.distance;
                }
            }
            return bestDistance < float.MaxValue;
        }

        private bool CanBounceOff(Hurtbox hurtbox) =>
            IsTargetable(hurtbox) &&
            (!lastHitTime.TryGetValue(hurtbox, out float last) || Time.time - last >= config.SameTargetRehitDelay);

        // ---------- Flipper ----------

        protected override void UpdateActive(bool pressed)
        {
            if (!pressed || !config.UseFlipper) return;

            switch (flipper.Press(Time.time, timeToNextBounce, config.WindowBefore, config.WindowAfter, config.EarlyPressFails))
            {
                case FlipPress.LateFlip:
                    // Flip: undo the slow-down, add boost, bend toward aim.
                    float beforeBounce = speed / Mathf.Max(lastKeep, 0.01f);
                    speed = PinballRules.SpeedAfterBounce(beforeBounce, true, lastKeep, config.FlipSpeedBoost, config.MaxSpeed);
                    direction = PinballRules.BendToward(direction, LiveAim(), config.FlipAimAngle, lastNormal).normalized;
                    body.linearVelocity = direction * speed;
                    movement.SetFacing(direction);
                    ShowResult("FLIP");
                    GameLog.Write(LogCategory.Timing, $"Pinball late flip {flipper.SinceLastBounce(Time.time) * 1000f:0}ms after bounce -> speed {speed:0.0}", this);
                    break;
                case FlipPress.Early:
                    ShowResult("EARLY");
                    break;
            }
        }

        // ---------- Preview ----------

        /// <summary>Bank-shot preview from you along the aim.</summary>
        private void BuildPreview(Vector2 aim)
        {
            previewPoints.Clear();
            Vector2 position = FeetCenter;
            Vector2 dir = aim;
            float left = config.PreviewLength;
            previewPoints.Add(position);

            // Preview Bounces reflections, then one last stretch.
            for (int i = 0; i <= config.PreviewBounces && left > 0f; i++)
            {
                if (!CastAhead(position, dir, left, out RaycastHit2D hit))
                {
                    previewPoints.Add(position + dir * left);
                    break;
                }
                float travel = Mathf.Max(0f, hit.distance - Skin);
                position += dir * travel;
                left -= travel;
                previewPoints.Add(position);
                dir = Vector2.Reflect(dir, hit.normal);
            }
        }
    }
}
