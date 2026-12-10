using System.Collections.Generic;
using GarlicGame.Data;
using GarlicGame.Systems;
using GarlicGame.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>Weapon tiers (WeaponUpgradeRules, WeaponDefinition tiers) and the v9 save path (WeaponSaveRules).</summary>
    public class WeaponUpgradeTests
    {
        private TestAssets assets;
        private static readonly List<int> Costs = new List<int> { 3, 5 };

        [SetUp] public void Make() => assets = new TestAssets();
        [TearDown] public void Clean() => assets.DestroyAll();

        private WeaponDefinition Weapon(string name, params (string name, float multiplier)[] tiers)
        {
            var weapon = assets.Make<WeaponDefinition>(name);
            var so = new SerializedObject(weapon);
            so.FindProperty("displayName").stringValue = name;
            SerializedProperty list = so.FindProperty("tiers");
            list.arraySize = tiers.Length;
            for (int i = 0; i < tiers.Length; i++)
            {
                SerializedProperty t = list.GetArrayElementAtIndex(i);
                t.FindPropertyRelative("displayName").stringValue = tiers[i].name;
                t.FindPropertyRelative("damageMultiplier").floatValue = tiers[i].multiplier;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return weapon;
        }

        // ---------- Rules ----------

        [Test]
        public void Clamp_KeepsTierInRange()
        {
            Assert.AreEqual(1, WeaponUpgradeRules.Clamp(0, 3));
            Assert.AreEqual(3, WeaponUpgradeRules.Clamp(7, 3));
            Assert.AreEqual(1, WeaponUpgradeRules.Clamp(2, 0)); // no tiers = one tier
        }

        [Test]
        public void TierAfter_StopsAtMax()
        {
            Assert.AreEqual(2, WeaponUpgradeRules.TierAfter(1, 3));
            Assert.AreEqual(3, WeaponUpgradeRules.TierAfter(3, 3));
            Assert.IsTrue(WeaponUpgradeRules.IsMax(3, 3));
            Assert.IsFalse(WeaponUpgradeRules.IsMax(2, 3));
        }

        [Test]
        public void CostToNext_ByStep_LastRepeats_EmptyIsFree()
        {
            Assert.AreEqual(3, WeaponUpgradeRules.CostToNext(Costs, 1));
            Assert.AreEqual(5, WeaponUpgradeRules.CostToNext(Costs, 2));
            Assert.AreEqual(5, WeaponUpgradeRules.CostToNext(Costs, 4)); // a 5-tier weapon reuses the last cost
            Assert.AreEqual(0, WeaponUpgradeRules.CostToNext(new List<int>(), 1));
            Assert.AreEqual(0, WeaponUpgradeRules.CostToNext(new List<int> { -2 }, 1));
        }

        [Test]
        public void CanUpgrade_ReadyShortOrMax()
        {
            Assert.AreEqual(WeaponUpgradeRules.Check.Ready, WeaponUpgradeRules.CanUpgrade(1, 3, 3, Costs));
            Assert.AreEqual(WeaponUpgradeRules.Check.NotEnoughMaterial, WeaponUpgradeRules.CanUpgrade(1, 3, 2, Costs));
            Assert.AreEqual(WeaponUpgradeRules.Check.NotEnoughMaterial, WeaponUpgradeRules.CanUpgrade(2, 3, 4, Costs));
            Assert.AreEqual(WeaponUpgradeRules.Check.Ready, WeaponUpgradeRules.CanUpgrade(2, 3, 5, Costs));
            Assert.AreEqual(WeaponUpgradeRules.Check.MaxTier, WeaponUpgradeRules.CanUpgrade(3, 3, 99, Costs));
        }

        [Test]
        public void MoveDamage_ScalesWithTierMultiplier()
        {
            var light = assets.Make<SwingMoveSettings>();
            var so = new SerializedObject(light);
            so.FindProperty("damage").floatValue = 10f;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.AreEqual(10f, WeaponUpgradeRules.MoveDamage(light, 0f, 1f), 1e-4f);
            Assert.AreEqual(15f, WeaponUpgradeRules.MoveDamage(light, 0f, 1.5f), 1e-4f);
            Assert.AreEqual(0f, WeaponUpgradeRules.MoveDamage(null, 0f, 2f));
        }

        // ---------- Weapon tiers ----------

        [Test]
        public void NoTiers_IsOneTier_AsAuthored()
        {
            WeaponDefinition weapon = Weapon("Sword");
            Assert.AreEqual(1, weapon.TierCount);
            Assert.AreEqual("Sword", weapon.NameAt(1));
            Assert.AreEqual(1f, weapon.DamageMultiplierAt(1));
            Assert.AreEqual(1f, weapon.DamageMultiplierAt(3));
        }

        [Test]
        public void Tiers_NameAndMultiplier_FallBackToWeaponName()
        {
            WeaponDefinition weapon = Weapon("Sword", ("", 1f), ("Sharp Sword", 1.25f), ("Keen Sword", 1.5f));
            Assert.AreEqual(3, weapon.TierCount);
            Assert.AreEqual("Sword", weapon.NameAt(1));
            Assert.AreEqual("Sharp Sword", weapon.NameAt(2));
            Assert.AreEqual(1.5f, weapon.DamageMultiplierAt(3));
            Assert.AreEqual(1.5f, weapon.DamageMultiplierAt(9)); // clamped
        }

        // ---------- Save v9 ----------

        [Test]
        public void VersionEightFile_EveryWeaponTierOne_NoElements()
        {
            const string v8 = "{\"Version\":8,\"SceneName\":\"PT_04_Merchant\",\"ConsumableItemId\":\"heal\"}";
            SaveData data = JsonUtility.FromJson<SaveData>(v8);
            Assert.AreEqual(8, data.Version);
            Assert.AreEqual(0, WeaponSaveRules.ImportTiers(data).Count);
            Assert.AreEqual(0, WeaponSaveRules.ImportElements(data).Count);
        }

        [Test]
        public void VersionEightFile_WithStrayLists_StillIgnored()
        {
            // Lists in an old file can't be trusted: v8 never wrote them.
            var data = new SaveData { Version = 8 };
            data.WeaponTiers.Add(new WeaponTierEntry { WeaponId = "sword", Tier = 3 });
            Assert.AreEqual(0, WeaponSaveRules.ImportTiers(data).Count);
        }

        [Test]
        public void VersionNine_RoundTrip_TiersAndElements()
        {
            var tiers = new Dictionary<string, int> { { "sword", 3 }, { "bow", 1 }, { "whip", 2 } };
            var elements = new Dictionary<string, string> { { "sword", "fire" }, { "bow", "" } };
            var data = new SaveData
            {
                WeaponTiers = WeaponSaveRules.ExportTiers(tiers),
                WeaponElements = WeaponSaveRules.ExportElements(elements),
            };
            Assert.AreEqual(2, data.WeaponTiers.Count, "tier 1 isn't written");
            Assert.AreEqual(1, data.WeaponElements.Count, "plain isn't written");

            SaveData back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            Assert.AreEqual(9, back.Version);
            Dictionary<string, int> loadedTiers = WeaponSaveRules.ImportTiers(back);
            Assert.AreEqual(3, loadedTiers["sword"]);
            Assert.AreEqual(2, loadedTiers["whip"]);
            Assert.IsFalse(loadedTiers.ContainsKey("bow"));
            Assert.AreEqual("fire", WeaponSaveRules.ImportElements(back)["sword"]);
        }

        [Test]
        public void VersionNine_BadEntries_Skipped()
        {
            var data = new SaveData();
            data.WeaponTiers.Add(new WeaponTierEntry { WeaponId = "", Tier = 2 });
            data.WeaponTiers.Add(new WeaponTierEntry { WeaponId = "sword", Tier = 0 });
            data.WeaponElements.Add(new WeaponElementEntry { WeaponId = "sword", ElementId = "" });
            Dictionary<string, int> tiers = WeaponSaveRules.ImportTiers(data);
            Assert.AreEqual(1, tiers.Count);
            Assert.AreEqual(1, tiers["sword"]);
            Assert.AreEqual(0, WeaponSaveRules.ImportElements(data).Count);
        }
    }
}
