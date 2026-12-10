using GarlicGame.Data;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>CoinMagnetRules: range, speeding up, no overshoot, catching.</summary>
    public class CoinMagnetRulesTests
    {
        [Test]
        public void InRange_InsideAndEdge()
        {
            Assert.IsTrue(CoinMagnetRules.InRange(new Vector2(1f, 0f), Vector2.zero, 1.5f));
            Assert.IsTrue(CoinMagnetRules.InRange(new Vector2(1.5f, 0f), Vector2.zero, 1.5f), "edge counts");
            Assert.IsFalse(CoinMagnetRules.InRange(new Vector2(1.6f, 0f), Vector2.zero, 1.5f));
        }

        [Test]
        public void RadiusZero_Off() => Assert.IsFalse(CoinMagnetRules.InRange(Vector2.zero, Vector2.zero, 0f));

        [Test]
        public void Step_SpeedsUpToTheCap()
        {
            float speed = 0f;
            CoinMagnetRules.Step(new Vector2(10f, 0f), Vector2.zero, ref speed, 40f, 14f, 0.1f);
            Assert.AreEqual(4f, speed, 1e-4f);
            for (int i = 0; i < 10; i++) CoinMagnetRules.Step(new Vector2(10f, 0f), Vector2.zero, ref speed, 40f, 14f, 0.1f);
            Assert.AreEqual(14f, speed, 1e-4f, "capped at max speed");
        }

        [Test]
        public void Step_MovesTowardTheTarget()
        {
            float speed = 0f;
            Vector2 next = CoinMagnetRules.Step(new Vector2(1f, 0f), Vector2.zero, ref speed, 40f, 14f, 0.05f);
            Assert.Less(next.x, 1f);
            Assert.AreEqual(0f, next.y, 1e-5f);
        }

        [Test]
        public void Step_NeverOvershoots()
        {
            float speed = 100f;
            Vector2 next = CoinMagnetRules.Step(new Vector2(0.1f, 0f), Vector2.zero, ref speed, 0f, 100f, 1f);
            Assert.AreEqual(Vector2.zero, next);
        }

        [Test]
        public void Caught_WithinCatchDistance()
        {
            Assert.IsTrue(CoinMagnetRules.Caught(new Vector2(0.2f, 0f), Vector2.zero, 0.25f));
            Assert.IsFalse(CoinMagnetRules.Caught(new Vector2(0.3f, 0f), Vector2.zero, 0.25f));
        }
    }
}
