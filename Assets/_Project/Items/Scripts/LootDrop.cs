using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Enemies;
using GarlicGame.World;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Drops a LootTable's roll when this breaks (a WorldSignal on this object turns on) or dies (Health).
    /// Coins split into pieces, hearts and items: LootSettings. Restored-as-broken objects drop nothing;
    /// enemies made by other enemies (boss adds, splitter halves) drop nothing, so they can't be farmed.
    /// </summary>
    public class LootDrop : MonoBehaviour
    {
        [SerializeField] private LootTable table;
        [Tooltip("Item pickups land within this distance (tiles). Coins and hearts: LootSettings Pop Distance.")]
        [SerializeField, Min(0f)] private float scatter = 0.6f;

        private WorldSignal signal;
        private Health health;
        private EnemyBase enemy;
        private bool dropped;
        private readonly List<(ItemDefinition item, int count)> rolled = new List<(ItemDefinition, int)>();

        public LootTable Table => table;

        private void Awake()
        {
            signal = GetComponent<WorldSignal>();
            health = GetComponent<Health>();
            enemy = GetComponent<EnemyBase>();
        }

        private void OnEnable()
        {
            if (signal != null) signal.Changed += OnSignal;
            if (health != null) health.Died += Drop;
        }

        private void OnDisable()
        {
            if (signal != null) signal.Changed -= OnSignal;
            if (health != null) health.Died -= Drop;
        }

        private void OnSignal(WorldSignal s)
        {
            if (s.IsOn && !s.LastChangeWasInstant) Drop();
        }

        private void Drop()
        {
            if (dropped && signal != null) return; // a broken thing drops once (respawning enemies drop each time)
            dropped = true;
            if (enemy != null && enemy.SpawnedByEnemy)
            {
                GameLog.Write(LogCategory.World, $"{name} dropped nothing (spawned by another enemy)", this);
                return;
            }

            int coins = LootRules.Roll(table, () => Random.value, rolled, out bool heart);
            Vector2 at = transform.position;
            LootSettings look = LootSettings.Current;

            if (coins > 0) CoinPickup.Spawn(coins, at);
            if (heart) HealthPickup.Spawn(at);
            foreach ((ItemDefinition item, int count) in rolled)
            {
                if (!DropPlacement.TryFindLanding(at, scatter, look.LandingClearance, out Vector2 landing))
                {
                    GameLog.Write(LogCategory.World, $"{name}: {count} x {item.DisplayName} dropped over a pit, lost", this);
                    continue;
                }
                ItemPickup.Spawn(item, count, landing, look.ItemSprite, null, look.ItemSize, look.ItemColor, autoPickup: true);
            }

            GameLog.Write(LogCategory.World, $"{name} dropped {coins} coins, {rolled.Count} items{(heart ? ", a heart" : "")}" +
                (table == null ? " (no loot table)" : $" (table {table.name})"), this);
        }
    }
}
