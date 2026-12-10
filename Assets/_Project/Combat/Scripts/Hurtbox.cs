using System;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Marks a collider hittable; every hit goes through TryReceiveHit.
    /// On the collider's object, or a child trigger for a different hit area.
    ///   1. Ignore?    own attack, same team, invulnerable, dead
    ///   2. Guard?     IHitInterceptor may reduce the hit
    ///   3. Damage     Health (DamageCalculator); maybe leave a DoT
    ///   4. Announce   Hit / Blocked events
    /// Reactions (flash, knockback, stun) are separate listeners.
    /// </summary>
    public class Hurtbox : MonoBehaviour
    {
        [SerializeField] private Team team = Team.Enemy;
        [Tooltip("Found in parents if left empty.")]
        [SerializeField] private Health health;
        [Tooltip("Collider for shape maths. Empty = first collider on this object.")]
        [SerializeField] private Collider2D shapeCollider;

        public Team Team => team;
        public Health Health => health;

        /// <summary>This hurtbox's collider, for shape maths.</summary>
        public Collider2D Collider { get; private set; }

        /// <summary>Unguarded hit landed (after damage).</summary>
        public event Action<HitInfo> Hit;

        /// <summary>Guarded hit. bool = perfect. HitInfo already reduced.</summary>
        public event Action<HitInfo, bool> Blocked;

        /// <summary>Hit / Blocked for every hurtbox. Presentation only.</summary>
        public static event Action<Hurtbox, HitInfo> AnyHit;
        public static event Action<Hurtbox, HitInfo, bool> AnyBlocked;

        private IInvulnerable invulnerable;
        private IHitInterceptor interceptor;
        private DamageOverTimeReceiver damageOverTime; // added on first use, see GetOrAddDamageOverTime

        // CombatTarget = player: force Player team (Hurtbox defaults to Enemy).
        private void OnValidate()
        {
            if (team != Team.Player && GetComponentInParent<CombatTarget>() != null) team = Team.Player;
        }

        private void Awake()
        {
            if (GetComponentInParent<CombatTarget>() != null) team = Team.Player;
            if (health == null) health = GetComponentInParent<Health>();
            Collider = shapeCollider != null ? shapeCollider : GetComponent<Collider2D>(); // set when several on one object
            invulnerable = GetComponentInParent<IInvulnerable>();
            interceptor = GetComponentInParent<IHitInterceptor>();
        }

        public HitOutcome TryReceiveHit(HitInfo hit)
        {
            if (hit.Source != null && (hit.Source == gameObject || (health != null && hit.Source == health.gameObject)))
                return HitOutcome.Ignored; // never hit yourself (matters for friendly-fire attacks)
            if (hit.AttackerTeam == team && !hit.HitsAllies) return HitOutcome.Ignored;
            if (!hit.IgnoresInvulnerability && invulnerable != null && invulnerable.IsInvulnerable) return HitOutcome.Ignored;
            if (health != null && health.IsDead) return HitOutcome.Ignored;

            HitOutcome outcome = interceptor != null ? interceptor.Intercept(ref hit) : HitOutcome.Hit;
            if (GameLog.IsOn(LogCategory.Hits))
                GameLog.Write(LogCategory.Hits,
                    $"{(hit.Source != null ? hit.Source.name : hit.AttackerTeam.ToString())} -> {name}: {outcome}, " +
                    $"{hit.Damage:0.#} dmg, knockback {hit.KnockbackSpeed:0.#}" +
                    (hit.BreaksGuard ? ", breaks guard" : "") + (hit.Unblockable ? ", unblockable" : ""), this);

            switch (outcome)
            {
                case HitOutcome.Hit:
                    if (health != null) health.ApplyDamage(hit);
                    // Unguarded hits may leave a DoT.
                    ApplyDamageOverTime(hit.ApplyDamageOverTime, hit.AttackerTeam);
                    SafeEvent.Raise(Hit, hit, this);
                    SafeEvent.Raise(AnyHit, this, hit, this);
                    break;

                case HitOutcome.Blocked:
                    if (health != null && hit.Damage > 0f) health.ApplyDamage(hit); // chip damage
                    SafeEvent.Raise(Blocked, hit, false, this);
                    SafeEvent.Raise(AnyBlocked, this, hit, false, this);
                    break;

                case HitOutcome.PerfectBlocked:
                    SafeEvent.Raise(Blocked, hit, true, this);
                    SafeEvent.Raise(AnyBlocked, this, hit, true, this);
                    break;
            }
            return outcome;
        }

        /// <summary>
        /// Start / refresh a DoT without a hit (hot floors). Skipped if dead or immune to its type.
        /// No hit events: no flash, sound or hitstop.
        /// </summary>
        public void ApplyDamageOverTime(DamageOverTimeConfig dot, Team attackerTeam)
        {
            if (dot == null || (health != null && health.IsDead)) return;
            if (health != null && health.Stats != null && health.Stats.IsImmuneTo(dot.DamageType)) return;
            GetOrAddDamageOverTime().Apply(dot, attackerTeam);
        }

        /// <summary>Stacks of this DoT on me (0 = none).</summary>
        public int DamageOverTimeStacks(DamageOverTimeConfig dot) => damageOverTime != null ? damageOverTime.StacksOf(dot) : 0;

        // Added on first use.
        private DamageOverTimeReceiver GetOrAddDamageOverTime()
        {
            if (damageOverTime == null && !TryGetComponent(out damageOverTime))
                damageOverTime = gameObject.AddComponent<DamageOverTimeReceiver>();
            return damageOverTime;
        }
    }
}
