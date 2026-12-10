using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Recipe = GarlicGame.Data.RecipeBook.Recipe;

namespace GarlicGame.Tests
{
    /// <summary>CraftingRules (lookup, all-or-nothing), BuffSet (refresh, stacking) and the damage buff step.</summary>
    public class CraftingAndBuffTests
    {
        private static ItemDefinition Item(string name, int maxStack = 99)
        {
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            item.name = name;
            var so = new SerializedObject(item);
            so.FindProperty("maxStack").intValue = maxStack;
            so.ApplyModifiedPropertiesWithoutUndo();
            return item;
        }

        private static Recipe R(ItemDefinition a, ItemDefinition b, ItemDefinition output, int count = 1) =>
            new Recipe { InputA = a, InputB = b, Output = output, Count = count };

        // ---------- Crafting ----------

        [Test]
        public void Find_IgnoresInputOrder()
        {
            ItemDefinition a = Item("A"), b = Item("B"), c = Item("C");
            var recipes = new List<Recipe> { R(a, b, c) };
            Assert.AreEqual(0, CraftingRules.Find(recipes, a, b));
            Assert.AreEqual(0, CraftingRules.Find(recipes, b, a));
            Assert.AreEqual(-1, CraftingRules.Find(recipes, a, a));
        }

        [Test]
        public void Craft_TakesInputs_GivesOutput()
        {
            ItemDefinition a = Item("A"), b = Item("B"), c = Item("C");
            var bag = new InventoryModel(5);
            bag.Add(a, 1); bag.Add(b, 2);
            Assert.AreEqual(CraftResult.Crafted, CraftingRules.TryCraft(bag, R(a, b, c, 2)));
            Assert.AreEqual(0, bag.CountOf(a));
            Assert.AreEqual(1, bag.CountOf(b));
            Assert.AreEqual(2, bag.CountOf(c));
        }

        [Test]
        public void SameItemTwice_NeedsTwo()
        {
            ItemDefinition a = Item("A"), c = Item("C");
            var bag = new InventoryModel(5);
            bag.Add(a, 1);
            Assert.AreEqual(CraftResult.MissingIngredients, CraftingRules.TryCraft(bag, R(a, a, c)));
            Assert.AreEqual(1, bag.CountOf(a));
            bag.Add(a, 1);
            Assert.AreEqual(CraftResult.Crafted, CraftingRules.TryCraft(bag, R(a, a, c)));
            Assert.AreEqual(0, bag.CountOf(a));
            Assert.AreEqual(1, bag.CountOf(c));
        }

        [Test]
        public void NoRoom_BagUnchanged()
        {
            // Full bag: two stacks of A and B that stay (count 2 each), one stack of X. Output C has nowhere to go.
            ItemDefinition a = Item("A"), b = Item("B"), x = Item("X"), c = Item("C");
            var bag = new InventoryModel(3);
            bag.Add(a, 2); bag.Add(b, 2); bag.Add(x, 1);
            Assert.AreEqual(CraftResult.NoRoom, CraftingRules.TryCraft(bag, R(a, b, c)));
            Assert.AreEqual(2, bag.CountOf(a));
            Assert.AreEqual(2, bag.CountOf(b));
            Assert.AreEqual(1, bag.CountOf(x));
            Assert.AreEqual(0, bag.CountOf(c));
        }

        [Test]
        public void FreedSlot_MakesRoom()
        {
            // Full bag, but using up the last A frees its slot for C.
            ItemDefinition a = Item("A"), b = Item("B"), x = Item("X"), c = Item("C");
            var bag = new InventoryModel(3);
            bag.Add(a, 1); bag.Add(b, 2); bag.Add(x, 1);
            Assert.AreEqual(CraftResult.Crafted, CraftingRules.TryCraft(bag, R(a, b, c)));
            Assert.AreEqual(1, bag.CountOf(c));
        }

        [Test]
        public void PartialFit_RolledBack()
        {
            // Room for 1 of 3 outputs: nothing changes.
            ItemDefinition a = Item("A"), b = Item("B"), c = Item("C", maxStack: 2);
            var bag = new InventoryModel(3);
            bag.Add(a, 2); bag.Add(b, 2); bag.Add(c, 1);
            Assert.AreEqual(CraftResult.NoRoom, CraftingRules.TryCraft(bag, R(a, b, c, 3)));
            Assert.AreEqual(2, bag.CountOf(a));
            Assert.AreEqual(2, bag.CountOf(b));
            Assert.AreEqual(1, bag.CountOf(c));
        }

