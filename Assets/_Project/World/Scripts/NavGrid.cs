using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// Walkable grid of a room + A* paths. Rules only: RoomNavigation fills it from physics.
    /// Clearance = how far each cell is from the nearest wall, so wide bodies avoid narrow gaps.
    /// Path buffers are reused (one path at a time, main thread only).
    /// </summary>
    public class NavGrid
    {
        public readonly Vector2 Origin; // world position of cell (0,0)'s bottom-left corner
        public readonly float CellSize;
        public readonly int Width, Height;

        private readonly bool[] blocked;
        private readonly int[] clearance; // cells to the nearest blocked cell (0 = blocked)

        private const int Straight = 10, Diagonal = 14; // A* step costs (x10 = integer octile)

        // Reused every call: no per-path / per-sweep garbage.
        private readonly Queue<int> clearanceQueue = new Queue<int>();
        private readonly List<Vector2Int> pathCells = new List<Vector2Int>();
        private readonly List<Vector2> pathPoints = new List<Vector2>();
        private readonly MinHeap open = new MinHeap();
        private readonly Dictionary<int, int> cameFrom = new Dictionary<int, int>();
        private readonly Dictionary<int, int> cost = new Dictionary<int, int>();
        private bool clearanceStale; // SetBlocked changed a cell since the last recompute

        public NavGrid(Vector2 origin, float cellSize, int width, int height)
        {
            Origin = origin;
            CellSize = Mathf.Max(0.01f, cellSize);
            Width = Mathf.Max(1, width);
            Height = Mathf.Max(1, height);
            blocked = new bool[Width * Height];
            clearance = new int[Width * Height];
            RecomputeClearance();
        }

        public int BlockedCount
        {
            get
            {
                int n = 0;
                foreach (bool b in blocked) if (b) n++;
                return n;
            }
        }

        // ---------- Cells ----------

        public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < Width && c.y < Height;
        public Vector2Int CellAt(Vector2 world) =>
            new Vector2Int(Mathf.FloorToInt((world.x - Origin.x) / CellSize), Mathf.FloorToInt((world.y - Origin.y) / CellSize));
        public Vector2 CenterOf(Vector2Int c) => Origin + new Vector2((c.x + 0.5f) * CellSize, (c.y + 0.5f) * CellSize);

        public bool IsBlocked(Vector2Int c) => !InBounds(c) || blocked[c.x + c.y * Width];
        public void SetBlocked(Vector2Int c, bool value)
        {
            if (!InBounds(c)) return;
            int i = c.x + c.y * Width;
            if (blocked[i] == value) return;
            blocked[i] = value;
            clearanceStale = true;
        }

        /// <summary>A cell changed since the last RecomputeClearance.</summary>
        public bool ClearanceStale => clearanceStale;

        /// <summary>Recompute only if a cell changed. True = recomputed.</summary>
        public bool RecomputeClearanceIfChanged()
        {
            if (!clearanceStale) return false;
            RecomputeClearance();
            return true;
        }

        /// <summary>Call after SetBlocked changes, before finding paths. Always recomputes.</summary>
        public void RecomputeClearance()
        {
            // Breadth-first from every blocked cell (and the grid edge), 8-way = Chebyshev distance.
            clearanceStale = false;
            Queue<int> queue = clearanceQueue;
            queue.Clear();
            for (int i = 0; i < clearance.Length; i++)
            {
                int x = i % Width, y = i / Width;
                bool edge = x == 0 || y == 0 || x == Width - 1 || y == Height - 1;
                if (blocked[i]) { clearance[i] = 0; queue.Enqueue(i); }
                else if (edge) { clearance[i] = 1; queue.Enqueue(i); }
                else clearance[i] = int.MaxValue;
            }
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                int x = i % Width, y = i / Width;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= Width || ny >= Height) continue;
                    int n = nx + ny * Width;
                    if (clearance[n] > clearance[i] + 1) { clearance[n] = clearance[i] + 1; queue.Enqueue(n); }
                }
            }
        }

        /// <summary>Clearance a body of this radius needs (cells).</summary>
        public int NeededClearance(float radius) => Mathf.Max(1, Mathf.CeilToInt(radius / CellSize + 0.5f));

        public bool Fits(Vector2Int c, int needed) => InBounds(c) && clearance[c.x + c.y * Width] >= needed;

        // ---------- Queries ----------

        /// <summary>A body of this radius can slide straight from a to b.</summary>
        public bool ClearLine(Vector2 a, Vector2 b, float radius)
        {
            int needed = NeededClearance(radius);
            float length = Vector2.Distance(a, b);
            int steps = Mathf.Max(1, Mathf.CeilToInt(length / (CellSize * 0.5f)));
            for (int i = 0; i <= steps; i++)
                if (!Fits(CellAt(Vector2.Lerp(a, b, i / (float)steps)), needed)) return false;
            return true;
        }

        /// <summary>
        /// Path from → to as world waypoints (smoothed, excluding the start). False = no way found.
        /// Starts / ends inside walls snap to the nearest open cell within `snapCells`.
        /// </summary>
        public bool FindPath(Vector2 from, Vector2 to, float radius, List<Vector2> into, int maxExpanded = 4000, int snapCells = 4)
        {
            into.Clear();
            int needed = NeededClearance(radius);
            if (!TryNearestFitting(CellAt(from), needed, snapCells, out Vector2Int start)) return false;
            if (!TryNearestFitting(CellAt(to), needed, snapCells, out Vector2Int goal)) return false;

            List<Vector2Int> cells = pathCells;
            cells.Clear();
            if (!AStar(start, goal, needed, maxExpanded, cells)) return false;

            // Smooth: keep only the corners a straight slide can't skip.
            List<Vector2> points = pathPoints;
            points.Clear();
            foreach (Vector2Int c in cells) points.Add(CenterOf(c));
            points.Add(to);
            Vector2 anchor = from;
            for (int i = 0; i < points.Count - 1; i++)
            {
                if (ClearLine(anchor, points[i + 1], radius)) continue;
                into.Add(points[i]);
                anchor = points[i];
            }
            into.Add(to);
            return true;
        }

        private bool TryNearestFitting(Vector2Int c, int needed, int maxRing, out Vector2Int found)
        {
            for (int ring = 0; ring <= maxRing; ring++)
            {
                float best = float.MaxValue;
                found = c;
                for (int dy = -ring; dy <= ring; dy++)
                for (int dx = -ring; dx <= ring; dx++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != ring) continue; // ring outline only
                    var n = new Vector2Int(c.x + dx, c.y + dy);
                    float d = dx * dx + dy * dy;
                    if (d < best && Fits(n, needed)) { best = d; found = n; }
                }
                if (best < float.MaxValue) return true;
            }
            found = c;
            return false;
        }

        private bool AStar(Vector2Int start, Vector2Int goal, int needed, int maxExpanded, List<Vector2Int> into)
        {
            open.Clear();
            cameFrom.Clear();
            cost.Clear();
            cost[Index(start)] = 0;
            open.Push(Index(start), Heuristic(start, goal));
            int expanded = 0;

            while (open.Count > 0 && expanded++ < maxExpanded)
            {
                int current = open.Pop();
                if (current == Index(goal))
                {
                    for (int i = current; i != Index(start); i = cameFrom[i]) into.Add(CellOf(i));
                    into.Reverse();
                    return true;
                }
                Vector2Int c = CellOf(current);
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var n = new Vector2Int(c.x + dx, c.y + dy);
                    if (!Fits(n, needed)) continue;
                    bool diagonal = dx != 0 && dy != 0;
                    // No corner cutting.
                    if (diagonal && (!Fits(new Vector2Int(c.x + dx, c.y), needed) || !Fits(new Vector2Int(c.x, c.y + dy), needed))) continue;
                    int next = Index(n);
                    int newCost = cost[current] + (diagonal ? Diagonal : Straight);
                    if (cost.TryGetValue(next, out int old) && old <= newCost) continue;
                    cost[next] = newCost;
                    cameFrom[next] = current;
                    open.Push(next, newCost + Heuristic(n, goal));
                }
            }
            return false;
        }

        private int Index(Vector2Int c) => c.x + c.y * Width;
        private Vector2Int CellOf(int i) => new Vector2Int(i % Width, i / Width);

        private static int Heuristic(Vector2Int a, Vector2Int b)
        {
            int dx = Mathf.Abs(a.x - b.x), dy = Mathf.Abs(a.y - b.y);
            return Straight * Mathf.Max(dx, dy) + (Diagonal - Straight) * Mathf.Min(dx, dy);
        }

        /// <summary>Binary heap of (item, priority), lowest first.</summary>
        private class MinHeap
        {
            private readonly List<(int item, int priority)> items = new List<(int, int)>();
            public int Count => items.Count;
            public void Clear() => items.Clear();

            public void Push(int item, int priority)
            {
                items.Add((item, priority));
                int i = items.Count - 1;
                while (i > 0)
                {
                    int parent = (i - 1) / 2;
                    if (items[parent].priority <= items[i].priority) break;
                    (items[parent], items[i]) = (items[i], items[parent]);
                    i = parent;
                }
            }

            public int Pop()
            {
                int top = items[0].item;
                items[0] = items[items.Count - 1];
                items.RemoveAt(items.Count - 1);
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1, r = l + 1, smallest = i;
                    if (l < items.Count && items[l].priority < items[smallest].priority) smallest = l;
                    if (r < items.Count && items[r].priority < items[smallest].priority) smallest = r;
                    if (smallest == i) break;
                    (items[smallest], items[i]) = (items[i], items[smallest]);
                    i = smallest;
                }
                return top;
            }
        }
    }
}
