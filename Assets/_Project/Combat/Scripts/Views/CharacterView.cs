using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>Has a facing direction. Views turn the art with it.</summary>
    public interface IFacing
    {
        Vector2 Facing { get; }
    }

    /// <summary>
    /// Shared character look: placeholder squash / lean / hop. Watches only.
    ///   Character (root: physics, gameplay; position = feet)
    ///     Visual   squash / lean / hop, anchored at feet; Sorting Group
    ///       Body   shape sprite at body center; turns if Turn To Face
    /// Game time: freeze-frames hold the squash.
    /// Real art goes on Body; this adds bounce on top. Others call Kick. Numbers: CharacterViewConfig.
    /// </summary>
    [DisallowMultipleComponent]
    public class CharacterView : MonoBehaviour
    {
        [SerializeField] private CharacterViewConfig config;
        [Tooltip("Squashes, leans and hops (anchored at the feet).")]
        [SerializeField] private Transform visual;
        [Tooltip("The shape. Turned to face when Turn To Face is on.")]
        [SerializeField] private Transform body;
        [Tooltip("Rotate shape to facing (pointy shapes).")]
        [SerializeField] private bool turnToFace;

        private Rigidbody2D rb;
        private IFacing facing;
        private Hurtbox hurtbox;

        private float stretch;          // + taller, - flatter
        private float stretchVelocity;
        private float lean;             // degrees
        private float hopDistance;      // tiles travelled, drives the hop cycle
        private float hop;              // current hop height (fraction of body)
        private float bodyAngle;        // degrees, for Turn To Face

        public Transform Visual => visual;
        public CharacterViewConfig Config => config;

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            rb = GetComponent<Rigidbody2D>();
            facing = GetComponent<IFacing>();
            hurtbox = GetComponentInChildren<Hurtbox>();
            if (facing != null && facing.Facing != Vector2.zero)
                bodyAngle = Mathf.Atan2(facing.Facing.y, facing.Facing.x) * Mathf.Rad2Deg;
        }

        private void OnEnable()
        {
            if (hurtbox != null) hurtbox.Hit += OnHit;
        }

        private void OnDisable()
        {
            if (hurtbox != null) hurtbox.Hit -= OnHit;
        }

        private void OnHit(HitInfo hit)
        {
            if (config != null && !hit.NoHitstun) Kick(config.HitKick);
        }

        /// <summary>Bump the squash spring: positive = stretch, negative = squash.</summary>
        public void Kick(float amount) => stretchVelocity += amount;

        private void LateUpdate()
        {
            if (config == null || visual == null) return;
            float dt = Time.deltaTime; // game time: freezes with hitstop
            if (dt <= 0f) return;

            Vector2 velocity = rb != null ? rb.linearVelocity : Vector2.zero;
            UpdateSpring(dt);
            UpdateLean(velocity, dt);
            UpdateHop(velocity, dt);

            visual.localScale = new Vector3(1f - stretch * 0.5f, 1f + stretch, 1f); // flatter = wider (keeps the volume)
            visual.localPosition = new Vector3(0f, hop, 0f);
            visual.localRotation = Quaternion.Euler(0f, 0f, lean);

            if (turnToFace && body != null) UpdateTurn(dt);
        }

        private void UpdateSpring(float dt)
        {
            // Damped spring back to 0. Substeps keep it stable.
            float step = Mathf.Min(dt, 1f / 60f);
            for (float t = 0f; t < dt; t += step)
            {
                float h = Mathf.Min(step, dt - t);
                stretchVelocity += (-config.SpringStiffness * stretch - config.SpringDamping * stretchVelocity) * h;
                stretch += stretchVelocity * h;
            }
            stretch = Mathf.Clamp(stretch, -config.MaxStretch, config.MaxStretch);
        }

        private void UpdateLean(Vector2 velocity, float dt)
        {
            // Lean into sideways movement.
            float target = -Mathf.Clamp(velocity.x / config.LeanFullSpeed, -1f, 1f) * config.LeanAngle;
            lean = Mathf.Lerp(lean, target, 1f - Mathf.Exp(-config.LeanResponse * dt));
        }

        private void UpdateHop(Vector2 velocity, float dt)
        {
            float speed = velocity.magnitude;
            if (speed >= config.MinMoveSpeed)
            {
                // |sin| = hops, tied to distance.
                hopDistance += speed * dt;
                hop = Mathf.Abs(Mathf.Sin(hopDistance * config.HopsPerTile * Mathf.PI)) * config.HopHeight;
            }
            else
            {
                hop = Mathf.MoveTowards(hop, 0f, config.HopHeight * 8f * dt); // settle quickly when stopping
                hopDistance = 0f;
            }
        }

        private void UpdateTurn(float dt)
        {
            if (facing == null || facing.Facing == Vector2.zero) return;
            float target = Mathf.Atan2(facing.Facing.y, facing.Facing.x) * Mathf.Rad2Deg;
            bodyAngle = config.TurnSpeed > 0f ? Mathf.MoveTowardsAngle(bodyAngle, target, config.TurnSpeed * dt) : target;
            body.localRotation = Quaternion.Euler(0f, 0f, bodyAngle);
        }
    }
}
