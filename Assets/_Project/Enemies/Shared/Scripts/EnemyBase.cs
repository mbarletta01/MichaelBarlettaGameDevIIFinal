using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.World;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>
    /// Shared plumbing for every enemy and the boss. Subclasses implement:
    ///   Think(dt)        behaviour, each physics step while able to act
    ///   OnInterrupted()  drop the current attack (stun, respawn)
    ///   BaseConfig       config asset
    /// Handles: target, accelerated movement, limited turning, stun pause, death / respawn, debug label.
    /// Pacing:
    ///   - reaction beat ("!", Notice Delay) before Think runs
    ///   - attack turns: TryTakeAttackTurn / ReleaseAttackTurn
    ///   - WaitForTurn / Circle while waiting
    ///   - RandomizedCooldown so groups desync
    /// Most enemies are a phase enum + timer + switch in Think.
    /// </summary>
    // Hittable essentials. Collider2D still added by hand.
    [RequireComponent(typeof(Rigidbody2D), typeof(Health), typeof(KnockbackReceiver))]
    [RequireComponent(typeof(Hurtbox), typeof(HitFlash))]
    public abstract partial class EnemyBase : MonoBehaviour, IFacing, IGuiDrawer
    {
        // Every living enemy (read-only), e.g. for Shield protection.
        private static readonly List<EnemyBase> ActiveEnemies = new List<EnemyBase>();
        public static IReadOnlyList<EnemyBase> Active => ActiveEnemies;

        /// <summary>In a fight: some enemy has noticed the player. World objects stop auto-targeting / interaction. Direct hits still work.</summary>
        public static bool AnyHasNoticedTarget
        {
            get
            {
                foreach (EnemyBase enemy in ActiveEnemies)
                    if (enemy != null && enemy.HasNoticedTarget) return true;
                return false;
            }
        }

        /// <summary>Any enemy defeated, with its config. Quests count kills from this.</summary>
        public static event System.Action<EnemyConfigBase> AnyDefeated;

        [Tooltip("Empty = auto-target the player.")]
        [SerializeField] private Transform target;

        [Tooltip("Body center height for a 1-tile body (scaled).")]
        [SerializeField] private float bodyCenterHeight = 0.5f;

        [Tooltip("Shield enemies prioritise protecting this one.")]
        [SerializeField] private bool wantsProtection;

        [Tooltip("Player dodge passes through this body.")]
        [SerializeField] private bool canBeDodgedThrough = true;

        [Header("Placeholder Visual")]
        [Tooltip("Optional facing marker sprite.")]
        [SerializeField] private SpriteRenderer facingMarker;

        [Tooltip("Fight-wide pacing rules. Auto-found if empty.")]
        [SerializeField] private EncounterPacingConfig pacing;

        [Header("Gym / Debug")]
        [Tooltip("Respawn delay (s). Negative = stay dead.")]
        [SerializeField] private float respawnDelay = -1f;
        [SerializeField] private bool showDebugLabel = true;

        protected Rigidbody2D Body { get; private set; }
        protected Health Health { get; private set; }
        protected KnockbackReceiver Knockback { get; private set; }
        private SurfaceContact surface; // optional: sticky floors etc.

        public Vector2 Facing { get; protected set; } = Vector2.down;
        public bool IsDead => Health != null && Health.IsDead;
        /// <summary>Respawns (gym enemies). Room enemies stay dead.</summary>
        public bool RespawnsAfterDeath => respawnDelay >= 0f;
        /// <summary>Noticed the player and hasn't forgotten.</summary>
        public bool HasNoticedTarget => noticed && !IsDead && isActiveAndEnabled;

        /// <summary>Winding up or swinging. Views play the Attack clip. Set by subclasses (SetAttacking).</summary>
        public bool IsAttacking { get; private set; }
        public bool IsStunned => Knockback != null && Knockback.IsStunned;

        /// <summary>Held: no think, move or attack (knockback still plays).</summary>
        public bool IsHeld => holders.Count > 0;

        /// <summary>Hold still until `by` releases (ricochet pin). Cuts the current attack. Multiple holders allowed.</summary>
        public void Hold(object by) => holders.Add(by);
        public void Release(object by) => holders.Remove(by);
        public bool WantsProtection => wantsProtection;
        /// <summary>Virtual: the boss always stays solid.</summary>
        public virtual bool CanBeDodgedThrough => canBeDodgedThrough;
        public Vector2 BodyCenter => BodyScale.PointAboveFeet(transform, bodyCenterHeight);

        /// <summary>Debug label text; current phase.</summary>
        protected string DebugState { get; set; } = "";
        /// <summary>Current phase, for debug text in views.</summary>
        public string StateName => DebugState;
        public Health HealthComponent => Health;

        protected abstract EnemyConfigBase BaseConfig { get; }

        private bool wasInterrupted;
        private readonly HashSet<object> holders = new HashSet<object>(); // who is holding it in place (see Hold)
        private bool wasHeld;
        private Vector3 spawnPosition;
        private float respawnAt = -1f;

        // Reaction beat (see EnemyConfigBase.NoticeDelay).
        private bool noticed;
        private float noticeTime;
        private float lastSawTargetAt = -999f;

        // Attack turn (see AttackTurns / EncounterPacingConfig).
        private bool holdsTurn;
        private float turnTakenAt;
        private float turnRestUntil;
        private GameObject shotInFlight; // turn kept until it's gone (Shots Hold The Turn)
        private bool waitingOnShot;
        private bool holdingFire;        // last turn ask refused: target mid-ricochet (Hold Fire)

        // Waiting / circling.
        private float strafeDirection = 1f; // +1 / -1 = circling direction, 0 = standing and watching
        private float strafeSwitchAt;

        private static EncounterPacingConfig fallbackPacing; // defaults, used if no asset is assigned or found
        private EncounterPacingConfig Pacing
        {
            get
            {
                if (pacing != null) return pacing;
                if (fallbackPacing == null) fallbackPacing = ScriptableObject.CreateInstance<EncounterPacingConfig>();
                return fallbackPacing;
            }
        }

        // Subclasses override and must call base.Awake().
        protected virtual void Awake()
        {
            ConfigAutoAssign.Fill(ref pacing, this);
            Body = GetComponent<Rigidbody2D>();
            Health = GetComponent<Health>();
            Knockback = GetComponent<KnockbackReceiver>();
            surface = GetComponent<SurfaceContact>();
            // Character convention, enforced.
            Body.gravityScale = 0f;
            Body.freezeRotation = true;
            spawnPosition = transform.position;
            if (BaseConfig == null) Debug.LogError($"{name}: {GetType().Name} has no config assigned.", this);
        }

        protected virtual void OnEnable()
        {
            ImmediateGui.Add(this);
            if (!ActiveEnemies.Contains(this)) ActiveEnemies.Add(this);
            Health.Died += OnDied;
        }

        protected virtual void OnDisable()
        {
            ImmediateGui.Remove(this);
            ActiveEnemies.Remove(this);
            Health.Died -= OnDied;
            ReleaseAttackTurn();
        }

        private void FixedUpdate()
        {
            if (respawnAt >= 0f)
            {
                if (Time.time >= respawnAt) Revive();
                return;
            }
            if (IsDead || BaseConfig == null) return;

            float dt = Time.fixedDeltaTime;

            // Turn held too long is returned.
            if (holdsTurn && Time.time - turnTakenAt > Pacing.TurnTimeout) ReleaseAttackTurn();

            // Shot landed / expired: free the turn it was keeping.
            if (waitingOnShot && shotInFlight == null)
            {
                waitingOnShot = false;
                if (holdsTurn) GameLog.Write(LogCategory.State, $"{name}: shot over, attack turn freed", this);
                ReleaseAttackTurn();
            }
            if (holdingFire && !TargetAsksHoldFire()) holdingFire = false; // so the next hold logs again

            // Stunned / shoved: don't act; cancel once.
            if (Knockback.IsStunned || Knockback.IsKnockedBack)
            {
                noticed = true; // got hit: it definitely knows you're there
                if (Knockback.IsStunned && !wasInterrupted)
                {
                    wasInterrupted = true;
                    ReleaseAttackTurn(); // its attack is over; let someone else have the turn
                    OnInterrupted();
                }
                if (Knockback.IsStunned) DebugState = "Stunned";
                return;
            }
            wasInterrupted = false;

            // Held (ricochet pin): stop, drop the attack once.
            if (IsHeld)
            {
                noticed = true;
                if (!wasHeld)
                {
                    wasHeld = true;
                    ReleaseAttackTurn();
                    OnInterrupted();
                }
                StopMoving(dt);
                DebugState = "Held";
                return;
            }
            wasHeld = false;

            if (!UpdateNotice(dt)) { UpdateFacingMarker(); return; }

            Think(dt);
            UpdateFacingMarker();
        }

        /// <summary>Reaction beat: false while reacting (stop, face, "!"). Forgets after losing the player (Encounter Pacing).</summary>
        private bool UpdateNotice(float dt)
        {
            bool sees = TryGetTargetPoint(out Vector2 targetPoint);
            if (sees) lastSawTargetAt = Time.time;
            else if (noticed && Time.time - lastSawTargetAt > Pacing.ForgetTargetAfter) { noticed = false; noticeTime = 0f; }

            if (noticed || !sees) return true; // nothing to react to: Think handles idling
            if (BaseConfig.NoticeDelay <= 0f) { noticed = true; return true; }

            noticeTime += dt;
            DebugState = "!";
            StopMoving(dt);
            TurnToward(targetPoint - BodyCenter, dt);
            if (noticeTime >= BaseConfig.NoticeDelay) noticed = true;
            return false;
        }

        private bool IsReacting => !noticed && noticeTime > 0f;

        /// <summary>Behaviour, each physics step while able to act.</summary>
        protected abstract void Think(float dt);

        /// <summary>Stun started. Abandon the current attack.</summary>
        protected abstract void OnInterrupted();

        // ---------- Helpers for subclasses ----------

        protected Transform Target
        {
            get
            {
                if (target != null) return target;
                // Co-op: go after the closest player still standing.
                CombatTarget nearest = CombatTarget.Nearest(transform.position);
                return nearest != null ? nearest.transform : null;
            }
        }

        /// <summary>Target body center. False if out of range: Detection Range, or Chase Range once noticed.</summary>
        protected bool TryGetTargetPoint(out Vector2 point)
        {
            Transform t = Target;
            point = t != null ? BodyScale.PointAboveFeet(t, 0.5f) : Vector2.zero; // middle of the TARGET's body
            float range = noticed ? BaseConfig.ChaseRange : BaseConfig.DetectionRange; // a charge can carry it past Detection Range
            return t != null && Vector2.Distance(point, BodyCenter) <= range;
        }

        /// <summary>Accelerate toward a velocity (tiles/sec).</summary>
        protected void MoveVelocity(Vector2 desiredVelocity, float dt)
        {
            SurfaceGrip grip = SurfaceContact.GripOf(surface); // sticky: slower; low grip: slow to start and stop
            Body.linearVelocity = Vector2.MoveTowards(Body.linearVelocity, desiredVelocity * grip.EnemySpeed,
                BaseConfig.Acceleration * grip.Enemy * dt);
        }

        /// <summary>Walk toward a point; around walls if one is in the way (EnemyBase.Navigation).</summary>
        protected void MoveToward(Vector2 point, float speedMultiplier, float dt, float stopDistance = 0.05f)
        {
            if (Vector2.Distance(point, BodyCenter) <= stopDistance) { StopMoving(dt); return; }
            Vector2 delta = NextStepToward(point) - BodyCenter;
            Vector2 desired = delta.sqrMagnitude > 0.0001f ? delta.normalized * (BaseConfig.MoveSpeed * speedMultiplier) : Vector2.zero;
            MoveVelocity(desired, dt);
        }

        protected void StopMoving(float dt) => MoveVelocity(Vector2.zero, dt);

        /// <summary>Attack pose on / off, for the art.</summary>
        protected void SetAttacking(bool attacking) => IsAttacking = attacking;

        /// <summary>Turn Facing toward a direction at TurnSpeed (or override), deg/s.</summary>
        protected void TurnToward(Vector2 direction, float dt, float turnSpeedOverride = -1f)
        {
            if (direction.sqrMagnitude < 0.0001f) return;
            float speed = turnSpeedOverride >= 0f ? turnSpeedOverride : BaseConfig.TurnSpeed;
            float current = Mathf.Atan2(Facing.y, Facing.x) * Mathf.Rad2Deg;
            float wanted = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            float next = Mathf.MoveTowardsAngle(current, wanted, speed * dt) * Mathf.Deg2Rad;
            Facing = new Vector2(Mathf.Cos(next), Mathf.Sin(next));
        }

        protected void FaceInstantly(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0.0001f) Facing = direction.normalized;
        }

        // ---------- Pacing helpers ----------

        /// <summary>
        /// Ask for an attack turn; true = go. Stays true while held; always true if turns are off.
        /// Release with ReleaseAttackTurn (stun / death / disable release automatically).
        /// </summary>
        protected bool TryTakeAttackTurn()
        {
            if (holdsTurn) return true; // attack already under way: finishes
            if (TargetAsksHoldFire())
            {
                if (!holdingFire) GameLog.Write(LogCategory.State, $"{name} holds fire: target mid-ricochet", this);
                holdingFire = true;
                return false;
            }
            holdingFire = false;
            if (!BaseConfig.UsesAttackTurns) return true;
            if (Time.time < turnRestUntil) return false;
            if (!AttackTurns.TryTake(this, Pacing.MaxAttackers)) return false;
            holdsTurn = true;
            turnTakenAt = Time.time;
            return true;
        }

        protected void ReleaseAttackTurn()
        {
            if (!holdsTurn) return;
            holdsTurn = false;
            AttackTurns.Release(this);
            turnRestUntil = Time.time + Pacing.TurnRest;
        }

        /// <summary>Thrown / fired: keep the turn until `shot` is destroyed (Shots Hold The Turn), else free it now.</summary>
        protected void ReleaseAttackTurnWhenGone(GameObject shot)
        {
            if (shot == null || !Pacing.ShotsHoldTheTurn)
            {
                ReleaseAttackTurn();
                return;
            }
            shotInFlight = shot;
            waitingOnShot = true;
        }

        /// <summary>Own shot still flying. Throwers wait for it before the next attack.</summary>
        protected bool ShotInFlight => shotInFlight != null;

        /// <summary>Hold Fire: target is mid-ricochet (or just out of one).</summary>
        private bool TargetAsksHoldFire()
        {
            if (!Pacing.HoldFireDuringChain) return false;
            Transform t = Target;
            return t != null && HoldFire.IsAsked(t, Pacing.HoldFireGrace);
        }

        /// <summary>Cooldown with ±Cooldown Randomness.</summary>
        protected float RandomizedCooldown(float seconds)
        {
            float r = BaseConfig.CooldownRandomness;
            return seconds * (1f + Random.Range(-r, r));
        }

        /// <summary>Hang back at Wait Distance and circle.</summary>
        protected void WaitForTurn(Vector2 targetPoint, float dt) => Circle(targetPoint, BaseConfig.WaitDistance, dt);

        /// <summary>Drift to a ring at `holdDistance` while circling or watching, facing the target.</summary>
        protected void Circle(Vector2 targetPoint, float holdDistance, float dt)
        {
            Vector2 fromTarget = BodyCenter - targetPoint;
            float distance = fromTarget.magnitude;
            Vector2 outward = distance > 0.001f ? fromTarget / distance : Vector2.up;

            if (Time.time >= strafeSwitchAt)
            {
                strafeDirection = Random.value < BaseConfig.StrafePauseChance ? 0f : (Random.value < 0.5f ? -1f : 1f);
                Vector2 interval = BaseConfig.StrafeSwitchInterval;
                strafeSwitchAt = Time.time + Random.Range(Mathf.Min(interval.x, interval.y), Mathf.Max(interval.x, interval.y));
            }

            // Ramp over one tile: no jitter across the ring.
            float radial = Mathf.Clamp(holdDistance - distance, -1f, 1f);
            Vector2 tangent = new Vector2(-outward.y, outward.x) * strafeDirection;
            Vector2 velocity = outward * (radial * BaseConfig.MoveSpeed)
                               + tangent * (BaseConfig.MoveSpeed * BaseConfig.WaitStrafeSpeedMultiplier);
            MoveVelocity(Vector2.ClampMagnitude(velocity, BaseConfig.MoveSpeed), dt);
            TurnToward(-fromTarget, dt);
        }

        /// <summary>Ranged spacing: back off inside `fleeRange`, walk in beyond `maxRange`, else circle. Returns the state name.</summary>
        protected string KeepAtRange(Vector2 targetPoint, float fleeRange, float maxRange, float fleeSpeedMultiplier, float dt)
        {
            Vector2 toTarget = targetPoint - BodyCenter;
            float distance = toTarget.magnitude;
            TurnToward(toTarget, dt);
            if (distance < fleeRange)
            {
                MoveVelocity(-toTarget.normalized * (BaseConfig.MoveSpeed * fleeSpeedMultiplier), dt);
                return "Flee";
            }
            if (distance > maxRange)
            {
                MoveToward(targetPoint, 1f, dt);
                return "Approach";
            }
            Circle(targetPoint, distance, dt); // in range: circle instead of freezing
            return "Hold";
        }

        // ---------- Death / respawn ----------

        private void OnDied()
        {
            ReleaseAttackTurn();
            noticed = false;
            noticeTime = 0f;
            OnInterrupted();
            IsAttacking = false;
            Body.linearVelocity = Vector2.zero;
            SetPresent(false);
            respawnAt = respawnDelay >= 0f ? Time.time + respawnDelay : -1f;

            if (BaseConfig != null) SafeEvent.Raise(AnyDefeated, BaseConfig, this);
        }

        /// <summary>Full health at spawn, ready to act. Used by respawn and ArenaDirector. Safe on a living enemy.</summary>
        public void Revive()
        {
            respawnAt = -1f;
            transform.position = spawnPosition;
            Body.position = spawnPosition;
            Health.RestoreFull();
            Knockback.Clear();
            if (TryGetComponent(out DamageOverTimeReceiver dot)) dot.ClearAll();
            Facing = Vector2.down;
            IsAttacking = false;
            wasInterrupted = false;
            noticed = false;
            noticeTime = 0f;
            SetPresent(true);
        }

        /// <summary>Hide / show and toggle physics without deactivating (respawn timer keeps running).</summary>
        private void SetPresent(bool present)
        {
            Body.simulated = present;
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.enabled = present;
            if (present) OnInterrupted(); // re-hide telegraphs re-enabled above
            if (!present) ActiveEnemies.Remove(this);
            else if (!ActiveEnemies.Contains(this)) ActiveEnemies.Add(this);
        }

        // ---------- Visual / debug ----------

        private void UpdateFacingMarker()
        {
            if (facingMarker == null) return;
            float size = BodyScale.Size(transform);
            Vector2 p = BodyCenter + Facing * (0.6f * size);
            float marker = 0.2f * size;
            facingMarker.transform.position = new Vector3(p.x, p.y - marker * 0.5f, 0f); // marker pivot is bottom-center
            BodyScale.SetWorldSize(facingMarker.transform, new Vector2(marker, marker));
        }

        private static readonly Unity.Profiling.ProfilerMarker OnGuiMarker = new Unity.Profiling.ProfilerMarker("Garlic.EnemyBase.OnGUI");

        public virtual void DrawGui()
        {
            using var _ = OnGuiMarker.Auto(); // cost shows in the Profiler and FrameCostProbe
            if (IsDead) return;
            // HP / state label is debug text (F2). The "!" is a telegraph; shown when the label isn't.
            bool label = showDebugLabel && DebugGUI.ShowDebugText;
            if (IsReacting && !label)
                DebugGUI.WorldLabel(transform.position + Vector3.up * (BodyScale.Size(transform) + 0.4f), "!");
            if (!label) return;
            DebugGUI.WorldLabel(transform.position + Vector3.up * (BodyScale.Size(transform) + 0.5f),
                $"{Health.Current:0}/{Health.Max:0}\n{DebugState}{(IsDetouring ? " (detour)" : "")}" +
                $"{(holdingFire ? " (holding fire)" : "")}{(ShotInFlight ? " (shot out)" : "")}");
        }
    }
}
