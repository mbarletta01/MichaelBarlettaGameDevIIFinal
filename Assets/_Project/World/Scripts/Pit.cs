using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>Something that can be in the air over a pit (ricochet / pinball trips). Pits ignore it then.</summary>
    public interface IAirborne
    {
        bool IsAirborne { get; }
    }

    /// <summary>
    /// A hole in the floor. Trigger collider(s) on this object = the hole: a Box, a Polygon, or a pit Tilemap's collider.
    /// Grounded characters whose feet end up over it fall (PitFaller). Walkers route around it (RoomNavigation).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Pit : MonoBehaviour, INavBlocker
    {
        private static readonly List<Pit> All = new List<Pit>();

        private Collider2D[] areas;

        public bool BlocksWalkers => isActiveAndEnabled;

        private void Awake()
        {
            areas = GetComponents<Collider2D>();
            foreach (Collider2D area in areas) area.isTrigger = true; // a hole, not a wall
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public bool Contains(Vector2 point)
        {
            foreach (Collider2D area in areas)
                if (area != null && area.enabled && area.OverlapPoint(point)) return true;
            return false;
        }

        /// <summary>Any pit under this point.</summary>
        public static bool AnyContains(Vector2 point)
        {
            foreach (Pit pit in All)
                if (pit != null && pit.Contains(point)) return true;
            return false;
        }

        /// <summary>Any pit within `margin` of this point (sampled ring).</summary>
        public static bool AnyNear(Vector2 point, float margin)
        {
            if (AnyContains(point)) return true;
            if (margin <= 0f) return false;
            const int samples = 8;
            for (int i = 0; i < samples; i++)
            {
                float a = i * Mathf.PI * 2f / samples;
                if (AnyContains(point + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * margin)) return true;
            }
            return false;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.1f, 0.05f, 0.2f, 0.6f);
            foreach (Collider2D area in GetComponents<Collider2D>())
                if (area != null) Gizmos.DrawCube(area.bounds.center, area.bounds.size);
        }
    }
}
