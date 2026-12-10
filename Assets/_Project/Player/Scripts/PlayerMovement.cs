using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Player
{
    /// <summary>
    /// Walking: pushes the Rigidbody2D via velocity, never teleporting, so collisions work.
    /// Input in Update; velocity in FixedUpdate.
    /// Other actions own velocity while running; this stops when the state says can't move.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerStateController))]
    public class PlayerMovement : MonoBehaviour, IFacing
    {
        // Tuning lives in the config asset.
        [SerializeField] private PlayerMovementConfig config;

        [Tooltip("Move action (Vector2). Empty = 'Player/Move'.")]
        [SerializeField] private InputActionReference moveAction;

        private Rigidbody2D body;
        private PlayerStateController state;
        private KnockbackReceiver knockback; // optional
        private SurfaceContact surface;      // optional: sticky floors etc.
        private InputAction move;

        // Desired direction this frame (unit or zero).
        private Vector2 moveDirection;

        // Most recently pressed axis, for facing with two held.
        private bool lastPressedAxisIsX;
        private bool hadX, hadY;

        // 4-way input (zero when idle), tracked even while Facing is locked.
        private Vector2 inputCardinal;

        /// <summary>Facing: always up, down, left or right.</summary>
        public Vector2 Facing { get; private set; } = Vector2.down;

        /// <summary>Desired input direction (zero when idle). Updated during other actions too.</summary>
        public Vector2 MoveDirection => moveDirection;

        public float MaxSpeed => config != null ? config.MaxSpeed : 0f;

        /// <summary>Snap Facing to held input, even if locked. Actions call this on start.</summary>
        public void FaceInputDirection()
        {
            if (inputCardinal != Vector2.zero) Facing = inputCardinal;
        }

        /// <summary>Face a direction, snapped to 4-way.</summary>
        public void SetFacing(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f) return;
            Facing = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
                ? new Vector2(Mathf.Sign(direction.x), 0f)
                : new Vector2(0f, Mathf.Sign(direction.y));
        }

        // OnValidate: auto-fill the config slot in the Editor.
        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            body = GetComponent<Rigidbody2D>();
            // Self-heal: RequireComponent doesn't retrofit old objects.
            if (!TryGetComponent(out state)) state = gameObject.AddComponent<PlayerStateController>();
            knockback = GetComponent<KnockbackReceiver>();
            surface = GetComponent<SurfaceContact>();
            // Character convention: no gravity, no rotation.
            body.gravityScale = 0f;
            body.freezeRotation = true;

            move = PlayerControls.Find(this, moveAction, "Player/Move");
            if (move == null)
                Debug.LogError($"{nameof(PlayerMovement)}: no Move action found. Assign one in the Inspector.", this);

            if (config == null)
                Debug.LogError($"{nameof(PlayerMovement)}: no {nameof(PlayerMovementConfig)} assigned.", this);
        }

        private void OnEnable()
        {
            // Enable() is harmless if already on. Not disabled in OnDisable: shared action.
            move?.Enable();
        }

        private void OnDisable()
        {
            moveDirection = Vector2.zero;
        }

        private void Update()
        {
            if (move == null || config == null) return;
            moveDirection = ProcessInput(move.ReadValue<Vector2>());
        }

        private void FixedUpdate()
        {
            if (config == null) return;
            // Dodge/attack/etc. own the velocity while they run.
            if (!state.CanMove) return;
            // Being shoved: let knockback play out.
            if (knockback != null && knockback.IsKnockedBack) return;

            Vector2 velocity = body.linearVelocity;
            SurfaceGrip grip = SurfaceContact.GripOf(surface); // normal floor = all 1
            Vector2 target = moveDirection * (config.MaxSpeed * state.MoveSpeedMultiplier * grip.Speed);

            // Rate choice: stopping, sharp turn, or speeding up.
            float rate;
            if (moveDirection == Vector2.zero)
                rate = config.Deceleration * grip.Stop;
            else if (velocity.sqrMagnitude > 0.01f && Vector2.Dot(velocity, target) <= 0f)
                rate = config.TurnAcceleration * grip.Turn; // dot <= 0: 90°+ turn or reverse
            else
                rate = config.Acceleration * grip.Start;

            // MoveTowards from actual velocity: smooth acceleration; restarts from zero after a wall.
            body.linearVelocity = Vector2.MoveTowards(velocity, target, rate * Time.fixedDeltaTime);
        }

        /// <summary>Raw input -> movement direction (8- or 4-way per config); updates Facing.</summary>
        private Vector2 ProcessInput(Vector2 raw)
        {
            float dz = config.InputDeadzone;
            bool hasX = Mathf.Abs(raw.x) > dz;
            bool hasY = Mathf.Abs(raw.y) > dz;

            // Newest axis wins: Right then Up turns Up; releasing Up returns Right.
            if (hasX && !hadX) lastPressedAxisIsX = true;
            if (hasY && !hadY) lastPressedAxisIsX = false;
            hadX = hasX;
            hadY = hasY;

            if (!hasX && !hasY)
            {
                inputCardinal = Vector2.zero;
                return Vector2.zero;
            }

            // Dominant axis: 4-way movement and Facing.
            bool useX;
            if (hasX && hasY)
            {
                float diff = Mathf.Abs(raw.x) - Mathf.Abs(raw.y);
                useX = Mathf.Abs(diff) > config.AxisTieThreshold ? diff > 0f : lastPressedAxisIsX;
            }
            else
            {
                useX = hasX;
            }

            Vector2 cardinal = useX ? new Vector2(Mathf.Sign(raw.x), 0f) : new Vector2(0f, Mathf.Sign(raw.y));
            inputCardinal = cardinal;
            // Facing locked during actions: no spinning mid-action.
            if (state.CanMove && !state.FacingLocked) Facing = cardinal;

            return config.AllowDiagonals ? raw.normalized : cardinal;
        }

        private void OnDrawGizmos()
        {
            // Yellow line = facing (Gizmos).
            Gizmos.color = Color.yellow;
            Vector3 center = BodyScale.PointAboveFeet(transform, 0.5f);
            Gizmos.DrawLine(center, center + (Vector3)Facing * (0.75f * BodyScale.Size(transform)));
        }
    }
}
