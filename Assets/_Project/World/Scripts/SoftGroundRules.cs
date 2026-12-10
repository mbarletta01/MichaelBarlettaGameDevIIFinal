using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>Diggable ground maths, plain C# (tested): cells a hole removes, regrow timing.</summary>
    public static class SoftGroundRules
    {
        /// <summary>
        /// Every cell a circle touches, in ground space. Cell (x, y) = [x·w, (x+1)·w) × [y·h, (y+1)·h).
        /// Touching, not center-inside: no leftover corners.
        /// </summary>
        public static void CellsTouchingCircle(Vector2 center, float radius, Vector2 cellSize, List<Vector2Int> into)
        {
            into.Clear();
            if (radius <= 0f || cellSize.x <= 0f || cellSize.y <= 0f) return;

            int minX = Mathf.FloorToInt((center.x - radius) / cellSize.x);
            int maxX = Mathf.FloorToInt((center.x + radius) / cellSize.x);
            int minY = Mathf.FloorToInt((center.y - radius) / cellSize.y);
            int maxY = Mathf.FloorToInt((center.y + radius) / cellSize.y);
            float radiusSq = radius * radius;

            for (int x = minX; x <= maxX; x++)
            for (int y = minY; y <= maxY; y++)
            {
                // Closest cell point inside the circle = touched.
                float nearX = Mathf.Clamp(center.x, x * cellSize.x, (x + 1) * cellSize.x);
                float nearY = Mathf.Clamp(center.y, y * cellSize.y, (y + 1) * cellSize.y);
                float dx = center.x - nearX, dy = center.y - nearY;
                if (dx * dx + dy * dy < radiusSq) into.Add(new Vector2Int(x, y));
            }
        }
    }

    /// <summary>Dug cells waiting to regrow. Re-digging pushes the time back.</summary>
    public class RegrowQueue
    {
        private readonly Dictionary<Vector2Int, float> due = new Dictionary<Vector2Int, float>();
        private readonly List<Vector2Int> scratch = new List<Vector2Int>();

        public int Count => due.Count;

        /// <summary>Cell → the time it grows back.</summary>
        public IReadOnlyDictionary<Vector2Int, float> Due => due;

        public bool Contains(Vector2Int cell) => due.ContainsKey(cell);

        /// <summary>Regrow `cell` at `time` (replaces earlier).</summary>
        public void Schedule(Vector2Int cell, float time) => due[cell] = time;

        /// <summary>Move cells due by `now` into `into`.</summary>
        public void TakeDue(float now, List<Vector2Int> into)
        {
            into.Clear();
            scratch.Clear();
            foreach (KeyValuePair<Vector2Int, float> pair in due)
                if (pair.Value <= now) scratch.Add(pair.Key);
            foreach (Vector2Int cell in scratch)
            {
                due.Remove(cell);
                into.Add(cell);
            }
        }
    }
}
