using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>Marks a non-solid area walkers should still route around (pits).</summary>
    public interface INavBlocker
    {
        bool BlocksWalkers { get; }
    }

    /// <summary>
    /// On GameSystems: the room's walkable grid, read from physics inside the camera's Room Bounds.
    /// Walls = solid colliders that aren't characters (static, kinematic or bodiless), plus INavBlocker areas.
    /// Re-reads a few rows each frame so gates, push blocks and broken walls are picked up.
    /// </summary>
    public class RoomNavigation : MonoBehaviour, IDebugInfo
    {
        private static readonly Unity.Profiling.ProfilerMarker SweepMarker = new Unity.Profiling.ProfilerMarker("Garlic.RoomNavigation.Sweep");

        public static RoomNavigation Current { get; private set; }

        [Tooltip("Room area comes from this camera's Room Bounds.")]
        [SerializeField] private GameCamera gameCamera;
        [Tooltip("Area to use instead of the camera's Room Bounds. Empty = camera's.")]
        [SerializeField] private Collider2D areaOverride;

        [Header("Grid")]
        [Tooltip("Cell size (tiles). Smaller = fits tighter gaps, costs more.")]
        [SerializeField, Range(0.125f, 1f)] private float cellSize = 0.25f;
        [Tooltip("Rows re-read per frame. 0 = read once at start.")]
        [SerializeField, Min(0)] private int refreshRowsPerFrame = 4;

        [Header("Paths")]
        [Tooltip("Max cells searched per path. Higher = finds longer detours, costs more.")]
        [SerializeField, Min(100)] private int maxSearch = 4000;
        [Tooltip("Search a walker may start / end inside a wall and still find a path (cells).")]
        [SerializeField, Min(0)] private int snapCells = 4;
        [Tooltip("Seconds between path updates while detouring. Lower = reacts faster to a moving player.")]
        [SerializeField, Min(0.05f)] private float repathInterval = 0.5f;
        [Tooltip("Re-plan at once if the goal moved this far (tiles).")]
        [SerializeField, Min(0.1f)] private float repathDistance = 1.5f;
        [Tooltip("Corner counts as reached within this distance (tiles).")]
        [SerializeField, Min(0.05f)] private float waypointReach = 0.3f;

        public float RepathInterval => repathInterval;
        public float RepathDistance => repathDistance;
        public float WaypointReach => waypointReach;

        private NavGrid grid;
        private int nextRow;
        private int pathsThisSecond, pathsLastSecond, failedLastSecond, failedThisSecond;
        private float secondStartedAt;
        private readonly List<Collider2D> overlaps = new List<Collider2D>();
        private ContactFilter2D filter;

        public NavGrid Grid => grid;
        public bool Ready => grid != null;

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this) Current = null;
        }

        private void Start() => Build();

        /// <summary>Read the whole room now.</summary>
        public void Build()
        {
            Collider2D area = areaOverride != null ? areaOverride : gameCamera != null ? gameCamera.RoomBounds : null;
            if (area == null)
            {
                grid = null;
                GameLog.Write(LogCategory.World, "Navigation: no Room Bounds, enemies walk in straight lines.");
                return;
            }
            Bounds b = area.bounds;
            int width = Mathf.CeilToInt(b.size.x / cellSize), height = Mathf.CeilToInt(b.size.y / cellSize);
            grid = new NavGrid(b.min, cellSize, width, height);
            filter = new ContactFilter2D { useTriggers = true };
            for (int row = 0; row < height; row++) ReadRow(row);
            grid.RecomputeClearance();
            GameLog.Write(LogCategory.World,
                $"Navigation: {width}x{height} cells of {cellSize} tiles, {grid.BlockedCount} blocked.");
        }

        private void Update()
        {
            if (grid == null || refreshRowsPerFrame <= 0) return;
            using (SweepMarker.Auto()) // cost shows in the Profiler and FrameCostProbe
            {
                for (int i = 0; i < refreshRowsPerFrame; i++)
                {
                    ReadRow(nextRow);
                    if (++nextRow >= grid.Height)
                    {
                        nextRow = 0;
                        grid.RecomputeClearanceIfChanged(); // a full sweep done; skipped when no cell changed
                    }
                }
            }
            if (Time.unscaledTime - secondStartedAt >= 1f)
            {
                pathsLastSecond = pathsThisSecond;
                failedLastSecond = failedThisSecond;
                pathsThisSecond = failedThisSecond = 0;
                secondStartedAt = Time.unscaledTime;
            }
        }

        private void ReadRow(int y)
        {
            var size = new Vector2(cellSize, cellSize) * 0.9f; // a hair smaller: touching a wall's edge isn't inside it
            for (int x = 0; x < grid.Width; x++)
            {
                var cell = new Vector2Int(x, y);
                int count = Physics2D.OverlapBox(grid.CenterOf(cell), size, 0f, filter, overlaps);
                grid.SetBlocked(cell, AnyBlocks(count));
            }
        }

        private bool AnyBlocks(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Collider2D c = overlaps[i];
                if (c == null) continue;
                if (c.TryGetComponent(out INavBlocker blocker) && blocker.BlocksWalkers) return true;
                if (c.isTrigger) continue;
                Rigidbody2D body = c.attachedRigidbody;
                if (body == null || body.bodyType != RigidbodyType2D.Dynamic) return true; // characters are dynamic
            }
            return false;
        }

        // ---------- Queries ----------

        /// <summary>A body of this radius can slide straight from a to b. True when there's no grid.</summary>
        public bool ClearLine(Vector2 a, Vector2 b, float radius) => grid == null || grid.ClearLine(a, b, radius);

        /// <summary>Waypoints from → to (excluding the start). False = no grid or no way found.</summary>
        public bool FindPath(Vector2 from, Vector2 to, float radius, List<Vector2> into)
        {
            into.Clear();
            if (grid == null) return false;
            bool found = grid.FindPath(from, to, radius, into, maxSearch, snapCells);
            pathsThisSecond++;
            if (!found) failedThisSecond++;
            return found;
        }

        public string DebugTitle => "Navigation";

        public void AppendDebugInfo(StringBuilder into)
        {
            if (grid == null) { into.AppendLine("no grid (no Room Bounds): straight lines"); return; }
            into.Append(grid.Width).Append('x').Append(grid.Height).Append(" cells, ").Append(grid.BlockedCount).AppendLine(" blocked");
            into.Append("paths / s: ").Append(pathsLastSecond).Append("   failed: ").Append(failedLastSecond).AppendLine();
        }

#if UNITY_EDITOR
        // Blocked cells, while selected in play mode.
        private void OnDrawGizmosSelected()
        {
            if (grid == null) return;
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.35f);
            var size = new Vector3(grid.CellSize, grid.CellSize, 0f);
            for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                var c = new Vector2Int(x, y);
                if (grid.IsBlocked(c)) Gizmos.DrawCube(grid.CenterOf(c), size);
            }
        }
#endif
    }
}
