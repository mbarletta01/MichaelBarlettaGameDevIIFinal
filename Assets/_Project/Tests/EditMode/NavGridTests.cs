using System.Collections.Generic;
using GarlicGame.World;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>NavGrid: walkable cells, clearance and paths around walls.</summary>
    public class NavGridTests
    {
        // 20x20 cells of 0.5 tiles = a 10x10 room at the origin.
        private static NavGrid Room() => new NavGrid(Vector2.zero, 0.5f, 20, 20);

        // A wall across x = 5 tiles, from y = 0 up to `topCell` (exclusive).
        private static void Wall(NavGrid grid, int topCell)
        {
            for (int y = 0; y < topCell; y++) grid.SetBlocked(new Vector2Int(10, y), true);
            grid.RecomputeClearance();
        }

        [Test]
        public void OpenRoomIsAStraightLine()
        {
            NavGrid grid = Room();
            Assert.IsTrue(grid.ClearLine(new Vector2(2f, 2f), new Vector2(8f, 8f), 0.3f));
            var path = new List<Vector2>();
            Assert.IsTrue(grid.FindPath(new Vector2(2f, 2f), new Vector2(8f, 8f), 0.3f, path));
            Assert.AreEqual(1, path.Count);
            Assert.AreEqual(new Vector2(8f, 8f), path[0]);
        }

        [Test]
        public void GoesAroundTheEndOfAWall()
        {
            NavGrid grid = Room();
            Wall(grid, 14); // gap at the top
            Vector2 from = new Vector2(2f, 2f), to = new Vector2(8f, 2f);
            Assert.IsFalse(grid.ClearLine(from, to, 0.3f));

            var path = new List<Vector2>();
            Assert.IsTrue(grid.FindPath(from, to, 0.3f, path));
            Assert.Greater(path.Count, 1, "needs at least one corner");
            Assert.AreEqual(to, path[path.Count - 1]);
            foreach (Vector2 p in path) Assert.IsFalse(grid.IsBlocked(grid.CellAt(p)));
            // Every leg is walkable.
            Vector2 at = from;
            foreach (Vector2 p in path) { Assert.IsTrue(grid.ClearLine(at, p, 0.3f), $"{at} -> {p}"); at = p; }
        }

        [Test]
        public void SealedWallHasNoPath()
        {
            NavGrid grid = Room();
            Wall(grid, 20);
            var path = new List<Vector2>();
            Assert.IsFalse(grid.FindPath(new Vector2(2f, 2f), new Vector2(8f, 2f), 0.3f, path));
        }

        [Test]
        public void WideBodiesSkipNarrowGaps()
        {
            NavGrid grid = Room();
            Wall(grid, 20);
            grid.SetBlocked(new Vector2Int(10, 10), false); // a one-cell (half-tile) hole
            grid.RecomputeClearance();
            var path = new List<Vector2>();
            Assert.IsFalse(grid.FindPath(new Vector2(2f, 5f), new Vector2(8f, 5f), 0.6f, path), "a big body doesn't fit");
        }

        [Test]
        public void StartInsideAWallSnapsOut()
        {
            NavGrid grid = Room();
            Wall(grid, 14);
            var path = new List<Vector2>();
            Assert.IsTrue(grid.FindPath(new Vector2(5.2f, 2f), new Vector2(2f, 2f), 0.2f, path));
        }

        [Test]
        public void SettingTheSameValue_DoesNotMarkStale()
        {
            NavGrid grid = Room();
            Assert.IsFalse(grid.ClearanceStale, "fresh grid is computed");
            grid.SetBlocked(new Vector2Int(3, 3), false); // already open
            Assert.IsFalse(grid.ClearanceStale);
            Assert.IsFalse(grid.RecomputeClearanceIfChanged(), "nothing to do");
        }

        [Test]
        public void RealChange_RecomputesOnce()
        {
            NavGrid grid = Room();
            var cell = new Vector2Int(5, 5);
            grid.SetBlocked(cell, true);
            Assert.IsTrue(grid.ClearanceStale);
            Assert.IsTrue(grid.RecomputeClearanceIfChanged());
            Assert.IsFalse(grid.Fits(cell, 1), "blocked cell has no clearance after the recompute");
            Assert.IsFalse(grid.RecomputeClearanceIfChanged(), "second call: nothing changed");
        }

        [Test]
        public void RepeatedPaths_SameResult()
        {
            // Buffers are reused between calls: results must not leak from one path into the next.
            NavGrid grid = Room();
            Wall(grid, 14);
            var first = new List<Vector2>();
            var second = new List<Vector2>();
            Assert.IsTrue(grid.FindPath(new Vector2(2f, 2f), new Vector2(8f, 2f), 0.2f, first));
            Assert.IsTrue(grid.FindPath(new Vector2(2f, 9f), new Vector2(8f, 9f), 0.2f, new List<Vector2>()), "a different path in between");
            Assert.IsTrue(grid.FindPath(new Vector2(2f, 2f), new Vector2(8f, 2f), 0.2f, second));
            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void FailedPath_DoesNotBreakTheNext()
        {
            NavGrid grid = Room();
            Wall(grid, 20); // full wall: no way across
            Assert.IsFalse(grid.FindPath(new Vector2(2f, 5f), new Vector2(8f, 5f), 0.2f, new List<Vector2>()));
            var path = new List<Vector2>();
            Assert.IsTrue(grid.FindPath(new Vector2(2f, 2f), new Vector2(2f, 8f), 0.2f, path), "same side still works");
            Assert.AreEqual(new Vector2(2f, 8f), path[path.Count - 1]);
        }
    }
}
