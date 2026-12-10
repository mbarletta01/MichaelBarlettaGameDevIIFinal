using System;
using System.Collections.Generic;
using System.Text;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace GarlicGame.World
{
    /// <summary>
    /// Spin-drillable ground: tilemap of quarter-tile dirt cells, solid until carved. Paint with the Tile Palette.
    ///   Carve   SoftGround.CarveEverywhere(point, radius) (today: the spin). Collision updates at once.
    ///   Regrow  Regrow After >= 0: cells refill after the digger leaves; never on someone.
    /// A wall to everything else. Holes aren't saved. SoftGroundView adds effects.
    /// Needs Tilemap + Renderer + TilemapCollider2D under a 0.25-cell Grid, no rotation / scale (see prefab).
    /// </summary>
    [RequireComponent(typeof(Tilemap), typeof(TilemapCollider2D))]
    public class SoftGround : MonoBehaviour, IDebugInfo
    {
        private static readonly List<SoftGround> Registered = new List<SoftGround>();

        [SerializeField] private SoftGroundConfig config;

        private Tilemap tilemap;
        private TilemapCollider2D tilemapCollider;
        private readonly Dictionary<Vector2Int, TileBase> dug = new Dictionary<Vector2Int, TileBase>(); // cell → what to put back
        private readonly RegrowQueue regrow = new RegrowQueue();
        private readonly List<Vector2Int> cells = new List<Vector2Int>();
        private readonly List<Collider2D> overlaps = new List<Collider2D>();
        // Solid player / enemy colliders: the only things soft ground waits for.
        private static readonly ContactFilter2D Characters =
            PhysicsLayers.Filter(PhysicsLayers.Mask(PhysicsLayers.Player, PhysicsLayers.Enemy), triggers: false);

        private float lastCarveTime = -10f;
        private int dugThisBurst, regrewThisBurst;

        /// <summary>Every enabled patch in the loaded scenes.</summary>
        public static IReadOnlyList<SoftGround> Active => Registered;

        /// <summary>Cells just dug: center and count. For views.</summary>
        public event Action<Vector2, int> Carved;

        public SoftGroundConfig Config => config;
        public Tilemap Tilemap => tilemap;

        /// <summary>Dug cells waiting to refill, with due times.</summary>
        public IReadOnlyDictionary<Vector2Int, float> PendingRegrowth => regrow.Due;

        /// <summary>Tile a dug cell regrows as (null if not dug).</summary>
        public TileBase DugTile(Vector2Int cell) => dug.TryGetValue(cell, out TileBase tile) ? tile : null;

        /// <summary>Is this collider a patch of soft ground?</summary>
        public static bool Owns(Collider2D c) => c != null && c.GetComponent<SoftGround>() != null;

        /// <summary>Carve in every patch it touches. Returns cells removed.</summary>
        public static int CarveEverywhere(Vector2 worldCenter, float radius)
        {
            int total = 0;
            foreach (SoftGround ground in Registered) total += ground.Carve(worldCenter, radius);
            return total;
        }

        private void OnValidate() => ConfigAutoAssign.Fill(ref config, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref config, this);
            tilemap = GetComponent<Tilemap>();
            tilemapCollider = GetComponent<TilemapCollider2D>();
            if (config == null) Debug.LogError($"{name}: SoftGround has no SoftGroundConfig.", this);
        }

        private void OnEnable() => Registered.Add(this);
        private void OnDisable() => Registered.Remove(this);

        /// <summary>Carve a hole here (world, radius in tiles). Returns cells removed.</summary>
        public int Carve(Vector2 worldCenter, float radius)
        {
            if (config == null) return 0;
            Vector2 local = transform.InverseTransformPoint(worldCenter);
            SoftGroundRules.CellsTouchingCircle(local, radius, tilemap.layoutGrid.cellSize, cells);

            int removed = 0;
            Vector2 sum = Vector2.zero;
            float regrowAt = Time.time + config.RegrowAfter;
            foreach (Vector2Int cell in cells)
            {
                var at = (Vector3Int)cell;
                TileBase tile = tilemap.GetTile(at);
                if (tile != null)
                {
                    dug[cell] = tile;
                    tilemap.SetTile(at, null);
                    removed++;
                    sum += (Vector2)tilemap.GetCellCenterWorld(at);
                }
                // Restart the clock: tunnel stays open while the digger is in it.
                if (config.Regrows && dug.ContainsKey(cell)) regrow.Schedule(cell, regrowAt);
            }
            if (removed == 0) return 0;

            tilemapCollider.ProcessTilemapChanges(); // the hole is open to physics this step, not next frame
            ReportDigging(removed);
            SafeEvent.Raise(Carved, sum / removed, removed, this);
            return removed;
        }

        private void FixedUpdate()
        {
            if (regrow.Count == 0) return;
            regrow.TakeDue(Time.time, cells);
            int grown = 0;
            foreach (Vector2Int cell in cells)
            {
                if (SomeoneIsIn(cell))
                {
                    regrow.Schedule(cell, Time.time + config.RegrowRetry); // never close on top of anyone
                    continue;
                }
                tilemap.SetTile((Vector3Int)cell, dug[cell]);
                dug.Remove(cell);
                grown++;
            }
            if (grown == 0) return;

            tilemapCollider.ProcessTilemapChanges();
            regrewThisBurst += grown;
            if (regrow.Count == 0)
            {
                GameLog.Write(LogCategory.World, $"{name} sealed back up ({regrewThisBurst} cells grew back " +
                    $"{config.RegrowAfter:0.##}s after being dug)", this);
                regrewThisBurst = 0;
            }
        }

        /// <summary>A moving body overlaps this cell.</summary>
        private bool SomeoneIsIn(Vector2Int cell)
        {
            Vector2 center = tilemap.GetCellCenterWorld((Vector3Int)cell);
            Vector2 size = tilemap.layoutGrid.cellSize * 0.95f;
            Physics2D.OverlapBox(center, size, 0f, Characters, overlaps);
            foreach (Collider2D c in overlaps)
                if (c.attachedRigidbody != null && c.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic) return true;
            return false;
        }

        // One log line per digging burst.
        private void ReportDigging(int removed)
        {
            if (Time.time - lastCarveTime > 0.5f)
            {
                GameLog.Write(LogCategory.World, $"{name} being dug" +
                    (config.Regrows ? $" (fills back in {config.RegrowAfter:0.##}s after you pass)" : " (stays dug)"), this);
                dugThisBurst = 0;
            }
            lastCarveTime = Time.time;
            dugThisBurst += removed;
        }

        public string DebugTitle => name;

        public void AppendDebugInfo(StringBuilder into)
        {
            into.Append("dug: ").Append(dug.Count).Append(" cells   this dig: ").Append(dugThisBurst);
            into.Append("   regrow: ").AppendLine(config != null && config.Regrows
                ? $"after {config.RegrowAfter:0.##}s ({regrow.Count} waiting)" : "never");
        }

        // Reset each Play (domain reload may be off).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Registered.Clear();
    }
}
