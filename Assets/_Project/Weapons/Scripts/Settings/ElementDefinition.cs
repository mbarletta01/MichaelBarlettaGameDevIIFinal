using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>Burst pattern per element. Never colour alone: each element reads by its shape too.</summary>
    public enum ElementParticleShape
    {
        Rising,   // drifts up (fire)
        Burst,    // all around
        Shards,   // fast, short, all around
        Drips,    // falls down
    }

    /// <summary>
    /// An element: a found key item, kept forever. Set on any weapon in the bag (one per weapon, per player).
    /// While set, weapon hits take its Damage Type and On Hit status instead of the move's. Weapon moves only.
    /// Colour = the Damage Type's. New element = new asset, no code.
    /// </summary>
    [CreateAssetMenu(fileName = "Element", menuName = "GarlicGame/Weapons/Element")]
    public class ElementDefinition : ItemDefinition
    {
        [Header("On weapon hits")]
        [Tooltip("Replaces the move's damage type. Its colour is the element's colour.")]
        [SerializeField] private DamageType damageType;
        [Tooltip("Status on unguarded hits. Replaces the move's own. Empty = none.")]
        [SerializeField] private DamageOverTimeConfig onHitDamageOverTime;

        [Header("Hit burst (look)")]
        [Tooltip("Burst pattern. Each element a different one.")]
        [SerializeField] private ElementParticleShape particleShape = ElementParticleShape.Rising;
        [Tooltip("Particles per hit. 0 = none.")]
        [SerializeField, Min(0)] private int burstCount = 6;
        [Tooltip("Particle speed (tiles/s), min / max.")]
        [SerializeField] private Vector2 burstSpeed = new Vector2(1.5f, 3f);
        [Tooltip("Particle life (s).")]
        [SerializeField, Min(0.02f)] private float burstLifetime = 0.35f;
        [Tooltip("Particle length (tiles).")]
        [SerializeField, Min(0.01f)] private float burstSize = 0.18f;

        public DamageType DamageType => damageType;
        public DamageOverTimeConfig OnHitDamageOverTime => onHitDamageOverTime;
        public ElementParticleShape ParticleShape => particleShape;
        public int BurstCount => burstCount;
        public Vector2 BurstSpeed => burstSpeed;
        public float BurstLifetime => burstLifetime;
        public float BurstSize => burstSize;

        /// <summary>The element's colour: its Damage Type's, else the placeholder.</summary>
        public Color Color => damageType != null ? damageType.Color : PlaceholderColor;

        public override bool CanBeTraded => false; // progress, not loot
    }
}
