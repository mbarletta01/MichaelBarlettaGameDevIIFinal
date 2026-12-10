using GarlicGame.Player;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>GatherRules: where the throw lands, how enemies are dragged in.</summary>
    public class GatherRulesTests
    {
        [Test]
        public void Throw_StickOrKeys_GoesFullRangeAlongTheAim()
        {
            Vector2 at = GatherRules.ThrowTarget(Vector2.zero, new Vector2(0f, 2f), false, Vector2.zero, 6f);
            Assert.AreEqual(new Vector2(0f, 6f), at);
        }

        [Test]
        public void Throw_Cursor_LandsOnIt_ButNoFartherThanRange()
        {
            Assert.AreEqual(new Vector2(3f, 0f), GatherRules.ThrowTarget(Vector2.zero, Vector2.up, true, new Vector2(3f, 0f), 6f));
            Assert.AreEqual(new Vector2(6f, 0f), GatherRules.ThrowTarget(Vector2.zero, Vector2.up, true, new Vector2(20f, 0f), 6f));
        }

        [Test]
        public void Pull_TowardTheCentre_AtSpeedTimesWeight()
        {
            Vector2 v = GatherRules.PullVelocity(new Vector2(3f, 0f), Vector2.zero, 0.5f, 8f, 0.5f, 0.02f);
            Assert.AreEqual(new Vector2(-4f, 0f), v);
        }

        [Test]
        public void Pull_NeverOvershootsTheCore()
        {
            // 0.1 tiles outside the core, one 0.02s step: 5 tiles/s lands exactly on it.
            Vector2 v = GatherRules.PullVelocity(new Vector2(0.6f, 0f), Vector2.zero, 0.5f, 8f, 1f, 0.02f);
            Assert.AreEqual(5f, v.magnitude, 1e-4f);
        }

        [Test]
        public void Pull_StopsInsideTheCore_AndNeverMovesWeightZero()
        {
            Assert.AreEqual(Vector2.zero, GatherRules.PullVelocity(new Vector2(0.3f, 0f), Vector2.zero, 0.5f, 8f, 1f, 0.02f));
            Assert.AreEqual(Vector2.zero, GatherRules.PullVelocity(new Vector2(3f, 0f), Vector2.zero, 0.5f, 8f, 0f, 0.02f), "boss");
        }
    }
}
