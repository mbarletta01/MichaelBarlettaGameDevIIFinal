using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.World;
using UnityEngine;

namespace GarlicGame.Enemies
{
    // EnemyBase, NAVIGATION: walk around walls on the way to a point (RoomNavigation). Straight line when clear.
    public abstract partial class EnemyBase
    {
        private readonly List<Vector2> path = new List<Vector2>();
        private int pathIndex;
        private float repathAt;
        private Vector2 pathGoal;
        private Collider2D footprint; // the solid body collider: what actually bumps into walls

        /// <summary>Following a detour right now (F2 label, debug).</summary>
        protected bool IsDetouring => pathIndex < path.Count;

        /// <summary>Where to head now (body-center space) to reach `point`: the point itself, or the next corner around a wall.</summary>
        protected Vector2 NextStepToward(Vector2 point)
        {
            RoomNavigation nav = RoomNavigation.Current;
            if (nav == null || !nav.Ready) return point;

            Vector2 feetOffset = BodyCenter - FootprintCenter;
            Vector2 from = FootprintCenter, to = point - feetOffset;
            float radius = FootprintRadius;

            if (nav.ClearLine(from, to, radius))
            {
                path.Clear();
                pathIndex = 0;
                return point;
            }

            if (Time.time >= repathAt || path.Count == 0 || Vector2.Distance(to, pathGoal) > nav.RepathDistance)
            {
                repathAt = Time.time + nav.RepathInterval;
                pathGoal = to;
                pathIndex = 0;
                if (!nav.FindPath(from, to, radius, path)) return point; // no way around: push straight, as before
            }

            // Next corner reached, or the one after is already in sight.
            while (pathIndex < path.Count - 1 &&
                   (Vector2.Distance(from, path[pathIndex]) <= nav.WaypointReach || nav.ClearLine(from, path[pathIndex + 1], radius)))
                pathIndex++;
            return pathIndex < path.Count ? path[pathIndex] + feetOffset : point;
        }

        private Vector2 FootprintCenter => Footprint != null ? (Vector2)Footprint.bounds.center : Body.position;

        private float FootprintRadius
        {
            get
            {
                if (Footprint == null) return 0.3f * BodyScale.Size(transform);
                Vector3 e = Footprint.bounds.extents;
                return Mathf.Max(e.x, e.y);
            }
        }

        private Collider2D Footprint
        {
            get
            {
                if (footprint != null) return footprint;
                foreach (Collider2D c in GetComponents<Collider2D>())
                    if (!c.isTrigger) return footprint = c;
                return null;
            }
        }
    }
}
