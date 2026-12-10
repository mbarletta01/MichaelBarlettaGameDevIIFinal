using GarlicGame.Enemies;
using GarlicGame.World;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>Where a drop lands: a random spot near the drop spot, never in a wall or pit, never past a wall.</summary>
    public static class DropPlacement
    {
        // Random spots tried before falling back to the drop spot itself.
        private const int Attempts = 3;

        /// <summary>
        /// A safe landing within `distance`, else the drop spot. False = even the drop spot is unsafe
        /// (enemy died over a pit): nothing should land.
        /// </summary>
        public static bool TryFindLanding(Vector2 dropSpot, float distance, float clearance, out Vector2 landing)
        {
            for (int i = 0; i < Attempts; i++)
            {
                Vector2 wanted = dropSpot + Random.insideUnitCircle * distance;
                if (IsSafe(dropSpot, wanted, clearance)) { landing = wanted; return true; }
            }
            landing = dropSpot;
            return !Pit.AnyNear(dropSpot, clearance);
        }

        private static bool IsSafe(Vector2 from, Vector2 to, float clearance) =>
            !Pit.AnyNear(to, clearance) && !Scenery.Overlaps(to, clearance) && !Scenery.LineBlocked(from, to);
    }
}
