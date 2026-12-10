using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Shield: slow, blocks its front arc. Flank it, wear the guard down, or break it (BreaksGuard).
    /// Guard number, regen and break stagger: its CombatantStats (Guard header).
    /// Bashes up close; guards a nearby ally that wants protection instead of chasing.
    /// </summary>
    [CreateAssetMenu(fileName = "ShieldEnemyConfig", menuName = "GarlicGame/Enemies/Shield Config")]
    public class ShieldEnemyConfig : EnemyConfigBase
    {
        [Header("Guard")]
        [Tooltip("Total angle (degrees) in front that blocks hits.")]
        [SerializeField, Range(0f, 360f)] private float guardArc = 140f;
        [Tooltip("Knockback it still takes from a blocked hit, as a fraction.")]
        [SerializeField, Range(0f, 1f)] private float blockedKnockbackFraction = 0.2f;
        [Tooltip("Freeze-frame on a blocked hit: the clang. Breaks: CombatFeedbackConfig.")]
        [SerializeField, Min(0f)] private float blockHitstop = 0.05f;

        [Header("Positioning (tiles)")]
        [Tooltip("Stops advancing when this close to the player.")]
        [SerializeField, Min(0f)] private float approachStopDistance = 1.3f;
        [Tooltip("Ally search radius.")]
        [SerializeField, Min(0f)] private float protectSearchRadius = 6f;
        [Tooltip("Protect distance from the ally, toward the player.")]
        [SerializeField, Min(0f)] private float protectDistance = 1.5f;

        [Header("Bash")]
        [Tooltip("Bash range, inside the guard arc.")]
        [SerializeField, Min(0f)] private float bashTriggerRange = 1.6f;
        [SerializeField, Min(0f)] private float bashCooldown = 1.5f;
        [SerializeField, Min(0f)] private float bashWindup = 0.5f;
        [SerializeField, Min(0.01f)] private float bashActive = 0.12f;
        [SerializeField, Min(0f)] private float bashRecovery = 0.6f;
        [Tooltip("Hitbox length in front of the body (tiles).")]
        [SerializeField, Min(0.1f)] private float bashReach = 1.4f;
        [Tooltip("Hitbox width across the facing direction (tiles).")]
        [SerializeField, Min(0.1f)] private float bashWidth = 1.6f;
        [Tooltip("Body center to hitbox near edge, in body heights. Negative overlaps.")]
        [SerializeField] private float bashStartOffset = 0.3f;
        [SerializeField, Min(0f)] private float bashDamage = 12f;
        [SerializeField, Min(0f)] private float bashKnockback = 14f;
        [SerializeField, Min(0f)] private float bashHitstop = 0.07f;

        public float GuardArc => guardArc;
        public float BlockedKnockbackFraction => blockedKnockbackFraction;
        public float BlockHitstop => blockHitstop;
        public float ApproachStopDistance => approachStopDistance;
        public float ProtectSearchRadius => protectSearchRadius;
        public float ProtectDistance => protectDistance;
        public float BashTriggerRange => bashTriggerRange;
        public float BashCooldown => bashCooldown;
        public float BashWindup => bashWindup;
        public float BashActive => bashActive;
        public float BashRecovery => bashRecovery;
        public float BashReach => bashReach;
        public float BashWidth => bashWidth;
        public float BashStartOffset => bashStartOffset;
        public float BashDamage => bashDamage;
        public float BashKnockback => bashKnockback;
        public float BashHitstop => bashHitstop;

        public ShieldEnemyConfig()
        {
            // Slow, heavy defaults (new assets only).
            moveSpeed = 1.6f;
            turnSpeed = 90f; // slow turning is what makes flanking possible
        }
    }
}
