using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Player
{
    /// <summary>
    /// Directional dash with i-frames.
    /// Moving (i-frames inside) -> Recovering (locked) -> Idle, then cooldown.
    /// Direction: held input, else Facing. Owns velocity while dodging.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerStateController), typeof(PlayerMovement))]
    public class PlayerDodge : MonoBehaviour
    {
        [SerializeField] private PlayerDodgeConfig config;

        [Tooltip("Button action. Empty = 'Player/Dodge'.")]
        [SerializeField] private InputActionReference dodgeAction;

        [Header("Debug")]
        [Tooltip("Tint while invulnerable, for tuning.")]
        [SerializeField] private bool showIFrameTint = true;
        [SerializeField] private Color iFrameTint = new Color(0.4f, 0.9f, 1f, 0.6f);
        [Tooltip("Optional. Found on this object or children if left empty.")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        private enum Phase { Idle, Moving, Recovering }

        private Rigidbody2D body;
        private PlayerStateController state;
        private PlayerMovement movement;
        private InputAction dodge;

        private Phase phase = Phase.Idle;
        private float phaseTime;        // seconds since the current phase began
        private float cooldownRemaining;
        private float bufferRemaining;  // > 0 means a dodge press is waiting to be used
        private Vector2 direction;
        private float speedScale;       // curve value -> tiles/s, so total == config.Distance
        private bool invulnerable;

        // Resting colour captured once in Awake; reading later could catch a hit flash.
        private HitFlash hitFlash;      // optional: its red flash takes priority over the i-frame tint
        private Color baseColor;
        private bool tintApplied;

        // Enemy body pass-through.
        private readonly EnemyPassThrough passThrough = new EnemyPassThrough();

        public bool IsDodging => phase != Phase.Idle;

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            body = GetComponent<Rigidbody2D>();
            state = GetComponent<PlayerStateController>();
            movement = GetComponent<PlayerMovement>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null) baseColor = spriteRenderer.color;
            hitFlash = GetComponent<HitFlash>();
            passThrough.Initialise(gameObject);

            dodge = PlayerControls.Find(this, dodgeAction, "Player/Dodge");
            if (dodge == null)
                Debug.LogError($"{nameof(PlayerDodge)}: no Dodge action found. Assign one in the Inspector.", this);
            if (config == null)
                Debug.LogError($"{nameof(PlayerDodge)}: no {nameof(PlayerDodgeConfig)} assigned.", this);
        }

        private void OnEnable()
        {
            dodge?.Enable();
            state.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            state.StateChanged -= OnStateChanged;
            if (phase != Phase.Idle) EndDodge(applyExitSpeed: false);
            passThrough.RestoreAll();
        }

        /// <summary>Taken over (e.g. hit in recovery): abandon.</summary>
        private void OnStateChanged(PlayerState previous, PlayerState next)
        {
            if (previous == PlayerState.Dodging && next != PlayerState.Dodging && phase != Phase.Idle)
            {
                phase = Phase.Idle;
                cooldownRemaining = config != null ? config.Cooldown : 0f;
                SetInvulnerable(false);
            }
        }

        private void Update()
        {
            if (dodge == null || config == null) return;
            // Presses during menus belong to the menu.
            if (state.Current == PlayerState.Interacting) { bufferRemaining = 0f; return; }

            // Input buffer: early presses fire when allowed. Caught in Update, used in FixedUpdate.
            if (dodge.WasPressedThisFrame()) bufferRemaining = config.InputBuffer + Time.fixedDeltaTime;

            UpdateTint(); // every frame: HitFlash may have changed it
        }

        private void FixedUpdate()
        {
            if (config == null) return;
            float dt = Time.fixedDeltaTime;

            bufferRemaining -= dt;
            if (phase == Phase.Idle) cooldownRemaining -= dt;

            switch (phase)
            {
                case Phase.Idle:
                    if (bufferRemaining > 0f && cooldownRemaining <= 0f && CanStartDodge())
                        StartDodge();
                    break;

                case Phase.Moving:
                    phaseTime += dt;
                    float t = Mathf.Clamp01(phaseTime / config.Duration); // 0 at the start of the dash, 1 at the end
                    body.linearVelocity = direction * (config.SpeedCurve.Evaluate(t) * speedScale);
                    UpdateInvulnerability();

                    if (phaseTime >= config.Duration)
                    {
                        phase = Phase.Recovering;
                        phaseTime = 0f;
                        body.linearVelocity = Vector2.zero;
                    }
                    break;

                case Phase.Recovering:
                    phaseTime += dt;
                    body.linearVelocity = Vector2.zero;
                    UpdateInvulnerability(); // in case i-frames were tuned to extend past the movement
                    if (phaseTime >= config.Recovery) EndDodge(applyExitSpeed: true);
                    break;
            }

            // Pass through enemies while invulnerable (or whole dodge, per config).
            passThrough.Tick(config.PassThroughEnemies && phase != Phase.Idle &&
                             (config.PassThroughWholeDodge || invulnerable));
        }

        /// <summary>Free when idle; else the owning action decides. Hitstun and menus: no.</summary>
        private bool CanStartDodge() => state.CanStart(PlayerState.Dodging);

        private void StartDodge()
        {
            bufferRemaining = 0f;
            direction = movement.MoveDirection != Vector2.zero ? movement.MoveDirection.normalized : movement.Facing;

            // Scale the curve to exactly config.Distance; recomputed for live edits.
            speedScale = CurveUtility.SpeedScaleForDistance(config.SpeedCurve, config.Distance, config.Duration);

            phase = Phase.Moving;
            phaseTime = 0f;
            state.Enter(PlayerState.Dodging);
            UpdateInvulnerability();
        }

        private void EndDodge(bool applyExitSpeed)
        {
            phase = Phase.Idle;
            cooldownRemaining = config.Cooldown;
            SetInvulnerable(false);

            // Exit at a fraction of walk speed if a direction is held.
            if (applyExitSpeed && movement.MoveDirection != Vector2.zero)
                body.linearVelocity = movement.MoveDirection * (movement.MaxSpeed * config.ExitSpeedFraction);

            state.Exit(PlayerState.Dodging);
        }

        private void UpdateInvulnerability()
        {
            float sinceStart = phase == Phase.Moving ? phaseTime : config.Duration + phaseTime;
            SetInvulnerable(sinceStart >= config.IFrameStart && sinceStart < config.IFrameEnd);
        }

        private void SetInvulnerable(bool value)
        {
            if (value == invulnerable) return;
            invulnerable = value;
            state.SetInvulnerable(this, value);
            UpdateTint();
        }

        /// <summary>I-frame tint unless the hit flash wins. Restore resting colour only if we painted last.</summary>
        private void UpdateTint()
        {
            if (spriteRenderer == null) return;
            bool flashing = hitFlash != null && hitFlash.IsFlashing;
            bool wantTint = showIFrameTint && invulnerable && !flashing;

            if (wantTint)
            {
                spriteRenderer.color = iFrameTint;
                tintApplied = true;
            }
            else if (tintApplied)
            {
                if (!flashing) spriteRenderer.color = baseColor; // a flash in progress restores the colour itself
                tintApplied = false;
            }
        }
    }
}
