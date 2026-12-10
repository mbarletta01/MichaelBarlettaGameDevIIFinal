using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>A kind of floor (sticky, hot, mat...): grip numbers + optional burn. One asset per kind, shared.</summary>
    [CreateAssetMenu(fileName = "Surface_", menuName = "GarlicGame/World/Surface")]
    public class SurfaceDefinition : ScriptableObject
    {
        [Tooltip("Overlapping surfaces: higher wins (a mat on syrup).")]
        [SerializeField] private int priority;

        [Header("Player walking (× the player's movement config)")]
        [Tooltip("Speeding up. 1 = normal, 0.2 = five times slower.")]
        [SerializeField, Range(0f, 2f)] private float startGrip = 1f;
        [Tooltip("Stopping when the stick is let go. Lower = longer slide.")]
        [SerializeField, Range(0f, 2f)] private float stopGrip = 1f;
        [Tooltip("Turning / reversing. Lower = wider turns.")]
        [SerializeField, Range(0f, 2f)] private float turnGrip = 1f;
        [Tooltip("Top walking speed. 1 = normal.")]
        [SerializeField, Range(0f, 2f)] private float speedMultiplier = 1f;

        [Header("Everyone")]
        [Tooltip("Slowing after a hit. Lower = knocked further.")]
        [SerializeField, Range(0f, 2f)] private float knockbackGrip = 1f;

        [Header("Enemies")]
        [Tooltip("Enemy walking: speeding up and stopping. Lower = enemies overshoot.")]
        [SerializeField, Range(0f, 2f)] private float enemyGrip = 1f;
        [Tooltip("Enemy top walking speed. 1 = normal. Charges aren't slowed.")]
        [SerializeField, Range(0f, 2f)] private float enemySpeed = 1f;

        [Header("Hazard")]
        [Tooltip("Damage over time while standing here (e.g. a burn). Empty = harmless.")]
        [SerializeField] private DamageOverTimeConfig damageOverTime;
        [Tooltip("Re-applied this often while standing here (s). Each re-apply = +1 stack, up to its Max Stacks.")]
        [SerializeField, Min(0.05f)] private float reapplyInterval = 0.5f;

        public int Priority => priority;
        public DamageOverTimeConfig DamageOverTime => damageOverTime;
        public float ReapplyInterval => reapplyInterval;

        public SurfaceGrip Grip => new SurfaceGrip(startGrip, stopGrip, turnGrip, speedMultiplier, knockbackGrip, enemyGrip, enemySpeed);
    }
}
