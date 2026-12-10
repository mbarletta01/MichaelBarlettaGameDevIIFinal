using GarlicGame.World;
using NUnit.Framework;

namespace GarlicGame.Tests
{
    /// <summary>SurfaceRules / SurfaceGrip: which surface wins, grip limits.</summary>
    public class SurfaceRulesTests
    {
        [Test]
        public void NoSurfacesPicksNothing()
        {
            Assert.AreEqual(-1, SurfaceRules.Pick(new int[0]));
        }

        [Test]
        public void HighestPriorityWins()
        {
            Assert.AreEqual(1, SurfaceRules.Pick(new[] { 0, 10, 5 }), "mat (10) on ice (0)");
            Assert.AreEqual(0, SurfaceRules.Pick(new[] { 3 }));
            Assert.AreEqual(2, SurfaceRules.Pick(new[] { -5, -2, 0 }), "negatives work");
        }

        [Test]
        public void TieKeepsTheFirst()
        {
            Assert.AreEqual(0, SurfaceRules.Pick(new[] { 4, 4, 1 }));
        }

        [Test]
        public void NormalGripChangesNothing()
        {
            SurfaceGrip g = SurfaceGrip.Normal;
            Assert.AreEqual(1f, g.Start);
            Assert.AreEqual(1f, g.Stop);
            Assert.AreEqual(1f, g.Turn);
            Assert.AreEqual(1f, g.Speed);
            Assert.AreEqual(1f, g.Knockback);
            Assert.AreEqual(1f, g.Enemy);
            Assert.AreEqual(1f, g.EnemySpeed);
        }

        [Test]
        public void GripNeverGoesNegative()
        {
            var g = new SurfaceGrip(-1f, -0.5f, 0.2f, -3f, 0f, -0.1f, -2f);
            Assert.AreEqual(0f, g.Start);
            Assert.AreEqual(0f, g.Stop);
            Assert.AreEqual(0.2f, g.Turn, 1e-6f);
            Assert.AreEqual(0f, g.Speed);
            Assert.AreEqual(0f, g.Enemy);
            Assert.AreEqual(0f, g.EnemySpeed);
        }
    }
}
