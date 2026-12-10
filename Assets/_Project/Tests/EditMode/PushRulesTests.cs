using GarlicGame.World;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>PushRules: four-way direction, steps, cells.</summary>
    public class PushRulesTests
    {
        [Test]
        public void SnapsToTheBiggerAxis()
        {
            Assert.AreEqual(Vector2Int.right, PushRules.Snap(new Vector2(0.9f, 0.3f)));
            Assert.AreEqual(Vector2Int.down, PushRules.Snap(new Vector2(0.2f, -0.8f)));
            Assert.AreEqual(Vector2Int.left, PushRules.Snap(new Vector2(-1f, 1f)), "a tie goes sideways");
            Assert.AreEqual(Vector2Int.zero, PushRules.Snap(Vector2.zero));
        }

        [Test]
        public void LightMovesOneHeavySlides()
        {
            Assert.AreEqual(1, PushRules.Steps(false, 30));
            Assert.AreEqual(30, PushRules.Steps(true, 30));
            Assert.AreEqual(1, PushRules.Steps(true, 0), "heavy always at least one");
        }

        [Test]
        public void PullStopsNextToThePuller()
        {
            // Block 4 tiles above the puller, pulled down: 3 tiles, ends adjacent.
            Assert.AreEqual(3, PushRules.PullSteps(new Vector2Int(21, 6), new Vector2Int(21, 2), Vector2Int.down));
            Assert.AreEqual(0, PushRules.PullSteps(new Vector2Int(5, 3), new Vector2Int(4, 3), Vector2Int.left), "already next to you");
            Assert.AreEqual(2, PushRules.PullSteps(new Vector2Int(5, 3), new Vector2Int(2, 5), Vector2Int.left), "only the pull's axis counts");
        }

        [Test]
        public void CellsAndPositionsMatch()
        {
            Vector2Int cell = PushRules.CellAt(new Vector2(29.5f, 1.5f));
            Assert.AreEqual(new Vector2Int(29, 1), cell);
            Assert.AreEqual(new Vector2(29.5f, 1f), PushRules.FeetOf(cell));
            Assert.AreEqual(new Vector2(29.5f, 1.5f), PushRules.CenterOf(cell));
            Assert.AreEqual(new Vector2Int(-3, -1), PushRules.CellAt(new Vector2(-2.5f, -0.5f)), "negative cells floor down");
        }
    }
}
