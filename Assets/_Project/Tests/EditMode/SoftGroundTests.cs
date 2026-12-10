using System.Collections.Generic;
using GarlicGame.World;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>SoftGroundRules / RegrowQueue: carved cells and regrow timing.</summary>
    public class SoftGroundTests
    {
        private static readonly Vector2 Quarter = new Vector2(0.25f, 0.25f);
        private readonly List<Vector2Int> cells = new List<Vector2Int>();

        [Test]
        public void HoleContainsTheWholeCircle()
        {
            // Every edge point lands in a removed cell.
            Vector2 center = new Vector2(1.13f, -0.41f);
            const float radius = 0.6f;
            SoftGroundRules.CellsTouchingCircle(center, radius, Quarter, cells);
            for (int i = 0; i < 64; i++)
            {
                float a = i / 64f * Mathf.PI * 2f;
                Vector2 edge = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (radius * 0.999f);
                var cell = new Vector2Int(Mathf.FloorToInt(edge.x / Quarter.x), Mathf.FloorToInt(edge.y / Quarter.y));
                Assert.Contains(cell, cells);
            }
        }

        [Test]
        public void HoleIsRoundNotSquare()
        {
            // Radius 0.6: right neighbour cell is reached; the bounding corner cell (0.71 away) stays.
            SoftGroundRules.CellsTouchingCircle(Vector2.zero, 0.6f, Quarter, cells);
            Assert.Contains(new Vector2Int(2, 0), cells);
            Assert.IsFalse(cells.Contains(new Vector2Int(2, 2)), "a square hole would take the corner too");
            Assert.IsFalse(cells.Contains(new Vector2Int(-3, -3)));
        }

        [Test]
        public void NoRadiusDigsNothing()
        {
            SoftGroundRules.CellsTouchingCircle(Vector2.one, 0f, Quarter, cells);
            Assert.AreEqual(0, cells.Count);
        }

        [Test]
        public void RegrowsWhenDue()
        {
            var queue = new RegrowQueue();
            queue.Schedule(new Vector2Int(1, 2), 5f);
            queue.TakeDue(4.9f, cells);
            Assert.AreEqual(0, cells.Count);
            queue.TakeDue(5f, cells);
            Assert.AreEqual(1, cells.Count);
            Assert.AreEqual(0, queue.Count);
        }

        [Test]
        public void DiggingAgainKeepsTheTunnelOpen()
        {
            // Re-passing an open cell delays its regrow.
            var queue = new RegrowQueue();
            var cell = new Vector2Int(0, 0);
            queue.Schedule(cell, 2f);
            queue.Schedule(cell, 3f);
            queue.TakeDue(2.5f, cells);
            Assert.AreEqual(0, cells.Count);
            Assert.IsTrue(queue.Contains(cell));
        }
    }
}
