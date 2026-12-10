using GarlicGame.Player;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>RicochetEscalation: grows per hit, starts at 1, stops at the cap.</summary>
    public class RicochetEscalationTests
    {
        [Test]
        public void FirstHit_IsOne() => Assert.AreEqual(1f, RicochetEscalation.Multiplier(0, 0.1f, 2f), 1e-5f);

        [Test]
        public void GrowsPerHit() => Assert.AreEqual(1.3f, RicochetEscalation.Multiplier(3, 0.1f, 2f), 1e-5f);

        [Test]
        public void StopsAtTheCap() => Assert.AreEqual(2f, RicochetEscalation.Multiplier(50, 0.1f, 2f), 1e-5f);

        [Test]
        public void ZeroPerHit_Flat() => Assert.AreEqual(1f, RicochetEscalation.Multiplier(10, 0f, 2f), 1e-5f);

        [Test]
        public void CapBelowOne_CountsAsOne() => Assert.AreEqual(1f, RicochetEscalation.Multiplier(5, 0.2f, 0.5f), 1e-5f);

        [Test]
        public void NegativeInputs_Ignored()
        {
            Assert.AreEqual(1f, RicochetEscalation.Multiplier(-3, 0.1f, 2f), 1e-5f);
            Assert.AreEqual(1f, RicochetEscalation.Multiplier(3, -0.1f, 2f), 1e-5f);
        }
    }
}
