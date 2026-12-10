using System.Collections.Generic;
using GarlicGame.Data;
using GarlicGame.Player;
using GarlicGame.Systems;
using GarlicGame.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>WeaponLoadoutRules: owned weapons from the bag; which one is in hand.</summary>
    public class WeaponLoadoutTests
    {
        private WeaponDefinition sword, bow;
        private ItemDefinition potion;

        [SetUp]
        public void Make()
        {
            sword = ScriptableObject.CreateInstance<WeaponDefinition>();
            sword.name = "Sword";
            bow = ScriptableObject.CreateInstance<WeaponDefinition>();
            bow.name = "Bow";
            potion = ScriptableObject.CreateInstance<ItemDefinition>();
            potion.name = "Potion";
        }

        [TearDown]
        public void Clean()
        {
            Object.DestroyImmediate(sword);
            Object.DestroyImmediate(bow);
            Object.DestroyImmediate(potion);
        }

        [Test]
        public void OwnedIsTheWeaponsInTheBagOnly()
        {
            var bag = new InventoryModel(10);
            bag.Add(potion, 2);
            bag.Add(bow, 1);
            bag.Add(sword, 1);
            List<WeaponDefinition> owned = WeaponLoadoutRules.Owned(bag.Slots);
            Assert.AreEqual(new[] { bow, sword }, owned.ToArray(), "bag order, potion skipped");
        }

        [Test]
        public void SavedWeaponWinsIfStillOwned()
        {
            var owned = new List<WeaponDefinition> { sword, bow };
            Assert.AreEqual(bow, WeaponLoadoutRules.Choose(owned, bow.Id, sword));
        }

        [Test]
        public void ThenPreferredThenFirstOwned()
        {
            var owned = new List<WeaponDefinition> { bow, sword };
            Assert.AreEqual(sword, WeaponLoadoutRules.Choose(owned, "not-owned-any-more", sword), "saved one gone: preferred");
            Assert.AreEqual(bow, WeaponLoadoutRules.Choose(new List<WeaponDefinition> { bow }, null, sword), "preferred not owned: first");
        }

        [Test]
        public void NoWeaponsMeansNothingInHand()
        {
            Assert.IsNull(WeaponLoadoutRules.Choose(new List<WeaponDefinition>(), bow.Id, sword));
        }

        [Test]
        public void WeaponsAreEquipmentNotConsumables()
        {
            Assert.IsTrue(sword.CanUse);
            Assert.IsFalse(sword.UsedUpOnUse, "equipping keeps it in the bag");
            Assert.IsFalse(sword.CanBeTraded, "never sold or dropped");
            Assert.AreEqual("Equip", sword.UseLabel);
        }
    }
}