        [Test]
        public void BadRecipe_Refused()
        {
            ItemDefinition a = Item("A");
            var bag = new InventoryModel(3);
            bag.Add(a, 2);
            Assert.AreEqual(CraftResult.BadRecipe, CraftingRules.TryCraft(bag, R(a, null, a)));
            Assert.AreEqual(CraftResult.BadRecipe, CraftingRules.TryCraft(bag, R(a, a, a, 0)));
            Assert.AreEqual(2, bag.CountOf(a));
        }

        // ---------- Buffs ----------

        private static BuffDefinition Buff(float energy = 1f, float dealt = 1f, float taken = 1f, bool autoPerfect = false)
        {
            var buff = ScriptableObject.CreateInstance<BuffDefinition>();
            var so = new SerializedObject(buff);
            so.FindProperty("energyGainMultiplier").floatValue = energy;
            so.FindProperty("damageDealtMultiplier").floatValue = dealt;
            so.FindProperty("damageTakenMultiplier").floatValue = taken;
            so.FindProperty("ricochetAutoPerfect").boolValue = autoPerfect;
            so.ApplyModifiedPropertiesWithoutUndo();
            return buff;
        }

        [Test]
        public void SameBuffAgain_RefreshesTime()
        {
            BuffDefinition b = Buff(energy: 1.5f);
            var set = new BuffSet();
            Assert.IsFalse(set.Apply(b, 30f));
            set.Tick(20f, null);
            Assert.IsTrue(set.Apply(b, 30f), "refreshed");
            Assert.AreEqual(1, set.Count);
            Assert.AreEqual(30f, set.All[0].TimeLeft, 1e-4f);
            Assert.AreEqual(1.5f, set.EnergyGainMultiplier, 1e-4f, "not doubled up");
        }

        [Test]
        public void DifferentBuffs_RunTogether_AndMultiply()
        {
            var set = new BuffSet();
            set.Apply(Buff(dealt: 1.25f), 30f);
            set.Apply(Buff(dealt: 2f, taken: 0.75f), 10f);
            Assert.AreEqual(2.5f, set.DamageDealtMultiplier, 1e-4f);
            Assert.AreEqual(0.75f, set.DamageTakenMultiplier, 1e-4f);
        }

        [Test]
        public void BuffsEnd_WhenTimeRunsOut()
        {
            BuffDefinition shortOne = Buff(autoPerfect: true), longOne = Buff(energy: 1.5f);
            var set = new BuffSet();
            set.Apply(shortOne, 15f);
            set.Apply(longOne, 30f);
            var ended = new List<BuffDefinition>();
            set.Tick(15f, ended);
            CollectionAssert.AreEqual(new[] { shortOne }, ended);
            Assert.IsFalse(set.RicochetAutoPerfect);
            Assert.AreEqual(1.5f, set.EnergyGainMultiplier, 1e-4f);
        }

        [Test]
        public void NoBuffs_AllOne()
        {
            var set = new BuffSet();
            Assert.AreEqual(1f, set.EnergyGainMultiplier);
            Assert.AreEqual(1f, set.DamageDealtMultiplier);
            Assert.AreEqual(1f, set.DamageTakenMultiplier);
            Assert.IsFalse(set.RicochetAutoPerfect);
        }

        // ---------- Damage buff step ----------

        [Test]
        public void BuffMultiplier_DealtTimesTaken()
        {
            Assert.AreEqual(1.25f * 0.75f, DamageCalculator.BuffMultiplier(1.25f, 0.75f), 1e-5f);
            Assert.AreEqual(0f, DamageCalculator.BuffMultiplier(-1f, 1f), "negative counts as 0");
        }

        [Test]
        public void Buffs_ApplyBeforeDefenses()
        {
            var hit = new HitInfo { Damage = 20f };
            Assert.AreEqual(25f, DamageCalculator.Calculate(hit, null, null, 1.25f), 1e-4f);
            Assert.AreEqual(20f, DamageCalculator.Calculate(hit, null, null), 1e-4f, "no buffs = old result");
        }
    }
}
