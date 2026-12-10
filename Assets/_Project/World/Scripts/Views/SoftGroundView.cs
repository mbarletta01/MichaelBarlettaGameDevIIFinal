using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace GarlicGame.World
{
    /// <summary>Placeholder dig effects: dirt specks on carve, and on sealing ground a fading-in ghost before refill. Numbers: SoftGroundConfig.</summary>
    [RequireComponent(typeof(SoftGround))]
    public class SoftGroundView : MonoBehaviour
    {
        private SoftGround ground;
        private Tilemap ghosts; // a copy layer with no collision, drawn over the ground
        private readonly HashSet<Vector2Int> shown = new HashSet<Vector2Int>();
        private readonly List<Vector2Int> gone = new List<Vector2Int>();

        private void Awake()
        {
            ground = GetComponent<SoftGround>();
            CreateGhostLayer();
        }

        private void OnEnable() => ground.Carved += OnCarved;
        private void OnDisable() => ground.Carved -= OnCarved;

        private void OnCarved(Vector2 at, int cells)
        {
            SoftGroundConfig look = ground.Config;
            int specks = Mathf.CeilToInt(cells * look.SpecksPerCell);
            SparkBurst.Spawn(at, Vector2.zero, 360f, specks, look.SpeckSpeed, 8f, look.SpeckLifetime, look.SpeckSize,
                look.DirtColor);
        }

        /// <summary>Fade closing cells in over Warn Before; clear sealed ghosts.</summary>
        private void LateUpdate()
        {
            SoftGroundConfig look = ground.Config;
            if (look == null || !look.Regrows || look.WarnBefore <= 0f)
            {
                if (shown.Count > 0) ClearGhosts();
                return;
            }

            foreach (KeyValuePair<Vector2Int, float> pending in ground.PendingRegrowth)
            {
                float left = pending.Value - Time.time;
                if (left > look.WarnBefore) continue;
                var cell = (Vector3Int)pending.Key;
                if (shown.Add(pending.Key))
                {
                    ghosts.SetTile(cell, ground.DugTile(pending.Key));
                    ghosts.SetTileFlags(cell, TileFlags.None); // so its colour can change
                }
                float alpha = look.WarnMaxAlpha * (1f - Mathf.Clamp01(left / look.WarnBefore));
                ghosts.SetColor(cell, new Color(1f, 1f, 1f, alpha));
            }

            // Sealed or re-dug: remove the ghost.
            gone.Clear();
            foreach (Vector2Int cell in shown)
            {
                bool stillClosing = ground.PendingRegrowth.TryGetValue(cell, out float due) && due - Time.time <= look.WarnBefore;
                if (!stillClosing) gone.Add(cell);
            }
            foreach (Vector2Int cell in gone)
            {
                ghosts.SetTile((Vector3Int)cell, null);
                shown.Remove(cell);
            }
        }

        private void ClearGhosts()
        {
            foreach (Vector2Int cell in shown) ghosts.SetTile((Vector3Int)cell, null);
            shown.Clear();
        }

        // Sibling tilemap, drawn just above, no collider.
        private void CreateGhostLayer()
        {
            var go = new GameObject(name + "_ClosingGhosts");
            go.transform.SetParent(transform.parent, false);
            go.transform.localPosition = transform.localPosition;
            ghosts = go.AddComponent<Tilemap>();
            var renderer = go.AddComponent<TilemapRenderer>();
            var source = GetComponent<TilemapRenderer>();
            if (source != null)
            {
                renderer.sortingLayerID = source.sortingLayerID;
                renderer.sortingOrder = source.sortingOrder + 1;
                renderer.mode = source.mode;
                renderer.sharedMaterial = source.sharedMaterial;
            }
        }
    }
}
