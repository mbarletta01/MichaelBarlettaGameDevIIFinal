using System;
using System.Collections.Generic;

namespace GarlicGame.Data
{
    /// <summary>Rolls a LootTable. `random` returns 0..1 (UnityEngine.Random.value in game, fixed in tests).</summary>
    public static class LootRules
    {
        /// <summary>Fills `items` with what dropped; returns the coins.</summary>
        public static int Roll(LootTable table, Func<float> random, List<(ItemDefinition item, int count)> items) =>
            Roll(table, random, items, out _);

        /// <summary>Fills `items`; returns the coins; `heart` = a heart drops too.</summary>
        /// <remarks>Roll order: coin chance, coin amount, each item, heart. Heart is last so old tables roll the same.</remarks>
        public static int Roll(LootTable table, Func<float> random, List<(ItemDefinition item, int count)> items, out bool heart)
        {
            items.Clear();
            heart = false;
            if (table == null) return 0;

            int coins = 0;
            if (random() < table.CoinChance)
            {
                int min = Math.Max(0, Math.Min(table.CoinRange.x, table.CoinRange.y));
                int max = Math.Max(min, Math.Max(table.CoinRange.x, table.CoinRange.y));
                coins = min + (int)Math.Floor(random() * (max - min + 1));
                if (coins > max) coins = max; // random() == 1
            }

            foreach (LootTable.Entry entry in table.Items)
                if (entry.Item != null && random() < entry.Chance) items.Add((entry.Item, Math.Max(1, entry.Count)));

            if (table.HeartChance > 0f) heart = random() < table.HeartChance;
            return coins;
        }
    }
}
