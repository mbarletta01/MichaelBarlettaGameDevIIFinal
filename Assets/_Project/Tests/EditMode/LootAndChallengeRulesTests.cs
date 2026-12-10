using System.Collections.Generic;
using GarlicGame.Data;
using GarlicGame.World;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>LootRules (drops) and ChallengeRules (race times, rewards).</summary>
    public class LootAndChallengeRulesTests
    {
        private static LootTable Table(float coinChance, Vector2Int coins, params LootTable.Entry[] items)
        {
            var table = ScriptableObject.CreateInstance<LootTable>();
            // Private fields: set the way the Inspector does.
            var so = new UnityEditor.SerializedObject(table);
            so.FindProperty("coinChance").floatValue = coinChance;
            so.FindProperty("coinRange").vector2IntValue = coins;
            var list = so.FindProperty("items");
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                var e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("Item").objectReferenceValue = items[i].Item;
                e.FindPropertyRelative("Count").intValue = items[i].Count;
                e.FindPropertyRelative("Chance").floatValue = items[i].Chance;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return table;
        }

        private static System.Func<float> Fixed(params float[] values)
        {
            int i = 0;
            return () => values[Mathf.Min(i++, values.Length - 1)];
        }

        [Test]
        public void CoinsRollInsideTheRange()
        {
            LootTable table = Table(1f, new Vector2Int(2, 4));
            var items = new List<(ItemDefinition, int)>();
            Assert.AreEqual(2, LootRules.Roll(table, Fixed(0f, 0f), items));
            Assert.AreEqual(4, LootRules.Roll(table, Fixed(0f, 0.999f), items));
            Assert.AreEqual(4, LootRules.Roll(table, Fixed(0f, 1f), items), "random() == 1 stays in range");
        }

        [Test]
        public void NoCoinsWhenTheChanceMisses()
        {
            LootTable table = Table(0.3f, new Vector2Int(5, 5));
            var items = new List<(ItemDefinition, int)>();
            Assert.AreEqual(0, LootRules.Roll(table, Fixed(0.5f), items));
        }

        [Test]
        public void ItemsRollEachOnTheirOwn()
        {
            var a = ScriptableObject.CreateInstance<ItemDefinition>();
            var b = ScriptableObject.CreateInstance<ItemDefinition>();
            LootTable table = Table(0f, new Vector2Int(1, 1),
                new LootTable.Entry { Item = a, Count = 2, Chance = 0.5f },
                new LootTable.Entry { Item = b, Count = 1, Chance = 0.5f });
            var items = new List<(ItemDefinition item, int count)>();
            LootRules.Roll(table, Fixed(0.9f, 0.1f, 0.9f), items); // coins miss, a hits, b misses
            Assert.AreEqual(1, items.Count);
            Assert.AreSame(a, items[0].item);
            Assert.AreEqual(2, items[0].count);
        }

        private static LootTable WithHeart(LootTable table, float heartChance)
        {
            var so = new UnityEditor.SerializedObject(table);
            so.FindProperty("heartChance").floatValue = heartChance;
            so.ApplyModifiedPropertiesWithoutUndo();
            return table;
        }

        [Test]
        public void HeartRollsLast_AfterCoinsAndItems()
        {
            var a = ScriptableObject.CreateInstance<ItemDefinition>();
            LootTable table = WithHeart(Table(1f, new Vector2Int(3, 3),
                new LootTable.Entry { Item = a, Count = 1, Chance = 0.5f }), 0.1f);
            var items = new List<(ItemDefinition item, int count)>();
            // coin chance hit, amount, item hit, heart hit
            Assert.AreEqual(3, LootRules.Roll(table, Fixed(0f, 0f, 0.1f, 0.05f), items, out bool heart));
            Assert.AreEqual(1, items.Count);
            Assert.IsTrue(heart);
            LootRules.Roll(table, Fixed(0f, 0f, 0.1f, 0.5f), items, out heart);
            Assert.IsFalse(heart, "roll above the chance");
        }

        [Test]
        public void HeartChanceZero_NeverDrops_AndUsesNoRoll()
        {
            LootTable table = Table(0f, new Vector2Int(1, 1));
            int calls = 0;
            LootRules.Roll(table, () => { calls++; return 0f; }, new List<(ItemDefinition, int)>(), out bool heart);
            Assert.IsFalse(heart);
            Assert.AreEqual(1, calls, "only the coin chance was rolled");
        }

        [Test]
        public void NoTable_NoHeart()
        {
            Assert.AreEqual(0, LootRules.Roll(null, () => 0f, new List<(ItemDefinition, int)>(), out bool heart));
            Assert.IsFalse(heart);
        }

        [Test]
        public void NewBestOnlyWhenFaster()
        {
            Assert.IsTrue(ChallengeRules.IsNewBest(0, 9000), "no best yet");
            Assert.IsTrue(ChallengeRules.IsNewBest(9000, 8999));
            Assert.IsFalse(ChallengeRules.IsNewBest(9000, 9000));
            Assert.IsFalse(ChallengeRules.IsNewBest(9000, 0));
        }

        [Test]
        public void RewardFirstClearUnlessEveryClear()
        {
            Assert.AreEqual(10, ChallengeRules.Reward(10, clearedBefore: false, rewardEveryClear: false));
            Assert.AreEqual(0, ChallengeRules.Reward(10, clearedBefore: true, rewardEveryClear: false));
            Assert.AreEqual(10, ChallengeRules.Reward(10, clearedBefore: true, rewardEveryClear: true));
        }

        [Test]
        public void FormatsMinutesSecondsTenths()
        {
            Assert.AreEqual("0:07.3", ChallengeRules.Format(7.35f));
            Assert.AreEqual("1:05.0", ChallengeRules.Format(65f));
            Assert.AreEqual("0:00.0", ChallengeRules.Format(-1f));
            Assert.AreEqual(12346, ChallengeRules.ToMilliseconds(12.3456f));
        }
    }
}
