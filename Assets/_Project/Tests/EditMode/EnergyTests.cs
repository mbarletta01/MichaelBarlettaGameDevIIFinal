using GarlicGame.Combat;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>EnergyPool: spend, gain, regen and its pause.</summary>
    public class EnergyTests
    {
        [Test]
        public void StartsAtStartFraction()
        {
            Assert.AreEqual(100f, new EnergyPool(100f).Current, 1e-4f, "default: full");
            Assert.AreEqual(25f, new EnergyPool(100f, 0.25f).Current, 1e-4f);
        }

        [Test]
        public void Spend_WithEnough_Subtracts()
        {
            var pool = new EnergyPool(100f);
            Assert.IsTrue(pool.TrySpend(35f, 1f));
            Assert.AreEqual(65f, pool.Current, 1e-4f);
        }

        [Test]
        public void Spend_WithoutEnough_FailsAndSpendsNothing()
        {
            var pool = new EnergyPool(100f, 0.3f);
            Assert.IsFalse(pool.TrySpend(35f, 1f));
            Assert.AreEqual(30f, pool.Current, 1e-4f);
            Assert.AreEqual(0f, pool.RegenPausedFor, "a failed spend must not pause regeneration");
        }

        [Test]
        public void Spend_TinyFloatShortfall_StillAffordable()
        {
            var pool = new EnergyPool(100f, 0.3499999f); // 34.99999: shows as 35 on screen
            Assert.IsTrue(pool.CanAfford(35f));
            Assert.IsTrue(pool.TrySpend(35f, 0f));
            Assert.AreEqual(0f, pool.Current, 1e-4f, "never below zero");
        }

        [Test]
        public void FreeAction_AlwaysAffordable_AndDoesNotPauseRegen()
        {
            var pool = new EnergyPool(100f, 0f);
            Assert.IsTrue(pool.TrySpend(0f, 5f));
            Assert.AreEqual(0f, pool.RegenPausedFor);
        }

        [Test]
        public void Regen_PausesAfterSpending_ThenResumes()
        {
            var pool = new EnergyPool(100f);
            pool.TrySpend(50f, 1f);

            pool.Tick(0.5f, 10f);
            Assert.AreEqual(50f, pool.Current, 1e-4f, "still paused");

            // Pause ends mid-step; the rest regens (0.5 s x 10/s).
            pool.Tick(1f, 10f);
            Assert.AreEqual(55f, pool.Current, 1e-4f);

            pool.Tick(1f, 10f);
            Assert.AreEqual(65f, pool.Current, 1e-4f);
        }

        [Test]
        public void Gain_DoesNotPauseRegen_AndNeverExceedsMax()
        {
            var pool = new EnergyPool(100f, 0.9f);
            pool.Gain(25f);
            Assert.AreEqual(100f, pool.Current, 1e-4f);
            Assert.AreEqual(0f, pool.RegenPausedFor);

            pool.TrySpend(10f, 0f);
            pool.Tick(10f, 10f);
            Assert.AreEqual(100f, pool.Current, 1e-4f, "regen stops at Max");
        }

        [Test]
        public void SpendingAgain_DuringPause_KeepsTheLongerPause()
        {
            var pool = new EnergyPool(100f);
            pool.TrySpend(10f, 2f);
            pool.Tick(1.5f, 10f);
            pool.TrySpend(10f, 1f);
            Assert.AreEqual(1f, pool.RegenPausedFor, 1e-4f, "0.5 left from the first spend, 1 from the second: the longer wins");
        }

        [Test]
        public void SetMax_ClampsCurrent_AndRefillFills()
        {
            var pool = new EnergyPool(100f);
            pool.SetMax(60f);
            Assert.AreEqual(60f, pool.Current, 1e-4f);

            pool.TrySpend(40f, 3f);
            pool.Refill();
            Assert.AreEqual(60f, pool.Current, 1e-4f);
            Assert.AreEqual(0f, pool.RegenPausedFor);
        }
    }
}
