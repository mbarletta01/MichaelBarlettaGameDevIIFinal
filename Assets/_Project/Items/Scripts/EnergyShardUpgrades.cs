using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// On the player: shards in the bag raise max energy (rules: EnergyShardRules, numbers: the shard item).
    /// A new upgrade during play refills energy and shows a notice. Nothing extra saved: the bag is.
    /// </summary>
    [RequireComponent(typeof(Energy), typeof(PlayerInventory))]
    public class EnergyShardUpgrades : MonoBehaviour, IMaxEnergyBonus, IDebugInfo
    {
        private Energy energy;
        private PlayerInventory inventory;
        private InventoryModel bag;
        private EnergyShardItem shardKind; // the first shard asset seen: holds the upgrade numbers
        private int shards;
        private int upgrades;

        public float MaxEnergyBonus => shardKind != null
            ? EnergyShardRules.MaxEnergyBonus(shards, shardKind.ShardsPerUpgrade, shardKind.EnergyPerUpgrade) : 0f;

        private void Awake()
        {
            energy = GetComponent<Energy>();
            inventory = GetComponent<PlayerInventory>();
        }

        private void Start()
        {
            bag = inventory.Items;
            if (bag != null) bag.Changed += Recount;
            Recount();
            energy.Refill(); // start the room full at the upgraded max
        }

        private void OnDestroy()
        {
            if (bag != null) bag.Changed -= Recount;
        }

        private void Recount()
        {
            int count = 0;
            foreach (ItemStack stack in bag.Slots)
            {
                if (!(stack.Item is EnergyShardItem shard)) continue;
                if (shardKind == null) shardKind = shard;
                count += stack.Count;
            }
            shards = count;
            if (shardKind == null) return;

            int now = EnergyShardRules.Upgrades(shards, shardKind.ShardsPerUpgrade);
            bool gained = now > upgrades && Time.timeSinceLevelLoad > 0.1f; // at load: no fanfare
            upgrades = now;
            GameLog.Write(LogCategory.Energy, $"{name}: {shards} energy shards = {upgrades} upgrades, +{MaxEnergyBonus:0} max energy", this);
            if (!gained) return;
            energy.Refill();
            GameSession.Instance.ShowNotice($"Max energy up! (+{shardKind.EnergyPerUpgrade:0})");
        }

        public string DebugTitle => "Energy shards";

        public void AppendDebugInfo(StringBuilder into)
        {
            int per = shardKind != null ? shardKind.ShardsPerUpgrade : 0;
            into.Append("shards: ").Append(shards).Append("   upgrades: ").Append(upgrades)
                .Append("   next: ").Append(EnergyShardRules.TowardNext(shards, per)).Append('/').Append(per)
                .Append("   bonus +").AppendLine(MaxEnergyBonus.ToString("0"));
        }
    }
}
