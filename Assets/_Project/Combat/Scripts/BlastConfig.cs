using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// One kind of explosion (Blast.Spawn), separate from its cause so sources can share it.
    /// Neutral: hurts player and enemies alike, separate damage for each.
    /// </summary>
    [CreateAssetMenu(fileName = "BlastConfig", menuName = "GarlicGame/Combat/Blast Config")]
    public class BlastConfig : ScriptableObject
    {
        [Header("Area")]
        [Tooltip("Radius in tiles, measured from the blast center.")]
        [SerializeField, Min(0.1f)] private float radius = 1.75f;

        [Header("Damage")]
        [Tooltip("Damage to the player. 0 = doesn't affect the player at all.")]
        [SerializeField, Min(0f)] private float playerDamage = 18f;
        [Tooltip("Damage to enemies (incl. boss). 0 = no effect on enemies.")]
        [SerializeField, Min(0f)] private float enemyDamage = 30f;
        [Tooltip("Outward knockback speed, before resistance.")]
        [SerializeField, Min(0f)] private float knockbackSpeed = 12f;
        [Tooltip("Hitstop when the blast hits the player.")]
        [SerializeField, Min(0f)] private float hitstop = 0.06f;
        [Tooltip("For resistances. Empty = untyped.")]
        [SerializeField] private DamageType damageType;
        [Tooltip("Optional DoT on everything caught unguarded. Empty = none.")]
        [SerializeField] private DamageOverTimeConfig onHitDamageOverTime;

        [Header("Guards")]
        [Tooltip("Unblockable; dodge only.")]
        [SerializeField] private bool unblockable;
        [Tooltip("Breaks enemy shields facing the blast.")]
        [SerializeField] private bool breaksGuard = true;

        [Header("Chain Reactions")]
        [Tooltip("Delay before caught detonatables go off (s). Small = together; bigger = ripple.")]
        [SerializeField, Min(0f)] private float chainDelay = 0.12f;
        // Look: GroundWarningStyle (Explosion colour, flash time).

        public float Radius => radius;
        public float PlayerDamage => playerDamage;
        public float EnemyDamage => enemyDamage;
        public float KnockbackSpeed => knockbackSpeed;
        public float Hitstop => hitstop;
        public DamageType DamageType => damageType;
        public DamageOverTimeConfig OnHitDamageOverTime => onHitDamageOverTime;
        public bool Unblockable => unblockable;
        public bool BreaksGuard => breaksGuard;
        public float ChainDelay => chainDelay;
    }
}
