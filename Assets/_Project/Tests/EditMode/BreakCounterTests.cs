using GarlicGame.World;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>BreakCounter: hits to break, rehit cooldown, broken stays broken.</summary>
    public class BreakCounterTests
    {
        [Test]
        public void BreaksOnTheLastCountedHit()
        {
            var counter = new BreakCounter(2);
            Assert.AreEqual(BreakCounter.Result.Cracked, counter.Hit(0f, 0.3f));
            Assert.IsFalse(counter.IsBroken);
            Assert.AreEqual(BreakCounter.Result.Broke, counter.Hit(1f, 0.3f));
            Assert.IsTrue(counter.IsBroken);
        }

        [Test]
        public void HitsInsideTheCooldownCountOnce()
        {
            var counter = new BreakCounter(2);
            counter.Hit(0f, 0.3f);
            Assert.AreEqual(BreakCounter.Result.Ignored, counter.Hit(0.1f, 0.3f), "same swing");
            Assert.AreEqual(1, counter.HitsTaken);
        }

        [Test]
        public void BrokenIgnoresFurtherHits()
        {
            var counter = new BreakCounter(1);
            counter.Hit(0f, 0f);
            Assert.AreEqual(BreakCounter.Result.Ignored, counter.Hit(5f, 0f));
        }

        [Test]
        public void RememberedAsBroken()
        {
            var counter = new BreakCounter(3);
            counter.SetBroken();
            Assert.IsTrue(counter.IsBroken);
            Assert.AreEqual(3, counter.HitsTaken);
        }

        [Test]
        public void AtLeastOneHit()
        {
            Assert.AreEqual(1, new BreakCounter(0).HitsToBreak);
        }
    }
}
