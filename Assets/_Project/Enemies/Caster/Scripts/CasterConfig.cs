using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Caster: keeps its distance, aims (tracks, then locks), fires a slow bolt of one damage type.
    /// Bolt: blockable; a perfect guard sends it back, faster and harder.
    /// </summary>
    [CreateAssetMenu(fileName = "CasterConfig", menuName = "GarlicGame/Enemies/Caster Config")]
    public class CasterConfig : EnemyConfigBase
    {
        [Header("Spacing (tiles)")]
        [Tooltip("Backs away if the player gets closer than this.")]
        [SerializeField, Min(0f)] private float fleeRange = 3.5f;
        [Tooltip("Walks closer if the player is farther than this.")]
        [SerializeField, Min(0f)] private float preferredMaxRange = 7f;
        [Tooltip("Backing-away speed as a multiple of Move Speed.")]
        [SerializeField, Min(0f)] private float fleeSpeedMultiplier = 1.1f;

        [Header("Cast")]
        [Tooltip("Only casts when the player is within this distance (tiles).")]
        [SerializeField, Min(0f)] private float attackRange = 9f;
        [Tooltip("Time between casts (s).")]
        [SerializeField, Min(0f)] private float cooldown = 2.8f;
        [Tooltip("Aim time before the bolt leaves (s).")]
        [SerializeField, Min(0.05f)] private float windup = 0.8f;
        [Tooltip("Share of the windup spent tracking the player; the rest is locked. 1 = tracks to the end.")]
        [SerializeField, Range(0f, 1f)] private float aimTracking = 0.7f;

        [Header("Bolt")]
        [Tooltip("Tiles/s. Slow = readable.")]
        [SerializeField, Min(0.1f)] private float boltSpeed = 6f;
        [Tooltip("Hit radius (tiles).")]
        [SerializeField, Min(0.01f)] private float boltRadius = 0.25f;
        [Tooltip("Gone after this long (s).")]
        [SerializeField, Min(0.1f)] private float boltLifetime = 3f;
        [SerializeField, Min(0f)] private float boltDamage = 12f;
        [Tooltip("Knockback speed (tiles/s).")]
        [SerializeField, Min(0f)] private float boltKnockback = 5f;
        [Tooltip("Element, for resistances. Empty = untyped.")]
        [SerializeField] private DamageType boltDamageType;
        [Tooltip("Freeze-frame on a landed hit (s).")]
        [SerializeField, Min(0f)] private float hitstop = 0.05f;
        [Tooltip("Art spawned on the bolt. View only.")]
        [SerializeField] private GameObject boltArt;

        [Header("Reflect (perfect guard)")]
        [Tooltip("Perfect guard sends the bolt back at the Caster.")]
        [SerializeField] private bool perfectGuardReflects = true;
        [Tooltip("Reflected bolt speed multiplier.")]
        [SerializeField, Min(0.1f)] private float reflectSpeedMultiplier = 1.5f;
        [Tooltip("Reflected bolt damage multiplier.")]
        [SerializeField, Min(0f)] private float reflectDamageMultiplier = 2f;

        public CasterConfig()
        {
            moveSpeed = 2f;
            detectionRange = 11f;
            waitDistance = 6f;
        }

        public float FleeRange => fleeRange;
        public float PreferredMaxRange => preferredMaxRange;
        public float FleeSpeedMultiplier => fleeSpeedMultiplier;
        public float AttackRange => attackRange;
        public float Cooldown => cooldown;
        public float Windup => windup;
        public float AimTracking => aimTracking;
        public float BoltSpeed => boltSpeed;
        public float BoltRadius => boltRadius;
        public float BoltLifetime => boltLifetime;
        public float BoltDamage => boltDamage;
        public float BoltKnockback => boltKnockback;
        public DamageType BoltDamageType => boltDamageType;
        public float Hitstop => hitstop;
        public GameObject BoltArt => boltArt;
        public bool PerfectGuardReflects => perfectGuardReflects;
        public float ReflectSpeedMultiplier => reflectSpeedMultiplier;
        public float ReflectDamageMultiplier => reflectDamageMultiplier;
    }
}
