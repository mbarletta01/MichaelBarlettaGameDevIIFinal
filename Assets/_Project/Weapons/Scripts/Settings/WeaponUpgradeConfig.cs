using System.Collections.Generic;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>Weapon upgrades, shared by every weapon: which material, how much per tier step. One asset.</summary>
    [CreateAssetMenu(fileName = "WeaponUpgrades", menuName = "GarlicGame/Weapons/Weapon Upgrade Config")]
    public class WeaponUpgradeConfig : ScriptableObject
    {
        [Tooltip("The upgrade material item. Hand-placed in the world, never sold or dropped.")]
        [SerializeField] private ItemDefinition material;
        [Tooltip("Material per step: [0] = tier 1 -> 2, [1] = 2 -> 3. Short list: last entry repeats.")]
        [SerializeField] private List<int> costPerStep = new List<int> { 3, 5 };

        public ItemDefinition Material => material;
        public IReadOnlyList<int> CostPerStep => costPerStep;

        /// <summary>Material to go from `tier` to the next.</summary>
        public int CostToNext(int tier) => WeaponUpgradeRules.CostToNext(costPerStep, tier);
    }
}
