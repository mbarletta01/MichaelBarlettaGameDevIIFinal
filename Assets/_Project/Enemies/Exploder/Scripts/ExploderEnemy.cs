using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>
    /// WakeUp -> Chase -> fuse -> boom. Rules: ExploderConfig.
    /// Fuse ticks in Update: must burn while stunned / flying (Think is paused then).
    /// Every ending is a death, and the death spawns the Blast:
    ///   fuse runs out     -> blast now, then die
    ///   killed by damage  -> blast after Death Delay (or sooner if fused)
    /// IDetonatable: any Blast sets it off.
    /// </summary>
    public class ExploderEnemy : EnemyBase, IDetonatable
    {
        [SerializeField] private ExploderConfig config;

        private enum Phase { WakeUp, Chase }

        private Phase phase = Phase.WakeUp;
        private float phaseTime;

        // Fuse state. fuseTotal is for the view's countdown only.
        private bool armed;
        private float fuseRemaining;
        private float fuseTotal;
        private bool armedByHit;
        private float lastHitTime = -999f;
        private bool blastSpawned; // set before self-kill: no second blast

        private Hurtbox hurtbox;
        private readonly List<Hurtbox> nearby = new List<Hurtbox>();

        protected override EnemyConfigBase BaseConfig => config;

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        protected override void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            base.Awake();
            hurtbox = GetComponent<Hurtbox>();
            if (config != null && config.Blast == null)
                Debug.LogError($"{name}: its ExploderConfig has no Blast config assigned — it won't explode.", this);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Health.Died += OnDiedDetonate;
            if (hurtbox != null) hurtbox.Hit += OnHitArm;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Health.Died -= OnDiedDetonate;
            if (hurtbox != null) hurtbox.Hit -= OnHitArm;
        }

        // ---------- Behaviour (only while able to act) ----------

        protected override void Think(float dt)
        {
            phaseTime += dt;
            bool hasTarget = TryGetTargetPoint(out Vector2 targetPoint);
            Vector2 toTarget = targetPoint - BodyCenter;

            // Fused: keep creeping (or stand if multiplier 0).
            if (armed)
            {
                DebugState = armedByHit ? "Launched!" : "Fuse!";
                if (!hasTarget) { StopMoving(dt); return; }
                TurnToward(toTarget, dt);
                MoveToward(targetPoint, config.FuseMoveSpeedMultiplier, dt, stopDistance: 0.1f);
                return;
            }

            switch (phase)
            {
                case Phase.WakeUp:
                    DebugState = "...";
                    StopMoving(dt);
                    if (phaseTime >= config.WakeUpDelay) { phase = Phase.Chase; phaseTime = 0f; }
                    break;

                case Phase.Chase:
                    if (!hasTarget) { DebugState = "Chase"; StopMoving(dt); break; }
                    // Its attack is running at you: needs a turn, held until it dies.
                    if (TryTakeAttackTurn())
                    {
                        DebugState = "Chase";
                        TurnToward(toTarget, dt);
                        MoveToward(targetPoint, 1f, dt, stopDistance: 0.1f);
                    }
                    else
                    {
                        DebugState = "Wait";
                        WaitForTurn(targetPoint, dt);
                    }
                    // Proximity is reactive, turn or not.
                    if (toTarget.magnitude <= config.ProximityRange) Arm(config.ProximityFuse, byHit: false);
                    break;
            }
        }

        // Stun / respawn: the fuse deliberately keeps burning.
        protected override void OnInterrupted() { }

        // ---------- Fuse (ticks even while stunned / flying) ----------

        private void Update()
        {
            if (IsDead || config == null || !armed) return;

            fuseRemaining -= Time.deltaTime;
            if (armedByHit && config.ContactDetonation && Time.time - lastHitTime >= config.ContactGrace && TouchingAnotherEnemy())
                fuseRemaining = 0f;

            if (fuseRemaining <= 0f) ExplodeNow();
        }

        /// <summary>Start or shorten the fuse. Never longer.</summary>
        private void Arm(float fuse, bool byHit)
        {
            if (!armed || fuse < fuseRemaining)
            {
                fuseRemaining = fuse;
                fuseTotal = Mathf.Max(fuse, 0.01f);
            }
            armed = true;
            SetAttacking(true); // fuse burning: blink frames
            if (byHit)
            {
                armedByHit = true;
                lastHitTime = Time.time;
            }
        }

        /// <summary>IDetonatable: set off by a blast.</summary>
        public void Detonate(float delay)
        {
            if (IsDead || config == null) return;
            Arm(delay, byHit: false);
        }

        private void OnHitArm(HitInfo hit)
        {
            if (IsDead || config == null) return; // lethal hits are handled by the death path
            Arm(config.HitFuse, byHit: true);
        }

        private bool TouchingAnotherEnemy()
        {
            HitScan.Circle(BodyCenter, config.ContactRadius, nearby);
            foreach (Hurtbox other in nearby)
            {
                if (other == hurtbox || other.Team != Team.Enemy) continue;
                if (other.Health != null && other.Health.IsDead) continue;
                return true;
            }
            return false;
        }

        // ---------- Exploding ----------

        private void ExplodeNow()
        {
            blastSpawned = true;
            Blast.Spawn(BodyCenter, config.Blast, gameObject);
            // Die through Health so death watchers behave as usual.
            Health.ApplyDamage(new HitInfo
            {
                Damage = Health.Current + 1f, Source = gameObject, AttackerTeam = Team.Enemy,
                IgnoresDefenses = true, // armor must never let it survive its own explosion
            });
        }

        private void OnDiedDetonate()
        {
            if (!blastSpawned && config != null)
            {
                // Killed: explode where it died; keep the sooner fuse.
                float delay = armed ? Mathf.Min(Mathf.Max(fuseRemaining, 0f), config.DeathDelay) : config.DeathDelay;
                Blast.Spawn(BodyCenter, config.Blast, gameObject, delay);
            }

            // Reset for a gym respawn.
            blastSpawned = false;
            armed = false;
            SetAttacking(false);
            armedByHit = false;
            phase = Phase.WakeUp;
            phaseTime = 0f;
        }

        // ---------- For ExploderView ----------

        /// <summary>Fuse burning: about to blow.</summary>
        public bool IsFuseBurning => armed && !IsDead && !blastSpawned;
        /// <summary>0 when lit, 1 at the blast.</summary>
        public float FuseProgress => fuseTotal > 0f ? 1f - Mathf.Clamp01(fuseRemaining / fuseTotal) : 0f;
        public float FuseRemaining => Mathf.Max(0f, fuseRemaining);
        /// <summary>Blink period now (s): shorter near the end. From ExploderConfig.</summary>
        public float FuseBlinkPeriod => config != null ? config.BlinkPeriodAt(FuseProgress) : 0.2f;
        public float BlastRadius => config != null && config.Blast != null ? config.Blast.Radius : 0f;
    }
}
