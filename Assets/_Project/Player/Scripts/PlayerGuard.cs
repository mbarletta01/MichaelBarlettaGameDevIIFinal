using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Player
{
    /// <summary>
    /// Hold-to-guard with a perfect window. IHitInterceptor: sees every hit before damage.
    ///   - not guarding, unblockable, or from behind  -> Hit
    ///   - raised within PerfectWindow                -> PerfectBlocked (no damage, attacker stunned)
    ///   - otherwise                                  -> Blocked (chip, less knockback)
    /// Perfect window only on a real press, not re-raise after a dodge or mashing (Perfect Rearm Time).
    /// Drawn by GuardView.
    /// </summary>
    [RequireComponent(typeof(PlayerStateController), typeof(PlayerMovement))]
    public class PlayerGuard : MonoBehaviour, IHitInterceptor, IPlayerAction
    {
        [SerializeField] private PlayerGuardConfig config;

        [Tooltip("Button action (held). Empty = 'Player/Guard'.")]
        [SerializeField] private InputActionReference guardAction;

        private PlayerStateController state;
        private PlayerMovement movement;
        private Energy energy; // optional: perfect guards refill it
        private InputAction guard;

        private bool isGuarding;
        private float guardRaisedTime;   // Time.time when guard came up
        private bool perfectEligible;    // this raise came from a fresh press (and passed anti-mash)
        private float lastReleaseTime = -100f;
        private float bufferRemaining;

        // ---------- For views (read-only) ----------

        /// <summary>A hit was blocked normally (chip damage).</summary>
        public event System.Action Blocked;
        /// <summary>Perfect guard (no damage, attacker stunned).</summary>
        public event System.Action PerfectGuarded;
        public PlayerGuardConfig Config => config;
        /// <summary>Center of the guard arc.</summary>
        public Vector2 GuardDirection => movement.Facing;

        public bool IsGuarding => isGuarding;
        public PlayerState State => PlayerState.Guarding;
        public bool IsRunning => isGuarding;
        /// <summary>Dodge always cancels; skills only with Skills Cancel Guard.</summary>
        public bool CanBeCancelledBy(PlayerState next) =>
            next == PlayerState.Dodging || (PlayerStateController.IsSkill(next) && config != null && config.SkillsCancelGuard);
        public bool InPerfectWindow =>
            isGuarding && perfectEligible && config != null && Time.time - guardRaisedTime <= config.PerfectWindow;

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            state = GetComponent<PlayerStateController>();
            movement = GetComponent<PlayerMovement>();
            energy = GetComponent<Energy>();

            guard = PlayerControls.Find(this, guardAction, "Player/Guard");
            if (guard == null)
                Debug.LogError($"{nameof(PlayerGuard)}: no Guard action found. Assign one in the Inspector.", this);
            if (config == null)
                Debug.LogError($"{nameof(PlayerGuard)}: no {nameof(PlayerGuardConfig)} assigned.", this);
        }

        private void OnEnable()
        {
            guard?.Enable();
            state.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            state.StateChanged -= OnStateChanged;
            if (isGuarding) Lower();
        }

        private void Update()
        {
            if (guard == null || config == null) return;
            if (state.Current == PlayerState.Interacting) { bufferRemaining = 0f; return; }

            bool pressed = guard.WasPressedThisFrame();
            if (pressed) bufferRemaining = config.InputBuffer;
            else bufferRemaining -= Time.deltaTime;

            bool held = guard.IsPressed();

            // This-frame press is always fresh, even with buffer 0.
            if (!isGuarding && held && state.CanStart(PlayerState.Guarding))
                Raise(freshPress: pressed || bufferRemaining > 0f);
            else if (isGuarding && !held)
                Lower();
        }

        private void Raise(bool freshPress)
        {
            bufferRemaining = 0f;
            isGuarding = true;
            guardRaisedTime = Time.time;
            perfectEligible = freshPress && Time.time - lastReleaseTime >= config.PerfectRearmTime;

            movement.FaceInputDirection(); // raise the shield toward the held direction
            state.Enter(PlayerState.Guarding);
            state.MoveSpeedMultiplier = config.MoveSpeedMultiplier;
            state.FacingLocked = config.LockFacing;
        }

        private void Lower()
        {
            isGuarding = false;
            lastReleaseTime = Time.time;
            state.Exit(PlayerState.Guarding);
        }

        /// <summary>Dodge or hitstun took over: drop guard, not a mash release.</summary>
        private void OnStateChanged(PlayerState previous, PlayerState next)
        {
            if (previous == PlayerState.Guarding && next != PlayerState.Guarding && isGuarding)
                isGuarding = false;
        }

        /// <summary>Called by the Hurtbox for every hit; may edit it via `ref`.</summary>
        public HitOutcome Intercept(ref HitInfo hit)
        {
            if (!isGuarding || config == null) return HitOutcome.Hit;
            if (hit.Unblockable) return HitOutcome.Hit;
            if (!IsInsideArc(hit)) return HitOutcome.Hit;

            if (InPerfectWindow)
            {
                hit.Damage = 0f;
                hit.KnockbackSpeed = 0f;
                HitStop.Request(config.PerfectHitstop);
                SafeEvent.Raise(PerfectGuarded, this);
                if (energy != null) energy.Gain(config.EnergyOnPerfectGuard); // defense pays for skills

                // Stun the attacker (unless NotParryable).
                if (!hit.NotParryable && hit.Source != null && hit.Source.TryGetComponent(out KnockbackReceiver attacker))
                    attacker.Stun(config.AttackerStunOnPerfect, ignoreImmunity: true); // earned by timing: always lands

                return HitOutcome.PerfectBlocked;
            }

            hit.Damage *= config.ChipDamageFraction;
            hit.KnockbackSpeed *= config.BlockKnockbackFraction;
            HitStop.Request(config.BlockHitstop);
            SafeEvent.Raise(Blocked, this);
            return HitOutcome.Blocked;
        }

        private bool IsInsideArc(in HitInfo hit)
        {
            if (config.GuardArc >= 360f) return true;

            // Hit direction: Origin, else reversed knockback.
            Vector2 incoming = hit.Origin != Vector2.zero
                ? hit.Origin - (Vector2)transform.position
                : -hit.KnockbackDirection;
            if (incoming.sqrMagnitude < 0.0001f) return true; // standing on top of each other: give the player the benefit

            // Facing vs hit angle; half the arc each side.
            return Vector2.Angle(movement.Facing, incoming) <= config.GuardArc * 0.5f;
        }
    }
}
