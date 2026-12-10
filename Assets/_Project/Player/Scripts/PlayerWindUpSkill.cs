using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Player
{
    /// <summary>
    /// Shared base for the spinning tops (ricochet, pinball, spin). Locked until Unlocked When: .Unlock.cs.
    ///   Idle: press (buffered). WindUp: hold; rooted, slow-mo, aim (cursor or keys / stick); Charge 0..1 in real time.
    ///   Release: pay energy and Launch, or fizzle free. Active: the skill's motion until EndSkill(); then cooldown.
    /// Also here: energy (no component = free), cooldown, wind-up dodge cancel, invulnerability, pass-throughs.
    /// Draws nothing: views read events + values. Targets = Hurtboxes on another team; input read in one place (Update),
    /// so an AI boss could drive these later. Helpers: .Helpers.cs; nudge aim: .FineAim.cs. Logs: Skills category; F1 via AppendDebugInfo.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerStateController), typeof(PlayerMovement))]
    public abstract partial class PlayerWindUpSkill : MonoBehaviour, IPlayerAction, IDebugInfo, World.IAirborne
    {
        [Tooltip("Button. Empty = project action (Skill2 / 3 / 4). Ignored while it has an Ability and a loadout.")]
        [SerializeField] private InputActionReference skillAction;

        [Tooltip("Slottable ability: listens to its loadout slot's button. Empty = always equipped on its own button (ricochet).")]
        [SerializeField] private AbilityDefinition ability;

        [Tooltip("Body centre above the feet, 1-tile body. Rings drawn here.")]
        [SerializeField] private float bodyCenterHeight = 0.5f;

        private enum Stage { Idle, WindUp, Active }

        /// <summary>Result text kind, for colour.</summary>
        public enum ResultKind { Plain, Perfect, Good, Early, Miss }

        private const float MouseMoveThreshold = 4f; // px²/frame: real mouse move, not jitter

        /// <summary>Gap kept off surfaces so the next cast doesn't start inside.</summary>
        protected const float Skin = 0.02f;

        /// <summary>Casts: solid only, no triggers.</summary>
        protected static readonly ContactFilter2D SolidOnly = new ContactFilter2D { useTriggers = false };

        protected Rigidbody2D body;
        protected PlayerStateController state;
        protected PlayerMovement movement;
        protected Energy energy;           // optional: without one, skills are free
        protected Collider2D bodyCollider; // the solid feet collider: distances and look-aheads are measured from it

        private Hurtbox ownHurtbox;
        private InputAction skill;     // button in use now: the slot's, or our own
        private InputAction ownButton; // our own action (ricochet, or no loadout)
        private PlayerLoadout loadout; // optional
        private InputAction aimStick; // the gamepad's Aim action (right stick); null if the bindings don't have one
        private InputAction attackButton; // read only for skills that count it as a press (AttackButtonCountsAsPress)
        private string bindingHint = "";
        private readonly EnemyPassThrough passThrough = new EnemyPassThrough();
        private readonly RicochetPassThroughBodies markedPassThrough = new RicochetPassThroughBodies();
        private readonly SoftGroundPassThrough softGroundPassThrough = new SoftGroundPassThrough();
        private readonly BodyCollisionOff collisionOff = new BodyCollisionOff();

        private Stage stage = Stage.Idle;
        private float bufferRemaining;
        private float cooldownRemaining;
        private bool invulnerable;
        private bool startedWithMouse;
        private bool aimWithMouse;

        /// <summary>Real s held this wind-up.</summary>
        public float WindUpHeld { get; private set; }

        /// <summary>Wind-up power 0..1 (Charge Curve). Kept after launch.</summary>
        public float Charge { get; private set; }

        /// <summary>Past Min Wind Up Time: release launches.</summary>
        public bool MinWindUpReached => Settings != null && WindUpHeld >= Settings.MinWindUpTime;

        /// <summary>Aim (unit). Kept after launch.</summary>
        public Vector2 AimDirection { get; private set; } = Vector2.down;

        /// <summary>Cursor aim over the game view this frame: CursorPoint valid.</summary>
        protected bool CursorValid { get; private set; }
        protected Vector2 CursorPoint { get; private set; }

        public bool IsWindingUp => stage == Stage.WindUp;
        public bool IsActive => stage == Stage.Active;
        /// <summary>Launched and set to Cross Pits: pits ignore the player.</summary>
        public bool IsAirborne => IsActive && Settings != null && Settings.CrossesPits;
        public float CooldownRemaining => Mathf.Max(0f, cooldownRemaining);

        /// <summary>Full cooldown (s), for HUDs. 0 without a config.</summary>
        public float CooldownTotal => Settings != null ? Settings.Cooldown : 0f;

        /// <summary>Enough energy to launch (no Energy component: always).</summary>
        public bool CanAffordLaunch => Settings == null || CanAfford(StartEnergy);

        protected virtual float StartEnergy => Settings.EnergyCost;

        /// <summary>Energy a launch needs. HUD notches.</summary>
        public float LaunchCost => Settings != null ? StartEnergy : 0f;

        /// <summary>Button in use now (slot's or own), null while not equipped. HUD badges.</summary>
        public InputAction Button => skill;

        /// <summary>Button as shown ("F", "LB"…). Empty while not equipped.</summary>
        public string BindingHint => bindingHint;

        /// <summary>Slottable ability (null = fixed, like ricochet).</summary>
        public AbilityDefinition Ability => ability;

        /// <summary>Has a button now: fixed, or in a loadout slot.</summary>
        public bool IsEquipped => ability == null || loadout == null || loadout.SlotOf(ability) >= 0;

        // ---------- What each skill provides ----------

        /// <summary>Shared config part (cost, wind-up).</summary>
        protected abstract WindUpSkillConfig Settings { get; }

        public abstract PlayerState State { get; }
        public bool IsRunning => stage != Stage.Idle;

        /// <summary>Debug readout name.</summary>
        public abstract string SkillName { get; }

        /// <summary>Project action if none assigned, e.g. "Player/Skill2".</summary>
        protected abstract string FallbackActionName { get; }

        /// <summary>Top-left readout line (0 = HP, 1 = energy).</summary>
        public abstract int ReadoutLine { get; }

        protected virtual void OnWindUpStarted() { }

        /// <summary>Each wind-up frame after aiming: build the preview.</summary>
        protected virtual void UpdateWindUp() { }

        /// <summary>Release: anything to launch at? `reason` shown if not.</summary>
        protected virtual bool CanLaunch(out string reason)
        {
            reason = null;
            return true;
        }

        /// <summary>Energy paid: start moving.</summary>
        protected abstract void Launch();

        /// <summary>Each frame while active. `pressed` = skill button down this frame.</summary>
        protected virtual void UpdateActive(bool pressed) { }

        /// <summary>Just launched. For views.</summary>
        public event System.Action Launched;
        /// <summary>Any player's skill launched (room stats).</summary>
        public static event System.Action<PlayerWindUpSkill> AnyLaunched;

        // Domain reload may be off: forget old listeners each Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAnyLaunched() => AnyLaunched = null;

        /// <summary>Text over your head ("GOOD  -12ms", "NO TARGET"…) + kind.</summary>
        public event System.Action<string, ResultKind> ResultShown;

        /// <summary>Timed press counted (Perfect / Good) at a world point. For views.</summary>
        public event System.Action<ResultKind, Vector2> TimedPressCounted;

        /// <summary>Attack button also counts as a press while active. Never starts a wind-up.</summary>
        protected virtual bool AttackButtonCountsAsPress => false;

        /// <summary>Attack presses still ignored this long after the skill.</summary>
        protected virtual float AttackButtonGraceAfter => 0f;

        /// <summary>Each physics step while active. Call EndSkill() when done.</summary>
        protected abstract void FixedUpdateActive(float dt);

        /// <summary>While active: may `next` cut in now?</summary>
        protected virtual bool CanActiveBeCancelledBy(PlayerState next) => false;

        /// <summary>Stopped (ended, fizzled, cancelled, disabled): forget targets.</summary>
        protected virtual void OnStopped() { }

        protected virtual string WindUpStatus => $"wound {Charge * 100f:0}%";
        protected virtual string ActiveStatus => "going";

        /// <summary>Active: pass through enemy bodies now?</summary>
        protected virtual bool PassThroughEnemies => true;

        /// <summary>Active: pass through RicochetPassThrough objects now?</summary>
        protected virtual bool PassThroughMarkedObjects => false;

        /// <summary>Active: pass through soft ground now?</summary>
        protected virtual bool PassThroughSoftGround => false;

        /// <summary>Active: no body collision at all now?</summary>
        protected virtual bool NoBodyCollision => false;

        /// <summary>Body collision is off now. F1.</summary>
        protected bool BodyCollisionIsOff => collisionOff.IsOff;

        /// <summary>Spinning ring: 0 hidden, 1 full speed.</summary>
        public virtual float SpinRingAmount => IsActive ? 1f : 0f;

        /// <summary>Extra F1 values, one "name: value" per line.</summary>
        protected virtual void AppendSkillDebug(System.Text.StringBuilder into) { }

        // ---------- F1 overlay ----------

        public string DebugTitle => $"{SkillName} ({bindingHint})";

        public void AppendDebugInfo(System.Text.StringBuilder into)
        {
            into.Append("status: ").AppendLine(StatusText);
            if (Settings == null) return;
            into.Append("stage: ").Append(stage).Append("   cooldown: ").Append(CooldownRemaining.ToString("0.00")).AppendLine("s");
            if (stage == Stage.WindUp)
                into.Append("held: ").Append(WindUpHeld.ToString("0.00")).Append("s (real) = ")
                    .Append((Settings.HoldProgress(WindUpHeld) * 100f).ToString("0")).Append("% -> power ")
                    .Append((Charge * 100f).ToString("0")).Append("%   time scale: ").AppendLine(Time.timeScale.ToString("0.00"));
            if (stage == Stage.WindUp && Settings.FineAim) into.Append("fine aim: ").AppendLine(FineAimSummary);
            if (stage != Stage.Idle) AppendSkillDebug(into);
        }

        // ---------- Who may interrupt us ----------

        /// <summary>Asked via PlayerStateController.CanStart before another action takes over.</summary>
        public bool CanBeCancelledBy(PlayerState next)
        {
            if (Settings == null) return false;
            if (stage == Stage.WindUp) return next == PlayerState.Dodging && Settings.DodgeCancelsWindUp;
            return stage == Stage.Active && CanActiveBeCancelledBy(next);
        }

        // ---------- Lifecycle ----------

        // Subclasses: fill config first (ConfigAutoAssign), then base.Awake().
        protected virtual void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            state = GetComponent<PlayerStateController>();
            movement = GetComponent<PlayerMovement>();
            energy = GetComponent<Energy>();
            ownHurtbox = GetComponentInChildren<Hurtbox>();
            foreach (Collider2D c in GetComponents<Collider2D>())
            {
                if (c.isTrigger) continue;
                bodyCollider = c;
                break;
            }
            passThrough.Initialise(gameObject);
            markedPassThrough.Initialise(gameObject);
            softGroundPassThrough.Initialise(gameObject);
            collisionOff.Initialise(gameObject);

            loadout = GetComponent<PlayerLoadout>();
            ownButton = PlayerControls.Find(this, skillAction, FallbackActionName);
            if (ownButton == null && (ability == null || loadout == null))
                Debug.LogError($"{GetType().Name}: no {FallbackActionName} action found. Assign one in the Inspector.", this);
            RefreshButton();
            if (Settings == null) Debug.LogError($"{GetType().Name}: no config assigned.", this);
            aimStick = AimInput.FindAimAction(this);
            FindFineAimActions();
            attackButton = PlayerControls.Find(this, null, "Player/Attack");
            FindInteractor();
        }

        protected virtual void OnEnable()
        {
            ownButton?.Enable();
            aimStick?.Enable();
            nudgeAction?.Enable();
            state.StateChanged += OnStateChanged;
        }

        protected virtual void OnDisable()
        {
            state.StateChanged -= OnStateChanged;
            bool wasRunning = stage != Stage.Idle;
            stage = Stage.Idle;
            HitStop.ReleaseSlowMotion(this);
            SetInvulnerable(false);
            passThrough.RestoreAll();
            markedPassThrough.RestoreAll();
            softGroundPassThrough.RestoreAll();
            collisionOff.Restore();
            OnStopped();
            // Give the state back, or the player is stuck.
            if (wasRunning) state.Exit(State);
        }

        /// <summary>Something else took over (cancel, hit, death): drop everything.</summary>
        private void OnStateChanged(PlayerState previous, PlayerState next)
        {
            if (previous != State || next == State || stage == Stage.Idle) return;

            bool launched = stage == Stage.Active;
            stage = Stage.Idle;
            HitStop.ReleaseSlowMotion(this);
            SetInvulnerable(false);
            OnStopped();
            // Launched: cooldown runs. Interrupted wind-up: free.
            if (launched) cooldownRemaining = Settings.Cooldown;
            GameLog.Write(LogCategory.Skills, $"{SkillName} cut short by {next}" +
                (launched ? $" (cooldown {Settings.Cooldown:0.##}s)" : " during wind-up (free)"), this);
        }

        // ---------- Input (every frame) ----------

        private void Update()
        {
            if (Settings == null) return;
            if (stage == Stage.Idle) RefreshButton(); // loadout may have changed; never mid-skill
            RefreshUnlock(); // even when not equipped: the Bag and unlock notices need the truth
            TrackReady();
            if (skill == null) // not equipped
            {
                bufferRemaining = 0f;
                return;
            }

            if (!IsUnlocked)
            {
                bufferRemaining = 0f;
                if (skill.WasPressedThisFrame()) ReportLockedPress();
                return;
            }

            // Menus, death, pause: not our presses.
            if (state.Current == PlayerState.Interacting || state.Current == PlayerState.Dead || HitStop.IsPaused)
            {
                bufferRemaining = 0f;
                return;
            }

            bool pressed = skill.WasPressedThisFrame();
            switch (stage)
            {
                case Stage.Idle:
                    if (state.SkillButtonsBorrowed) // another action is using the skill buttons
                    {
                        bufferRemaining = 0f;
                        break;
                    }
                    if (pressed && PressGoesToInteract()) pressed = false; // shared button: prompt wins
                    // Input buffer: a slightly early press still starts the wind-up when allowed. Game time.
                    if (pressed) bufferRemaining = Settings.InputBuffer;
                    else bufferRemaining -= Time.deltaTime;
                    if ((pressed || bufferRemaining > 0f) && cooldownRemaining <= 0f && CanAfford(StartEnergy) &&
                        state.CanStart(State))
                        StartWindUp();
                    break;

                case Stage.WindUp:
                    TickWindUp();
                    break;

                case Stage.Active:
                    if (AttackButtonCountsAsPress && attackButton != null)
                    {
                        // Borrow the attack button (+ grace): a late last press never becomes a swing.
                        state.BorrowAttackButton(AttackButtonGraceAfter);
                        if (attackButton.WasPressedThisFrame()) pressed = true;
                    }
                    try { UpdateActive(pressed); }
                    catch (System.Exception e) { BailOut(e); }
                    break;
            }
        }

        /// <summary>Use the loadout slot's button if we have an ability, else our own.</summary>
        private void RefreshButton()
        {
            InputAction now = ability != null && loadout != null ? loadout.ActionFor(ability) : ownButton;
            if (now == skill && (now == null || !string.IsNullOrEmpty(bindingHint))) return;
            skill = now;
            bindingHint = skill != null ? skill.GetBindingDisplayString() : "";
        }

        /// <summary>Safety net: skill code threw. Log, end the skill, never lock controls.</summary>
        private void BailOut(System.Exception e)
        {
            Debug.LogException(e, this);
            GameLog.Write(LogCategory.Skills, $"{SkillName} ERROR, skill ended: {e.Message}", this);
            if (stage != Stage.Idle) EndSkill();
        }

        // ---------- Physics steps ----------

        private void FixedUpdate()
        {
            if (Settings == null) return;
            float dt = Time.fixedDeltaTime;

            switch (stage)
            {
                case Stage.Idle:
                    cooldownRemaining -= dt;
                    break;
                case Stage.WindUp:
                    // Rooted (keys aim): slide to a stop.
                    body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, Vector2.zero, Settings.WindUpDeceleration * dt);
                    break;
                case Stage.Active:
                    try { FixedUpdateActive(dt); }
                    catch (System.Exception e) { BailOut(e); }
                    break;
            }

            // Pass-throughs while wanted; collisions return once clear.
            passThrough.Tick(stage == Stage.Active && PassThroughEnemies);
            markedPassThrough.Tick(stage == Stage.Active && PassThroughMarkedObjects);
            softGroundPassThrough.Tick(stage == Stage.Active && PassThroughSoftGround);
            collisionOff.Tick(stage == Stage.Active && NoBodyCollision);
        }

        // ---------- Wind-up ----------

        private void StartWindUp()
        {
            bufferRemaining = 0f;
            stage = Stage.WindUp;
            WindUpHeld = 0f;
            Charge = 0f;

            movement.FaceInputDirection();
            AimDirection = movement.MoveDirection != Vector2.zero ? movement.MoveDirection.normalized : movement.Facing;
            startedWithMouse = Settings.MouseAim && skill.activeControl != null && skill.activeControl.device is Mouse;
            aimWithMouse = startedWithMouse;
            if (Settings.FineAim) StartFineAim();
            if (aimWithMouse || Settings.FineAim) UpdateAim(); // at the cursor from frame one

            state.Enter(State);
            state.FacingLocked = true;
            string aimingWith = Settings.FineAim ? FineAimSummary : aimWithMouse ? "cursor" : "keys/stick";
            GameLog.Write(LogCategory.Skills, $"{SkillName} wind-up started (aiming with {aimingWith})", this);
            OnWindUpStarted();
        }

        private void TickWindUp()
        {
            // Real time (slow-mo doesn't stretch it); freezes don't count.
            if (!HitStop.IsActive) WindUpHeld += Time.unscaledDeltaTime;
            Charge = Settings.ChargeFraction(WindUpHeld);

            UpdateSlowMotion();
            UpdateAim();

            // Safety net: a throwing preview mustn't block release.
            try { UpdateWindUp(); }
            catch (System.Exception e) { Debug.LogException(e, this); }

            if (!skill.IsPressed()) Release();
        }

        /// <summary>Wind-up slow-mo length (real s held) before easing out. Ricochet stretches it to its preview.</summary>
        protected virtual float SlowMotionLimit => Settings.MaxSlowMotionTime;

        /// <summary>Ease into slow-mo, hold to the limit, ease out over Slow Motion Release Time.</summary>
        private void UpdateSlowMotion()
        {
            float ease = Settings.SlowMotionEase;
            float limit = SlowMotionLimit;
            float release = Settings.SlowMotionReleaseTime;
            float amount; // 0 = normal speed, 1 = full slow motion
            if (WindUpHeld < limit)
                amount = ease > 0f ? Mathf.Clamp01(WindUpHeld / ease) : 1f;
            else
                amount = release > 0f ? 1f - Mathf.Clamp01((WindUpHeld - limit) / release) : 0f;

            // Curve: S-shaped ease.
            float scale = Mathf.Lerp(1f, Settings.WindUpTimeScale, Settings.SlowMotionEaseAmount(amount));
            if (scale < 0.999f) HitStop.HoldSlowMotion(this, scale);
            else HitStop.ReleaseSlowMotion(this);
        }

        private void UpdateAim()
        {
            if (Settings.FineAim)
            {
                UpdateFineAim();
                return;
            }

            bool keysHeld = movement.MoveDirection != Vector2.zero;
            bool stickHeld = AimInput.TryGetStick(aimStick, out Vector2 stick);
            if (!startedWithMouse && Settings.MouseAim)
            {
                // Started on keys / pad: moving the mouse hands aim to the cursor, and back.
                if (keysHeld || stickHeld) aimWithMouse = false;
                else if (AimInput.MouseMoved(skill, MouseMoveThreshold)) aimWithMouse = true;
            }

            CursorValid = false;
            if (aimWithMouse && AimInput.TryGetCursorWorld(skill, out Vector2 cursor))
            {
                // Exact point: no smoothing (it made the aim sweep round at each wind-up start).
                CursorValid = true;
                CursorPoint = cursor;
                Vector2 toCursor = cursor - FeetCenter;
                if (toCursor.sqrMagnitude > 0.01f) AimDirection = toCursor.normalized;
            }
            else if (stickHeld)
            {
                AimDirection = TurnToward(AimDirection, stick); // aim stick beats move stick
            }
            else if (keysHeld)
            {
                AimDirection = TurnToward(AimDirection, movement.MoveDirection.normalized);
            }
        }

        /// <summary>Turn key / stick aim toward `wanted` at Aim Turn Speed (real time). 0 = snap. Not for the mouse.</summary>
        private Vector2 TurnToward(Vector2 current, Vector2 wanted)
        {
            float speed = Settings.AimTurnSpeed;
            if (speed <= 0f || current.sqrMagnitude < 0.0001f) return wanted;
            float maxRadians = speed * Mathf.Deg2Rad * Time.unscaledDeltaTime;
            Vector3 turned = Vector3.RotateTowards(current, wanted, maxRadians, 0f);
            return ((Vector2)turned).normalized;
        }

        /// <summary>Release: launch, or fizzle (too short, no target, can't pay).</summary>
        private void Release()
        {
            HitStop.ReleaseSlowMotion(this);

            bool tooShort = WindUpHeld < Settings.MinWindUpTime;
            string reason = null;
            bool launch = !tooShort && CanLaunch(out reason) && TrySpend(Settings.EnergyCost);
            if (!launch)
            {
                if (!string.IsNullOrEmpty(reason)) ShowResult(reason, ResultKind.Plain);
                GameLog.Write(LogCategory.Skills, $"{SkillName} fizzled after {WindUpHeld:0.00}s: " +
                    (tooShort ? $"held less than {Settings.MinWindUpTime:0.##}s" : !string.IsNullOrEmpty(reason) ? reason : "couldn't pay energy") +
                    " (nothing spent)", this);
                stage = Stage.Idle; // first, so our StateChanged handler ignores the Exit below
                OnStopped();
                state.Exit(State);
                return;
            }

            stage = Stage.Active;
            GameLog.Write(LogCategory.Skills, $"{SkillName} launched: held {WindUpHeld:0.00}s ({Settings.HoldProgress(WindUpHeld) * 100f:0}%) -> power {Charge * 100f:0}%, " +
                $"aim {AimDirection.x:0.00},{AimDirection.y:0.00}" + (Settings.FineAim ? $" ({FineAimSummary})" : ""), this);
            Launch();
            SafeEvent.Raise(Launched, this);
            SafeEvent.Raise(AnyLaunched, this, this);
        }

        /// <summary>Skill over: control back (velocity kept), cooldown starts.</summary>
        protected void EndSkill()
        {
            stage = Stage.Idle; // first, so our StateChanged handler ignores the Exit below
            cooldownRemaining = Settings.Cooldown;
            SetInvulnerable(false);
            HitStop.ReleaseSlowMotion(this);
            OnStopped();
            GameLog.Write(LogCategory.Skills, $"{SkillName} ended, cooldown {Settings.Cooldown:0.##}s, " +
                $"leaving at {body.linearVelocity.magnitude:0.#} tiles/s", this);
            state.Exit(State); // Normal: PlayerMovement takes over from the current velocity
        }

        // ---------- Status line ----------

        /// <summary>Ready / winding up / cooldown / needs energy. Readout + F1.</summary>
        public string StatusText
        {
            get
            {
                if (Settings == null) return "no config";
                if (!IsEquipped) return "not equipped (bag)";
                if (!IsUnlocked) return $"locked (needs {SkillUnlockRules.Describe(unlockedWhen)})";
                if (stage == Stage.WindUp) return WindUpHeld < Settings.MinWindUpTime ? "winding up..." : WindUpStatus;
                if (stage == Stage.Active) return ActiveStatus;
                if (cooldownRemaining > 0f) return $"cooldown {cooldownRemaining:0.0}s";
                if (!CanAfford(Settings.EnergyCost)) return $"needs {Settings.EnergyCost:0} energy";
                return "ready";
            }
        }
    }
}
