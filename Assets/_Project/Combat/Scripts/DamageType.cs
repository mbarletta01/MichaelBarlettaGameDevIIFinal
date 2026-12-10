using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// A damage type, as an asset (name = identity). Attacks deal one (empty = untyped);
    /// CombatantStats Resistances take it. DamageCalculator combines them.
    /// </summary>
    [CreateAssetMenu(fileName = "DamageType", menuName = "GarlicGame/Combat/Damage Type")]
    public class DamageType : ScriptableObject
    {
        [Tooltip("Placeholder colour for the type. Visual only.")]
        [SerializeField] private Color color = Color.white;

        public Color Color => color;
    }
}
