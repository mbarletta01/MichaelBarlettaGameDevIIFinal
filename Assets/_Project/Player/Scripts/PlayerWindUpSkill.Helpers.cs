using GarlicGame.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GarlicGame.Player
{
    // PlayerWindUpSkill, HELPERS: targets, body geometry, aim, energy, invulnerability, self-damage, result events.
    // The flow: PlayerWindUpSkill.cs.
    public abstract partial class PlayerWindUpSkill
    {
        // ---------- Teams and targets ----------

        protected Team OwnTeam => ownHurtbox != null ? ownHurtbox.Team : Team.Player;

        /// <summary>Hittable: living Hurtbox, other team, has a collider.</summary>
        public bool IsTargetable(Hurtbox h) =>
            h != null && h.isActiveAndEnabled && h.Team != OwnTeam && h.Collider != null && h.Collider.enabled &&
            (h.Health == null || !h.Health.IsDead);

        /// <summary>May a skill auto-pick this? Enemies yes; world objects via IAutoTargetRules. Touch hits are separate.</summary>
        public bool CanBeAutoTargeted(Hurtbox h) =>
            h != null && (!h.TryGetComponent(out IAutoTargetRules rules) || rules.CanBeAutoTargeted);

        /// <summary>Once per chain (switches). IAutoTargetRules.OncePerChain.</summary>
        public bool IsOncePerChain(Hurtbox h) =>
            h != null && h.TryGetComponent(out IAutoTargetRules rules) && rules.OncePerChain;

        // ---------- Body geometry ----------

        public Vector2 FeetCenter => bodyCollider != null ? CenterOf(bodyCollider) : (Vector2)transform.position;
        /// <summary>The solid feet collider, for views measuring contact. May be null.</summary>
        public Collider2D BodyCollider => bodyCollider;
        public Vector2 BodyCenter => BodyScale.PointAboveFeet(transform, bodyCenterHeight);
        public Vector3 OverHead => transform.position + Vector3.up * (BodyScale.Size(transform) + 0.3f);

        /// <summary>Feet collider radius (casts use it).</summary>
        protected float BodyRadius
        {
            get
            {
                if (bodyCollider is CircleCollider2D circle) return circle.radius * BodyScale.Size(transform);
                return bodyCollider != null ? Mathf.Min(bodyCollider.bounds.extents.x, bodyCollider.bounds.extents.y) : 0.4f;
            }
        }

        /// <summary>Collider centre. Not simulated (just died): its position.</summary>
        public static Vector2 CenterOf(Collider2D c)
        {
            Bounds b = c.bounds;
            return b.size.sqrMagnitude > 0f ? (Vector2)b.center : (Vector2)c.transform.position;
        }

        public static float ExtentOf(Collider2D c) => c != null ? Mathf.Max(c.bounds.extents.x, c.bounds.extents.y) : 0f;

        /// <summary>Outline gap. Negative = overlapping.</summary>
        protected static float EdgeDistance(Collider2D a, Collider2D b)
        {
            if (a == null || b == null) return float.MaxValue;
            if (a == b) return 0f; // the same collider: Unity throws instead of answering, and there's no gap anyway
            ColliderDistance2D d = a.Distance(b);
            return d.isValid ? d.distance : Vector2.Distance(CenterOf(a), CenterOf(b));
        }

        // ---------- Aiming ----------

        /// <summary>Current aim, after launch too: cursor, else aim stick, else held direction. Zero = none.</summary>
        protected Vector2 LiveAim()
        {
            if (aimWithMouse && AimInput.TryGetCursorWorld(skill, out Vector2 cursor))
            {
                Vector2 toCursor = cursor - FeetCenter;
                if (toCursor.sqrMagnitude > 0.01f) return toCursor.normalized;
            }
            if (AimInput.TryGetStick(aimStick, out Vector2 stick)) return stick;
            return movement.MoveDirection != Vector2.zero ? movement.MoveDirection.normalized : Vector2.zero;
        }

        // ---------- Energy and protection ----------

        protected bool CanAfford(float cost) => energy == null || energy.CanAfford(cost);
        protected bool TrySpend(float cost) => energy == null || energy.TrySpend(cost);

        protected void SetInvulnerable(bool value)
        {
            if (invulnerable == value) return;
            invulnerable = value;
            state.SetInvulnerable(this, value);
        }

        /// <summary>Self-damage (missed timing) via our Hurtbox. No hitstun / knockback: the stumble is the stun.</summary>
        protected void HurtSelf(float damage)
        {
            if (damage <= 0f || ownHurtbox == null) return;
            ownHurtbox.TryReceiveHit(new HitInfo
            {
                Damage = damage,
                // Other team + no Source, or our own Hurtbox would ignore it.
                AttackerTeam = OwnTeam == Team.Player ? Team.Enemy : Team.Player,
                Origin = transform.position,
                Unblockable = true,
                NoHitstun = true,
                IgnoresInvulnerability = true,
            });
        }

        // ---------- Feedback (views show it) ----------

        /// <summary>Text over your head. Kind sets colour / size.</summary>
        protected void ShowResult(string text, ResultKind kind = ResultKind.Plain) =>
            SafeEvent.Raise(ResultShown, text, kind, this);

        /// <summary>Timed press counted at `at`: ring flash, burst.</summary>
        protected void AnnounceTimedPress(ResultKind kind, Vector2 at) =>
            SafeEvent.Raise(TimedPressCounted, kind, at, this);
    }
}
