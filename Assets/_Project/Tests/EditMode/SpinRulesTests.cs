using GarlicGame.Player;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>SpinRules: whip zone, whipping, spin-scaled values.</summary>
    public class SpinRulesTests
    {
        [Test]
        public void WhipZone_IsAtOrBelowTheMark()
        {
            Assert.IsTrue(SpinRules.InWhipZone(0.2f, 0.35f));
            Assert.IsTrue(SpinRules.InWhipZone(0.35f, 0.35f), "exactly on the mark counts");
            Assert.IsFalse(SpinRules.InWhipZone(0.5f, 0.35f));
        }

        [Test]
        public void Whip_AddsSpin_NeverAboveFull()
        {
            Assert.AreEqual(0.7f, SpinRules.Whipped(0.2f, 0.5f), 1e-4f);
            Assert.AreEqual(1f, SpinRules.Whipped(0.8f, 0.5f), 1e-4f);
        }

        [Test]
        public void EarlyWhip_CostsSpin_NeverBelowEmpty()
        {
            Assert.AreEqual(0.8f, SpinRules.WhippedEarly(0.9f, 0.1f), 1e-4f);
            Assert.AreEqual(0f, SpinRules.WhippedEarly(0.05f, 0.1f), 1e-4f);
        }

        [Test]
        public void BySpin_BlendsFromNoSpinToFullSpin()
        {
            Assert.AreEqual(4f, SpinRules.BySpin(0f, 4f, 11f), 1e-4f);
            Assert.AreEqual(11f, SpinRules.BySpin(1f, 4f, 11f), 1e-4f);
            Assert.AreEqual(7.5f, SpinRules.BySpin(0.5f, 4f, 11f), 1e-4f);
            Assert.AreEqual(11f, SpinRules.BySpin(1.4f, 4f, 11f), 1e-4f, "clamped");
        }
    }
}
