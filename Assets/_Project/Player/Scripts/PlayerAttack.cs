using System;
using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using GarlicGame.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Player
{
    /// <summary>
    /// Attack button for the weapon in hand. Tap = light; hold = charge heavy, release = unleash.
    /// Lights chain through the weapon's light steps (LightCombo: next step, wrap, reset on a gap); a heavy's
    /// recovery chains into light step 1.
    ///   Idle ──tap──▶ Light ──tap in recovery──▶ Light ...
    ///                   │ still held (Hold For Heavy)
    ///                   ▼
    ///                Charging ──release──▶ Heavy ──tap in recovery──▶ Light
    ///                   └─ released too early (Min Charge Time): fizzles
    /// (Hold Instead Of Light: press waits; quick release = light, hold = charge.)
    /// Decides which move and when; moves (Player/Weapons/) decide what happens. Drawn by PlayerWeaponView.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerStateController), typeof(PlayerMovement))]
    [RequireComponent(typeof(PlayerWeapons))]
    public partial class PlayerAttack : MonoBehaviour, IPlayerAction, IDebugInfo
    {
        [SerializeField] private AttackInputConfig input;

        [Tooltip("Button action. Empty = 'Player/Attack'.")]
        [SerializeField] private InputActionReference attackAction;

        [Tooltip("Body center height above the feet pivot. Hit areas start here.")]
        [SerializeField] private float bodyCenterHeight = 0.5f;

        private enum Mode { Idle, Pending, Light, Charging, Heavy }

        private Rigidbody2D body;
        private PlayerStateController state;
        private PlayerMovement movement;
        private PlayerWeapons weapons;
        private InputAction attack;
        private AttackContext context;
        private readonly EnemyPassThrough passThrough = new EnemyPassThrough();
        private readonly Dictionary<AttackMoveSettings, AttackMove> moves = new Dictionary<AttackMoveSettings, AttackMove>();

        private Mode mode = Mode.Idle;
        private AttackMove move;            // the move playing (Light / Heavy)
        private ChargedMoveSettings charging; // the heavy being charged
        private float bufferRemaining;
        private bool held;                  // the attack button is down
        private float heldTime;             // game seconds since it went down
        private float chargeTime;           // game seconds charging
        private bool pressWasMouse;         // the latest press came from a mouse button
        private readonly LightCombo combo = new LightCombo(); // which light step plays next
        private bool lightFromHeavy;        // the pending tap chained out of a heavy: combo starts over
        private int lightStep = -1;         // step playing (0-based), -1 = none

        // ---------- For views (read-only) ----------

        /// <summary>A light or heavy attack started (sounds).</summary>
        public event Action SwingStarted;
        /// <summary>A light step started: (step 0-based, step count). Sounds, views, stats.</summary>
        public event Action<int, int> LightStarted;
        /// <summary>Any player's light step started: (attack, step, count). Room stats.</summary>
        public static event Action<PlayerAttack, int, int> AnyLightStarted;
        /// <summary>Any player's heavy released: (attack, power). Room stats.</summary>
        public static event Action<PlayerAttack, float> AnyHeavyReleased;

        // Domain reload may be off: forget old listeners each Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            AnyLightStarted = null;
            AnyHeavyReleased = null;
        }
        /// <summary>Area just hit (flash).</summary>
        public event Action<AttackShape> ShapeShown;
        /// <summary>Beam just fired along this line (bow heavy).</summary>
        public event Action<AttackShape> BeamFired;
        /// <summary>Started charging a heavy.</summary>
        public event Action ChargeStarted;
        /// <summary>Heavy reached full charge (Full Charge Time). Views flash and play a sound.</summary>
        public event Action ChargeFull;
        /// <summary>Charge released: heavy fires at this power (0..1).</summary>
        public event Action<float> HeavyReleased;
        /// <summary>Released too early or cut short: nothing fired.</summary>
        public event Action ChargeFizzled;

        public bool IsCharging => mode == Mode.Charging;
        /// <summary>Light step playing (0-based), -1 = no light playing.</summary>
        public int LightStep => mode == Mode.Light ? lightStep : -1;
        /// <summary>Steps in the weapon's light combo (0 = no weapon).</summary>
        public int LightStepCount => weapons != null && weapons.Current != null ? weapons.Current.LightSteps.Count : 0;
        /// <summary>Charge progress 0..1 (linear; power follows the Charge Curve).</summary>
        public float ChargeProgress => charging != null ? ChargeCurve.Progress(chargeTime, charging.MinChargeTime, charging.FullChargeTime) : 0f;
        /// <summary>Past Min Charge Time: releasing fires.</summary>
        public bool ChargeReady => charging != null && chargeTime >= charging.MinChargeTime;
        /// <summary>Heavy's hit area if released now (None when not charging).</summary>
        public AttackShape HeavyPreview => IsCharging && ChargeReady ? MoveFor(charging).Preview(Aim(), charging.PowerFor(chargeTime)) : default;

        public PlayerState State => mode == Mode.Charging ? PlayerState.HeavyCharging : PlayerState.Attacking;
        public bool IsRunning => mode != Mode.Idle;

        /// <summary>Can a dodge / skill interrupt the attack?</summary>
        public bool CanBeCancelledBy(PlayerState next)
        {
            if (input == null) return false;
            if (mode == Mode.Charging || mode == Mode.Pending)
                return next == PlayerState.Dodging ? input.DodgeCancelsCharge : PlayerStateController.IsSkill(next) && input.SkillCancelsCharge;
            if (move == null || !move.InRecovery) return false;
            AttackMoveSettings s = move.Settings;
            if (next == PlayerState.Dodging) return s.DodgeCancelsRecovery && move.TimeInRecovery >= s.DodgeCancelAfter;
            if (PlayerStateController.IsSkill(next)) return s.SkillCancelsRecovery && move.TimeInRecovery >= s.SkillCancelAfter;
            return false;
        }

        private void OnValidate() => ConfigAutoAssign.Fill(ref input, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref input, this);
            body = GetComponent<Rigidbody2D>();
            state = GetComponent<PlayerStateController>();
            movement = GetComponent<PlayerMovement>();
            weapons = GetComponent<PlayerWeapons>();
            context = new AttackContext(gameObject, body, GetComponent<Energy>(), Team.Player, bodyCenterHeight,
                shape => SafeEvent.Raise(ShapeShown, shape, this), line => SafeEvent.Raise(BeamFired, line, this));
            passThrough.Initialise(gameObject);

            attack = PlayerControls.Find(this, attackAction, "Player/Attack");
            if (attack == null) Debug.LogError($"{nameof(PlayerAttack)}: no Attack action found. Assign one in the Inspector.", this);
            if (input == null) Debug.LogError($"{nameof(PlayerAttack)}: no {nameof(AttackInputConfig)} assigned.", this);
        }

        private void OnEnable()
        {
            attack?.Enable();
            state.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            state.StateChanged -= OnStateChanged;
            PlayerState was = State;
            bool wasBusy = mode != Mode.Idle;
            Abort();
            passThrough.RestoreAll();
            // Release the state, or the player gets stuck.
            if (wasBusy) state.Exit(was);
        }

        private void Update()
        {
            if (attack == null || input == null) return;
            held = attack.IsPressed();
            bool pressedNow = attack.WasPressedThisFrame();

            // Menus share buttons (shop Close = left click = Attack).
            if (state.Current == PlayerState.Interacting) { bufferRemaining = 0f; return; }

            // A skill is using the button as its timed press.
            if (state.AttackButtonBorrowed)
            {
                bufferRemaining = 0f;
                if (pressedNow)
                    GameLog.Write(LogCategory.State, "Attack press ignored: a skill is using the attack button as its timed press", this);
                return;
            }

            if (pressedNow)
            {
                bufferRemaining = input.InputBuffer + Time.fixedDeltaTime;
                heldTime = 0f;
                // Only clicks aim at the cursor.
                pressWasMouse = attack.activeControl != null && attack.activeControl.device is Mouse;
            }
        }

        private void FixedUpdate()
        {
            if (input == null) return;
            if (weapons.Current == null)
            {
                if (bufferRemaining > 0f) GameLog.Write(LogCategory.State, "Attack press dropped: no weapon in hand", this);
                bufferRemaining = 0f;
                return;
            }
            // Safety net: running while the player is in another state = a missed hand-over. Presses would vanish silently.
            if (mode != Mode.Idle && state.Current != State)
            {
                Debug.LogWarning($"[State] Attack was still '{mode}' while the player was {state.Current}: reset. " +
                                 "Note what just happened and report it.", this);
                Abort();
            }

            float dt = Time.fixedDeltaTime;
            bool hadPress = bufferRemaining > 0f;
            bufferRemaining -= dt;
            if (held) heldTime += dt;

            switch (mode)
            {
                case Mode.Idle:
                    if (bufferRemaining > 0f && state.CanStart(PlayerState.Attacking)) PressStarted();
                    else if (hadPress && bufferRemaining <= 0f) // buffer ran out: say why, so a lockup shows in the log
                        GameLog.Write(LogCategory.State, $"Attack press dropped: {state.Current} didn't allow an attack in time", this);
                    break;
                case Mode.Pending:
                    if (!held) StartLight();                        // a tap
                    else if (heldTime >= input.HoldForHeavy) StartCharge(); // a hold
                    break;
                case Mode.Charging:
                    bool wasFull = chargeTime >= charging.FullChargeTime;
                    chargeTime += dt;
                    if (!wasFull && chargeTime >= charging.FullChargeTime) AnnounceFullCharge();
                    movement.SetFacing(Aim());
                    if (!held) Release();
                    break;
                case Mode.Light:
                case Mode.Heavy:
                    StepMove(dt);
                    break;
            }
            passThrough.Tick(move != null && !move.IsDone && move.PassesThroughEnemies);
        }

        private void StepMove(float dt)
        {
            move.Step(dt);
            AllowWalking(move.LetsPlayerWalk ? move.Settings.WalkSpeedWhileAttacking : 0f);

            // Chain: next tap starts a light partway through recovery.
            if (bufferRemaining > 0f && move.InRecovery && move.TimeInRecovery >= move.Settings.ChainAfter)
            {
                PressStarted();
                return;
            }
            // Direction late in recovery: walk off (Move Cancels Recovery After).
            float moveCancel = move.Settings.MoveCancelsRecoveryAfter;
            if (moveCancel >= 0f && move.InRecovery && move.TimeInRecovery >= moveCancel && movement.MoveDirection != Vector2.zero &&
                !(mode == Mode.Light && held))
            {
                Finish();
                return;
            }
            // Still holding after a light attack: charge the heavy.
            if (mode == Mode.Light && held && heldTime >= input.HoldForHeavy && input.HeavyStart == HeavyStart.AfterLightAttack &&
                (move.InRecovery || move.IsDone) && weapons.Current.HeavyAttack != null)
            {
                StartCharge();
                return;
            }
            if (move.IsDone) Finish();
        }

        /// <summary>Buffered press can start: a light, or wait for a hold.</summary>
        private void PressStarted()
        {
            bufferRemaining = 0f;
            lightFromHeavy = mode == Mode.Heavy; // out of a heavy's recovery: combo starts over
            if (input.HeavyStart == HeavyStart.HoldInsteadOfLight && weapons.Current.HeavyAttack != null)
            {
                EndMove();
                mode = Mode.Pending;
                state.Enter(PlayerState.Attacking);
                AllowWalking(0f); // stand still while we find out if it's a tap or a hold
                body.linearVelocity = Vector2.zero;
            }
            else StartLight();
        }

        private void StartLight()
        {
            IReadOnlyList<AttackMoveSettings> steps = weapons.Current.LightSteps;
            int step = combo.Next(steps.Count, Time.time, input.ComboResetTime, lightFromHeavy);
            lightFromHeavy = false;
            AttackMoveSettings light = step >= 0 ? steps[step] : null;
            if (light == null) { combo.Break(); Finish(); return; }
            EndMove();
            state.Enter(PlayerState.Attacking);
            mode = Mode.Light;
            lightStep = step;
            move = MoveFor(light);
            context.Bonus = weapons.CurrentBonus; // tier + element, read by the move as it starts
            move.Begin(LightDirection(light), 0f);
            AllowWalking(move.LetsPlayerWalk ? light.WalkSpeedWhileAttacking : 0f);
            GameLog.Write(LogCategory.Skills, $"{weapons.Current.DisplayName} light step {step + 1}/{steps.Count} ({light.name})", this);
            SafeEvent.Raise(LightStarted, step, steps.Count, this);
            SafeEvent.Raise(AnyLightStarted, this, step, steps.Count, this);
            SafeEvent.Raise(SwingStarted, this);
        }

        private void StartCharge()
        {
            EndMove();
            combo.Break(); // a heavy ends the light combo
            charging = weapons.Current.HeavyAttack;
            if (charging == null) { Finish(); return; }
            chargeTime = 0f;
            mode = Mode.Charging;
            state.Enter(PlayerState.HeavyCharging);
            state.MoveSpeedMultiplier = charging.ChargeMoveSpeedMultiplier;
            state.FacingLocked = true; // walk while facing the aim
            GameLog.Write(LogCategory.Skills, $"{weapons.Current.DisplayName} heavy: charging ({charging.name})", this);
            SafeEvent.Raise(ChargeStarted, this);
        }

        private void AnnounceFullCharge()
        {
            GameLog.Write(LogCategory.Skills, $"{charging.name}: full charge after {charging.FullChargeTime:0.00}s", this);
            SafeEvent.Raise(ChargeFull, this);
        }

        private void Release()
        {
            if (chargeTime < charging.MinChargeTime)
            {
                GameLog.Write(LogCategory.Skills, $"Heavy fizzled: let go after {chargeTime:0.00}s (needs {charging.MinChargeTime:0.00}s)", this);
                SafeEvent.Raise(ChargeFizzled, this);
                charging = null;
                Finish();
                return;
            }
            float power = charging.PowerFor(chargeTime);
            WeaponHitBonus bonus = weapons.CurrentBonus;
            GameLog.Write(LogCategory.Skills, $"Heavy released after {chargeTime:0.00}s: power {power * 100f:0}% -> " +
                $"damage {WeaponUpgradeRules.MoveDamage(charging, power, bonus.DamageMultiplier):0.#}" +
                (bonus.DamageMultiplier != 1f ? $" (tier x{bonus.DamageMultiplier:0.##})" : ""), this);
            state.Enter(PlayerState.Attacking);
            mode = Mode.Heavy;
            move = MoveFor(charging);
            context.Bonus = bonus;
            move.Begin(HeavyDirection(), power);
            AllowWalking(move.LetsPlayerWalk ? charging.WalkSpeedWhileAttacking : 0f);
            charging = null;
            SafeEvent.Raise(HeavyReleased, power, this);
            SafeEvent.Raise(AnyHeavyReleased, this, power, this);
            SafeEvent.Raise(SwingStarted, this);
        }

        /// <summary>Let PlayerMovement steer at this fraction of walk speed (0 = move owns it).</summary>
        /// <remarks>Sets every walk flag both ways: chained moves stay in Attacking, so nothing resets them in between.</remarks>
        private void AllowWalking(float speedFraction)
        {
            bool walking = speedFraction > 0f;
            state.ActionAllowsWalking = walking;
            state.MoveSpeedMultiplier = walking ? speedFraction : 1f;
            state.FacingLocked = walking; // walking mustn't turn you away from the swing
        }

        private void Finish()
        {
            PlayerState was = State;
            if (mode == Mode.Light) combo.Ended(Time.time); // ended on its own: the reset clock starts
            EndMove();
            mode = Mode.Idle;
            charging = null;
            state.Exit(was);
        }

        /// <summary>Taken over (dodge, skill, hit): drop everything.</summary>
        private void Abort()
        {
            if (mode == Mode.Charging) SafeEvent.Raise(ChargeFizzled, this);
            combo.Break(); // dodge, skill or hit: next tap is step 1
            EndMove();
            mode = Mode.Idle;
            charging = null;
        }

        private void EndMove()
        {
            move?.Stop();
            move = null;
        }

        private void OnStateChanged(PlayerState previous, PlayerState next)
        {
            bool ours(PlayerState s) => s == PlayerState.Attacking || s == PlayerState.HeavyCharging;
            if (ours(previous) && !ours(next) && mode != Mode.Idle) Abort();
        }

        /// <summary>One runtime move per move asset, cached.</summary>
        private AttackMove MoveFor(AttackMoveSettings settings)
        {
            if (!moves.TryGetValue(settings, out AttackMove m))
            {
                m = settings.CreateMove(context);
                moves[settings] = m;
            }
            return m;
        }

        public string DebugTitle => "Attack";

        public void AppendDebugInfo(StringBuilder into)
        {
            // Button reaching us at all? OFF = a menu or remap left it switched off.
            into.Append("attack button: ").Append(attack == null ? "missing" : attack.enabled ? "on" : "OFF")
                .Append(attack != null && attack.actionMap?.asset?.devices != null ? "   (limited to some devices: co-op)" : "")
                .AppendLine();
            if (attack != null)
            {
                // Unity's view of the button vs ours: they disagree = a press got lost on the way in.
                into.Append("button: ").Append(attack.phase).Append(attack.IsPressed() ? " (down)" : " (up)")
                    .Append("   we think held: ").Append(held).Append("   buffered: ").Append(Mathf.Max(0f, bufferRemaining).ToString("0.00"))
                    .AppendLine("s");
                foreach (InputControl control in attack.controls)
                    into.Append("  bound to ").Append(control.device.displayName).Append(" ").Append(control.name)
                        .Append(control.device.enabled ? "" : " (DEVICE OFF)").AppendLine();
            }
            into.Append("mode: ").Append(mode);
            if (move != null) into.Append("   move: ").Append(move.Settings.name).Append(" (").Append(move.PhaseName)
                .Append(", hit ").Append(move.TargetsHit).Append(')');
            into.AppendLine();
            int count = LightStepCount;
            if (count > 1)
                into.Append("light combo: ").Append(mode == Mode.Light ? $"step {lightStep + 1}/{count}" : "idle")
                    .Append("   next tap: step ").Append(combo.Peek(count, Time.time, input.ComboResetTime) + 1)
                    .Append("   (resets after ").Append(input.ComboResetTime.ToString("0.##")).AppendLine("s)");
            into.Append("aim assist (").Append(PlayerOptions.Describe(PlayerOptions.AimAssist)).Append("): ").AppendLine(lastAssist);
            if (mode == Mode.Charging)
                into.Append("charge: ").Append(chargeTime.ToString("0.00")).Append("s -> power ")
                    .Append((charging.PowerFor(chargeTime) * 100f).ToString("0")).Append('%')
                    .AppendLine(ChargeReady ? "" : "   (too early: would fizzle)");
        }
    }
}
