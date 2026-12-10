using GarlicGame.Data;
using GarlicGame.World;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Knockback and stun.
    ///   Hit:          shove, slide to a stop, hitstun.
    ///   Block:        reduced shove, no stun.
    ///   Push / Stun:  same without a hit.
    /// Only exposes IsKnockedBack / IsStunned; movement and AI respect them. Numbers: CombatantStats.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class KnockbackReceiver : MonoBehaviour
    {
        [Tooltip("Found on this object or children if left empty.")]
        [SerializeField] private Hurtbox hurtbox;

        private Rigidbody2D body;
        private Health health;
        private SurfaceContact surface; // optional: floor grip (sticky stops sooner)
        private Vector2 knockbackVelocity;
        private float stunRemaining;
        private float stunImmuneUntil;

        public bool IsKnockedBack => knockbackVelocity.sqrMagnitude > 0.0001f;
        public bool IsStunned => stunRemaining > 0f;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            if (hurtbox == null) hurtbox = GetComponentInChildren<Hurtbox>();
            // Not hurtbox.Health: may not be set yet.
            health = GetComponentInParent<Health>();
            surface = GetComponent<SurfaceContact>();
        }

        private void OnEnable()
        {
            if (hurtbox == null) return;
            hurtbox.Hit += OnHit;
            hurtbox.Blocked += OnBlocked;
        }

        private void OnDisable()
        {
            if (hurtbox == null) return;
            hurtbox.Hit -= OnHit;
            hurtbox.Blocked -= OnBlocked;
        }

        private void OnHit(HitInfo hit)
        {
            ApplyKnockback(hit);
            if (hit.NoHitstun) return;
            CombatantStats stats = health != null ? health.Stats : null;
            float normal = stats != null ? stats.HitstunDuration : 0f;
            // Bigger hits stun longer. Immunity window still applies.
            float size = ImpactSettings.Current.HitstunMultiplier(hit.Damage);
            if (normal > 0f)
                GameLog.Write(LogCategory.Hits, $"{name} hitstun {normal:0.00}s × {size:0.00} = {normal * size:0.00}s", this);
            Stun(normal * size);
        }

        private void OnBlocked(HitInfo hit, bool perfect)
        {
            if (!perfect) ApplyKnockback(hit);
        }

        /// <summary>Shove without a hit (wall recoil).</summary>
        public void Push(Vector2 velocity)
        {
            knockbackVelocity = velocity;
            body.linearVelocity = velocity;
        }

        /// <summary>Clear knockback, stun and immunity (respawn / reset).</summary>
        public void Clear()
        {
            knockbackVelocity = Vector2.zero;
            stunRemaining = 0f;
            stunImmuneUntil = 0f;
        }

        /// <summary>
        /// Stun. Normal hits respect the immunity window (no stun-lock).
        /// Skill rewards (perfect guard, guard break, wall crash) pass ignoreImmunity.
        /// </summary>
        public void Stun(float seconds, bool ignoreImmunity = false)
        {
            if (seconds <= 0f) return;
            if (!ignoreImmunity && Time.time < stunImmuneUntil) return;

            stunRemaining = Mathf.Max(stunRemaining, seconds);

            CombatantStats stats = health != null ? health.Stats : null;
            float immunity = stats != null ? stats.StunImmunityAfterStun : 0f;
            // Window starts when the stun ends.
            stunImmuneUntil = Time.time + seconds + immunity;
        }

        private void ApplyKnockback(HitInfo hit)
        {
            CombatantStats stats = health != null ? health.Stats : null;
            // Target weight x hit size.
            float weight = stats != null ? stats.KnockbackMultiplier : 1f;
            float size = ImpactSettings.Current.KnockbackMultiplier(hit.Damage);
            float speed = hit.KnockbackSpeed * weight * size;
            if (speed <= 0f) return; // e.g. damage ticks: don't cancel movement

            GameLog.Write(LogCategory.Hits,
                $"{name} knockback {hit.KnockbackSpeed:0.#} × weight {weight:0.##} × hit size {size:0.00} = {speed:0.#} tiles/s", this);
            knockbackVelocity = hit.KnockbackDirection * speed;
            body.linearVelocity = knockbackVelocity;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (stunRemaining > 0f) stunRemaining -= dt;
            if (!IsKnockedBack) return;

            CombatantStats stats = health != null ? health.Stats : null;
            float decel = (stats != null ? stats.KnockbackDeceleration : 40f) * SurfaceContact.GripOf(surface).Knockback;

            // Read back velocity so walls stop the slide.
            Vector2 current = body.linearVelocity;
            if (Vector2.Dot(current, knockbackVelocity) <= 0f) current = Vector2.zero;
            knockbackVelocity = Vector2.MoveTowards(current, Vector2.zero, decel * dt);
            body.linearVelocity = knockbackVelocity;
        }
    }
}
