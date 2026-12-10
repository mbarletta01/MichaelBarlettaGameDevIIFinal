using GarlicGame.Combat;
using GarlicGame.Data;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>ImpactRules (hit size) and ChargeCurve (hold -> power).</summary>
    public class ImpactAndChargeTests
    {
        // ---------- Hit size ----------

        [Test]
        public void ReferenceDamage_GetsTheNormalFreeze()
        {
            Assert.AreEqual(1f, ImpactRules.SizeMultiplier(10f, 10f, 0.6f, 2f), 1e-4f);
        }

        [Test]
        public void DoubleDamage_FreezesAboutOnePointFourTimes()
        {
            // Square root: twice the damage is √2 ≈ 1.41×, not 2×.
            Assert.AreEqual(1.4142f, ImpactRules.SizeMultiplier(20f, 10f, 0.6f, 2f), 1e-3f);
        }

        [Test]
        public void TinyAndHugeHits_StayInsideTheLimits()
        {
            Assert.AreEqual(0.6f, ImpactRules.SizeMultiplier(1f, 10f, 0.6f, 2f), 1e-4f, "tiny hit floors at Smallest");
            Assert.AreEqual(2f, ImpactRules.SizeMultiplier(1000f, 10f, 0.6f, 2f), 1e-4f, "huge hit caps at Biggest");
            Assert.AreEqual(0.6f, ImpactRules.SizeMultiplier(-5f, 10f, 0.6f, 2f), 1e-4f, "negative damage is treated as 0");
        }

        [Test]
        public void ZeroReferenceDamage_DoesNotScale()
        {
            Assert.AreEqual(1f, ImpactRules.SizeMultiplier(25f, 0f, 0.6f, 2f), 1e-4f);
        }

        // ---------- Charge curve ----------

        [Test]
        public void Progress_RisesInAStraightLineBetweenMinAndFull()
        {
            Assert.AreEqual(0f, ChargeCurve.Progress(0.1f, 0.2f, 1.2f), 1e-4f, "before min");
            Assert.AreEqual(0.5f, ChargeCurve.Progress(0.7f, 0.2f, 1.2f), 1e-4f, "half way");
            Assert.AreEqual(1f, ChargeCurve.Progress(5f, 0.2f, 1.2f), 1e-4f, "held past full");
        }

        [Test]
        public void Progress_WithFullNotAfterMin_IsAllOrNothing()
        {
            Assert.AreEqual(0f, ChargeCurve.Progress(0.1f, 0.3f, 0.3f), 1e-4f);
            Assert.AreEqual(1f, ChargeCurve.Progress(0.3f, 0.3f, 0.3f), 1e-4f);
        }

        [Test]
        public void DefaultCurve_IsAnEaseIn_WithTheEndsFixed()
        {
            var curve = new ChargeCurve();
            Assert.AreEqual(0f, curve.Power(0f), 1e-3f);
            Assert.AreEqual(0.25f, curve.Power(0.5f), 1e-2f, "half the hold = about a quarter of the power");
            Assert.AreEqual(1f, curve.Power(1f), 1e-3f, "full hold = full power, so 'full charge only' rules still work");
        }

        [Test]
        public void Power_ClampsProgressOutsideZeroToOne()
        {
            var curve = new ChargeCurve();
            Assert.AreEqual(0f, curve.Power(-1f), 1e-3f);
            Assert.AreEqual(1f, curve.Power(3f), 1e-3f);
        }

        // ---------- Exploder warning blink ----------

        [Test]
        public void ExploderBlink_GoesFromStartToEnd_SpeedingUpEvenly()
        {
            var config = ScriptableObject.CreateInstance<ExploderConfig>(); // defaults: 0.25s -> 0.06s
            try
            {
                Assert.AreEqual(0.25f, config.BlinkPeriodAt(0f), 1e-4f);
                Assert.AreEqual(0.06f, config.BlinkPeriodAt(1f), 1e-4f);
                // Geometric mean midpoint (√(0.25 × 0.06) ≈ 0.122), not linear (0.155).
                Assert.AreEqual(Mathf.Sqrt(0.25f * 0.06f), config.BlinkPeriodAt(0.5f), 1e-4f);
            }
            finally { Object.DestroyImmediate(config); }
        }
    }
}
