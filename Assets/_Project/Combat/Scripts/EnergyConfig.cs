using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Energy pool tuning, one per owner kind. Costs live in the spender's config;
    /// refills in the earner's (attack / guard). This is just the pool.
    /// </summary>
    [CreateAssetMenu(fileName = "EnergyConfig", menuName = "GarlicGame/Energy Config")]
    public class EnergyConfig : ScriptableObject
    {
        [Tooltip("Size of the pool.")]
        [SerializeField, Min(0f)] private float max = 100f;

        [Tooltip("Start fill (fraction of Max). Not saved.")]
        [SerializeField, Range(0f, 1f)] private float startFraction = 1f;

        [Tooltip("Energy regained per second while regenerating.")]
        [SerializeField, Min(0f)] private float regenPerSecond = 10f;

        [SerializeField, Min(0f)] private float outOfCombatRegenPerSecond = 10f;

        [Tooltip("Regen pause after spending (s). Hit / perfect-guard rewards still apply.")]
        [SerializeField, Min(0f)] private float regenDelay = 1f;

        public float Max => max;
        public float StartFraction => startFraction;
        public float RegenPerSecond => regenPerSecond;
        
        public float OutOfCombatRegenPerSecond => outOfCombatRegenPerSecond;
        
        public float RegenDelay => regenDelay;
    }
}
