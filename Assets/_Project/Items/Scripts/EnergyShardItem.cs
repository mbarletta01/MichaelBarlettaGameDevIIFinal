using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Energy shard: a key item kept in the bag. Every few shards = more max energy (EnergyShardUpgrades).
    /// The upgrade numbers live here: one shard asset for the whole game.
    /// </summary>
    [CreateAssetMenu(fileName = "Item_EnergyShard", menuName = "GarlicGame/Items/Energy Shard")]
    public class EnergyShardItem : ItemDefinition
    {
        [Header("Upgrade")]
        [Tooltip("Shards needed for one upgrade.")]
        [SerializeField, Min(1)] private int shardsPerUpgrade = 4;
        [Tooltip("Max energy added per upgrade.")]
        [SerializeField, Min(0f)] private float energyPerUpgrade = 25f;

        public int ShardsPerUpgrade => shardsPerUpgrade;
        public float EnergyPerUpgrade => energyPerUpgrade;

        public override bool CanBeTraded => false; // progress, not loot
    }
}
