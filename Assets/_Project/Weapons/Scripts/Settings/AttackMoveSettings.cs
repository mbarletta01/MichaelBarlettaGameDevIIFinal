using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>
    /// Numbers every attack move shares: hit, timeline, chaining / cancels. One asset per move.
    /// New kind = settings subclass + runtime move (CreateMove).
    /// Windup -> active -> recovery (game s). Light on tap; charged (ChargedMoveSettings) on hold.
    /// </summary>
    public abstract class AttackMoveSettings : ScriptableObject
    {
        [Header("Damage")]
        [SerializeField, Min(0f)] private float damage = 10f;
        [Tooltip("Knockback speed (tiles/s), before target multiplier.")]
        [SerializeField, Min(0f)] private float knockbackSpeed = 8f;
        [Tooltip("0 = along the attack; 1 = away from you.")]
        [SerializeField, Range(0f, 1f)] private float knockbackAwayFromAttacker = 0f;
        [Tooltip("Freeze-frame per move (real s). Scaled by hit size.")]
        [SerializeField, Min(0f)] private float hitstop = 0.06f;
        [Tooltip("Guard worn off a blocking enemy per blocked hit. Charged moves: at minimum charge.")]
        [SerializeField, Min(0f)] private float guardDamage = 10f;

        [Header("Damage Type")]
        [Tooltip("For resistances. Empty = untyped.")]
        [SerializeField] private DamageType damageType;
        [Tooltip("Optional DoT on unguarded hits. Empty = none.")]
        [SerializeField] private DamageOverTimeConfig onHitDamageOverTime;
        [Tooltip("Attack tag for world objects. Empty = untagged.")]
        [SerializeField] private AttackTag attackTag;

        [Header("Timing (seconds)")]
        [SerializeField, Min(0f)] private float windup = 0.06f;
        [SerializeField, Min(0.01f)] private float active = 0.08f;
        [SerializeField, Min(0f)] private float recovery = 0.2f;
        [Tooltip("How fast you slide to a stop during recovery (tiles/sec²).")]
        [SerializeField, Min(0f)] private float recoveryDeceleration = 60f;

        [Header("Moving while attacking")]
        [Tooltip("Walk speed during the move (fraction). 0 = move owns movement (dashing heavies).")]
        [SerializeField, Range(0f, 1f)] private float walkSpeedWhileAttacking = 0f;
        [Tooltip("Walk-off point in recovery (s). Negative = never.")]
        [SerializeField] private float moveCancelsRecoveryAfter = -1f;

        [Header("Aim assist (this move only)")]
        [Tooltip("Aim assist range for this move (tiles). 0 = Attack Input's.")]
        [SerializeField, Min(0f)] private float assistRange = 0f;
        [Tooltip("Aim assist angle for this move (deg). 0 = Attack Input's.")]
        [SerializeField, Range(0f, 90f)] private float assistAngle = 0f;

        [Header("Cancels")]
        [Tooltip("Combo chain point in recovery (s). 0 = immediate.")]
        [SerializeField, Min(0f)] private float chainAfter = 0.05f;
        [Tooltip("Can a dodge interrupt the recovery?")]
        [SerializeField] private bool dodgeCancelsRecovery = true;
        [Tooltip("Seconds into recovery before a dodge can cancel it.")]
        [SerializeField, Min(0f)] private float dodgeCancelAfter = 0f;
        [Tooltip("Can a skill (ricochet, pinball...) interrupt the recovery?")]
        [SerializeField] private bool skillCancelsRecovery = true;
        [Tooltip("Seconds into recovery before a skill can cancel it.")]
        [SerializeField, Min(0f)] private float skillCancelAfter = 0f;

        [Header("Energy")]
        [Tooltip("Energy per fighter hit (unguarded only).")]
        [SerializeField, Min(0f)] private float energyOnHit = 4f;

        public float Damage => damage;
        public float KnockbackSpeed => knockbackSpeed;
        public float KnockbackAwayFromAttacker => knockbackAwayFromAttacker;
        public float Hitstop => hitstop;
        public DamageType DamageType => damageType;
        public DamageOverTimeConfig OnHitDamageOverTime => onHitDamageOverTime;
        public AttackTag AttackTag => attackTag;
        public float Windup => windup;
        public float Active => active;
        public float Recovery => recovery;
        public float RecoveryDeceleration => recoveryDeceleration;
        public float WalkSpeedWhileAttacking => walkSpeedWhileAttacking;
        public float MoveCancelsRecoveryAfter => moveCancelsRecoveryAfter;
        /// <summary>This move's assist reach / angle, or `fallback` if 0.</summary>
        public float AssistRangeOr(float fallback) => assistRange > 0f ? assistRange : fallback;
        public float AssistAngleOr(float fallback) => assistAngle > 0f ? assistAngle : fallback;
        public float ChainAfter => chainAfter;
        public bool DodgeCancelsRecovery => dodgeCancelsRecovery;
        public float DodgeCancelAfter => dodgeCancelAfter;
        public bool SkillCancelsRecovery => skillCancelsRecovery;
        public float SkillCancelAfter => skillCancelAfter;
        public float EnergyOnHit => energyOnHit;

        public float GuardDamage => guardDamage;

        /// <summary>Damage at power (0..1). Light ignores power.</summary>
        public virtual float DamageFor(float power) => damage;

        /// <summary>Guard damage at power (0..1). Light ignores power.</summary>
        public virtual float GuardDamageFor(float power) => guardDamage;

        /// <summary>Breaks guards outright at this power. Lights never do.</summary>
        public virtual bool BreaksGuardAt(float power) => false;

        /// <summary>Knockback at this power (0..1).</summary>
        public virtual float KnockbackFor(float power) => knockbackSpeed;

        /// <summary>Runtime move for these numbers (one per player).</summary>
        public abstract AttackMove CreateMove(AttackContext context);
    }
}
