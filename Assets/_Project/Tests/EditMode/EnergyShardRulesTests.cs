using GarlicGame.Data;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>EnergyShardRules: every N shards = one max-energy upgrade.</summary>
    public class EnergyShardRulesTests
    {
        [Test]
        public void UpgradeEveryFullSet()
        {
            Assert.AreEqual(0, EnergyShardRules.Upgrades(3, 4));
            Assert.AreEqual(1, EnergyShardRules.Upgrades(4, 4));
            Assert.AreEqual(2, EnergyShardRules.Upgrades(9, 4));
        }

        [Test]
        public void BonusIsUpgradesTimesEnergy()
        {
            Assert.AreEqual(0f, EnergyShardRules.MaxEnergyBonus(3, 4, 25f));
            Assert.AreEqual(50f, EnergyShardRules.MaxEnergyBonus(8, 4, 25f));
        }

        [Test]
        public void TowardNextCountsTheLeftovers()
        {
            Assert.AreEqual(1, EnergyShardRules.TowardNext(9, 4));
            Assert.AreEqual(0, EnergyShardRules.TowardNext(8, 4));
        }

        [Test]
        public void NothingForBadInput()
        {
            Assert.AreEqual(0, EnergyShardRules.Upgrades(-2, 4));
            Assert.AreEqual(0, EnergyShardRules.Upgrades(5, 0));
            Assert.AreEqual(0, EnergyShardRules.TowardNext(5, 0));
        }
    }
}
