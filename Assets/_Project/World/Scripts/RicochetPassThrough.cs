using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Marks a solid object the ricochet flies straight through: a puzzle switch, a small post. Without it every
    /// solid thing without a moving body counts as a wall, so a switch near the route makes the curve bend or
    /// straighten around it, or bumps the garlic off its line, and the beat lands at the wrong moment.
    ///
    /// Only the ricochet's trips pass through. The object can still be hit as a target. The pinball still bounces
    /// off it and the spin still grinds against it, because those puzzles need it solid.
    /// </summary>
    [DisallowMultipleComponent]
    public class RicochetPassThrough : MonoBehaviour
    {
        private static readonly List<RicochetPassThrough> Marked = new List<RicochetPassThrough>();

        /// <summary>Every enabled marker in the loaded scenes.</summary>
        public static IReadOnlyList<RicochetPassThrough> Active => Marked;

        private void OnEnable() => Marked.Add(this);
        private void OnDisable() => Marked.Remove(this);

        /// <summary>Is this collider part of a marked object?</summary>
        public static bool Marks(Collider2D c) => c != null && c.GetComponentInParent<RicochetPassThrough>() != null;

        // Domain reload may be off in Play mode settings: start every Play session with an empty list.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Marked.Clear();
    }
}
