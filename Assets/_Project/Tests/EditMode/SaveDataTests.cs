using System.Collections.Generic;
using GarlicGame.Systems;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>SaveData JSON round trip; old files load cleanly.</summary>
    public class SaveDataTests
    {
        [Test]
        public void RoundTrip_KeepsEverything()
        {
            var data = new SaveData
            {
                SceneName = "Room_Social",
                Coins = 42,
                InventoryCapacity = 20,
                Items = new List<ItemEntry> { new ItemEntry { ItemId = "abc", Count = 3 } },
                ActiveQuests = new List<QuestProgressEntry> { new QuestProgressEntry { QuestId = "q1", Progress = new[] { 1, 0 } } },
                CompletedQuests = new List<string> { "q0" },
                Flags = new List<string> { "Arena_01_Cleared" },
                PlayerHealth = 37f,
                HasPlayerPosition = true,
                PlayerPosition = new Vector2(1.5f, -4f),
                CollectedPickups = new List<string> { "Room_Social/xyz" },
                WorldStates = new List<WorldStateEntry> { new WorldStateEntry { Key = "Gym_World/abc123", Value = 1 } },
                StartingWeaponsGiven = true,
                EquippedWeaponId = "bow-id",
            };

            SaveData back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));

            Assert.AreEqual(SaveData.CurrentVersion, back.Version);
            Assert.AreEqual("Room_Social", back.SceneName);
            Assert.AreEqual(42, back.Coins);
            Assert.AreEqual("abc", back.Items[0].ItemId);
            Assert.AreEqual(3, back.Items[0].Count);
            Assert.AreEqual(new[] { 1, 0 }, back.ActiveQuests[0].Progress);
            Assert.AreEqual("q0", back.CompletedQuests[0]);
            Assert.AreEqual("Arena_01_Cleared", back.Flags[0]);
            Assert.AreEqual(37f, back.PlayerHealth);
            Assert.IsTrue(back.HasPlayerPosition);
            Assert.AreEqual(new Vector2(1.5f, -4f), back.PlayerPosition);
            Assert.AreEqual("Room_Social/xyz", back.CollectedPickups[0]);
            Assert.AreEqual("Gym_World/abc123", back.WorldStates[0].Key);
            Assert.AreEqual(1, back.WorldStates[0].Value);
            Assert.IsTrue(back.StartingWeaponsGiven);
            Assert.AreEqual("bow-id", back.EquippedWeaponId);
        }

        [Test]
        public void Buffs_RoundTrip()
        {
            var data = new SaveData { Buffs = new List<BuffEntry> { new BuffEntry { BuffId = "buff-id", TimeLeft = 12.5f } } };
            SaveData back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            Assert.AreEqual(SaveData.CurrentVersion, back.Version);
            Assert.AreEqual(1, back.Buffs.Count);
            Assert.AreEqual("buff-id", back.Buffs[0].BuffId);
            Assert.AreEqual(12.5f, back.Buffs[0].TimeLeft, 1e-4f);
        }

        [Test]
        public void ConsumableSlot_RoundTrip()
        {
            var data = new SaveData { ConsumableItemId = "small-heal-id" };
            SaveData back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            Assert.AreEqual(SaveData.CurrentVersion, back.Version);
            Assert.AreEqual("small-heal-id", back.ConsumableItemId);
        }

        [Test]
        public void VersionSevenFile_HasNoConsumable()
        {
            // Pre-slot save: Load leaves the slot empty.
            const string v7 = "{\"Version\":7,\"SceneName\":\"PT_04_Merchant\",\"Buffs\":[]}";
            SaveData back = JsonUtility.FromJson<SaveData>(v7);
            Assert.AreEqual(7, back.Version);
            Assert.AreEqual("", back.ConsumableItemId);
        }

        [Test]
        public void VersionSixFile_HasNoBuffs()
        {
            // Pre-buff save: Load gives no buffs.
            const string v6 = "{\"Version\":6,\"SceneName\":\"PT_04_Merchant\",\"LoadoutAbilityIds\":[\"a\",\"\"]}";
            SaveData back = JsonUtility.FromJson<SaveData>(v6);
            Assert.AreEqual(6, back.Version);
            Assert.IsNotNull(back.Buffs);
            Assert.AreEqual(0, back.Buffs.Count);
        }

        [Test]
        public void VersionFourFile_HasNoWeaponsGiven()
        {
            // Pre-weapon-items save: Load hands the starting weapons out again.
            const string v4 = "{\"Version\":4,\"SceneName\":\"PT_02_Fight_A\",\"StartingItemsGiven\":true}";
            SaveData back = JsonUtility.FromJson<SaveData>(v4);
            Assert.AreEqual(4, back.Version);
            Assert.IsFalse(back.StartingWeaponsGiven);
            Assert.AreEqual("", back.EquippedWeaponId);
        }

        [Test]
        public void VersionTwoFile_HasNoWorldStates()
        {
            // Pre-world-state save: empty list, everything as placed.
            const string v2 = "{\"Version\":2,\"SceneName\":\"Arena_01\",\"CollectedPickups\":[\"Arena_01/p\"]}";
            SaveData back = JsonUtility.FromJson<SaveData>(v2);
            Assert.AreEqual(2, back.Version);
            Assert.AreEqual("Arena_01/p", back.CollectedPickups[0]);
            Assert.IsNotNull(back.WorldStates);
            Assert.AreEqual(0, back.WorldStates.Count);
        }

        [Test]
        public void VersionOneFile_LoadsWithItsOwnVersionNumber()
        {
            // Pre-v2 save: Load leaves health / position / pickups fresh.
            const string v1 = "{\"Version\":1,\"SceneName\":\"Arena_01\",\"Coins\":5,\"Items\":[],\"Flags\":[\"a\"]}";
            SaveData back = JsonUtility.FromJson<SaveData>(v1);
            Assert.AreEqual(1, back.Version);
            Assert.AreEqual(5, back.Coins);
            Assert.AreEqual("a", back.Flags[0]);
        }
    }
}
