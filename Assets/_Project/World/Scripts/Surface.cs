using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// A patch of special floor (sticky, hot...). Trigger collider(s) on this object = the patch: Box, Polygon or a Tilemap collider.
    /// Characters with a SurfaceContact read it at their feet. What it does = its SurfaceDefinition.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Surface : MonoBehaviour
    {
        private static readonly List<Surface> All = new List<Surface>();
        private static readonly List<Surface> Hits = new List<Surface>();
        private static readonly List<int> HitPriorities = new List<int>();

        [Tooltip("What this floor is (sticky, hot, mat...).")]
        [SerializeField] private SurfaceDefinition definition;

        private Collider2D[] areas;

        public SurfaceDefinition Definition => definition;

        private void Awake()
        {
            areas = GetComponents<Collider2D>();
            foreach (Collider2D area in areas) area.isTrigger = true; // floor, not a wall
            if (definition == null) Debug.LogError($"{name}: Surface has no SurfaceDefinition.", this);
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public bool Contains(Vector2 point)
        {
            foreach (Collider2D area in areas)
                if (area != null && area.enabled && area.OverlapPoint(point)) return true;
            return false;
        }

        /// <summary>The surface under this point (highest priority), or null for normal floor.</summary>
        public static Surface At(Vector2 point)
        {
            Hits.Clear();
            HitPriorities.Clear();
            foreach (Surface surface in All)
            {
                if (surface == null || surface.definition == null || !surface.Contains(point)) continue;
                Hits.Add(surface);
                HitPriorities.Add(surface.definition.Priority);
            }
            int best = SurfaceRules.Pick(HitPriorities);
            return best >= 0 ? Hits[best] : null;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.6f, 0.9f, 1f, 0.35f);
            foreach (Collider2D area in GetComponents<Collider2D>())
                if (area != null) Gizmos.DrawCube(area.bounds.center, area.bounds.size);
        }

        // Reset each Play (domain reload may be off).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();
    }
}
