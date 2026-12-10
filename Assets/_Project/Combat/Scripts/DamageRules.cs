using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Game-wide damage rules (Resources/DamageRules). Per-character defenses live on CombatantStats.</summary>
    [CreateAssetMenu(fileName = "DamageRules", menuName = "GarlicGame/Combat/Damage Rules")]
    public class DamageRules : ScriptableObject
    {
        public const string ResourceName = "DamageRules";

        [Tooltip("Round final damage to whole numbers.")]
        [SerializeField] private bool wholeNumberDamage = true;

        [Tooltip("Min damage per unresisted hit / tick, after armor. 0 = may reach nothing. Immune still takes 0.")]
        [SerializeField, Min(0f)] private float minimumDamage = 1f;

        public bool WholeNumberDamage => wholeNumberDamage;
        public float MinimumDamage => minimumDamage;

        private static DamageRules cached;

        // Clear static caches each Play (domain reload may be off).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => cached = null;

        /// <summary>Rules asset, or defaults.</summary>
        public static DamageRules Current
        {
            get
            {
                if (cached == null)
                {
                    cached = Resources.Load<DamageRules>(ResourceName);
                    if (cached == null)
                    {
                        cached = CreateInstance<DamageRules>();
                        cached.hideFlags = HideFlags.DontSave;
                    }
                }
                return cached;
            }
        }
    }
}
