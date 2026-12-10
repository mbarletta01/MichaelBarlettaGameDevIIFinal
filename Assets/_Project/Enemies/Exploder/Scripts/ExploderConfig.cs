using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Exploder: squishy, fast, blows up.
    ///   - Near the player: fuse + ring, then explodes. Dodge out.
    ///   - Hit: flies with a short fuse; explodes early on touching enemies.
    ///   - Killed: explodes shortly after, where it died.
    ///   - Caught in a blast: chain reaction.
    /// Flight distance = CombatantStats knockback. Explosion = BlastConfig.
    /// </summary>
    [CreateAssetMenu(fileName = "ExploderConfig", menuName = "GarlicGame/Enemies/Exploder Config")]
    public class ExploderConfig : EnemyConfigBase
    {
        [Header("Spawn")]
        [Tooltip("Idle after appearing (s).")]
        [SerializeField, Min(0f)] private float wakeUpDelay = 0.4f;

        [Header("Proximity Fuse")]
        [Tooltip("Fuse trigger distance (tiles). Smaller than the blast radius = must back off.")]
        [SerializeField, Min(0f)] private float proximityRange = 1.4f;
        [Tooltip("Fuse to explosion (s). Reaction window.")]
        [SerializeField, Min(0f)] private float proximityFuse = 0.7f;
        [Tooltip("Creep speed while fused (fraction of Move Speed). 0 = stops.")]
        [SerializeField, Min(0f)] private float fuseMoveSpeedMultiplier = 0.4f;

        [Header("Hit Fuse (batting it away)")]
        [Tooltip("Fuse after surviving a hit (s). Fuses only get shorter.")]
        [SerializeField, Min(0f)] private float hitFuse = 0.9f;
        [Tooltip("Death-to-explosion delay (s).")]
        [SerializeField, Min(0f)] private float deathDelay = 0.15f;

        [Header("Contact (while launched)")]
        [Tooltip("After a hit, touching an enemy sets it off.")]
        [SerializeField] private bool contactDetonation = true;
        [Tooltip("Touch distance (tiles, from body center).")]
        [SerializeField, Min(0f)] private float contactRadius = 0.6f;
        [Tooltip("Contact ignored after a hit (s), so batting it out of a pack is safe.")]
        [SerializeField, Min(0f)] private float contactGrace = 0.12f;

        [Header("Explosion")]
        [Tooltip("Radius, damage, knockback, guard, chain delay.")]
        [SerializeField] private BlastConfig blast;

        [Header("Fuse Warning (blinking ring)")]
        [Tooltip("Seconds per blink when the fuse has just started.")]
        [SerializeField, Min(0.01f)] private float blinkPeriodAtStart = 0.25f;
        [Tooltip("Seconds per blink right before it goes off.")]
        [SerializeField, Min(0.01f)] private float blinkPeriodAtEnd = 0.06f;

        public ExploderConfig()
        {
            moveSpeed = 3.6f;
            acceleration = 18f;
            turnSpeed = 720f;
            detectionRange = 14f;
            noticeDelay = 0f; // already has Wake Up Delay
            waitDistance = 4.5f;
        }

        /// <summary>Seconds per blink at fuse progress (0..1). Exponential: keeps accelerating like bomb beeps.</summary>
        public float BlinkPeriodAt(float progress) =>
            blinkPeriodAtStart * Mathf.Pow(blinkPeriodAtEnd / blinkPeriodAtStart, Mathf.Clamp01(progress));

        public float WakeUpDelay => wakeUpDelay;
        public float ProximityRange => proximityRange;
        public float ProximityFuse => proximityFuse;
        public float FuseMoveSpeedMultiplier => fuseMoveSpeedMultiplier;
        public float HitFuse => hitFuse;
        public float DeathDelay => deathDelay;
        public bool ContactDetonation => contactDetonation;
        public float ContactRadius => contactRadius;
        public float ContactGrace => contactGrace;
        public BlastConfig Blast => blast;
    }
}
