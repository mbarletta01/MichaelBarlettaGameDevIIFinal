using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Temporarily pass through some bodies. Kinds: EnemyPassThrough, RicochetPassThroughBodies.
    /// Plain class owned by the move. Collisions re-enable only once separated (avoids a hard shove).
    /// </summary>
    public abstract class BodyPassThrough
    {
        private readonly List<(Collider2D mine, Collider2D theirs)> ignored = new List<(Collider2D, Collider2D)>();
        private readonly List<Collider2D> myColliders = new List<Collider2D>();
        private readonly List<Collider2D> theirColliders = new List<Collider2D>();
        private readonly List<Collider2D> scratch = new List<Collider2D>();

        /// <summary>Add colliders to pass through now (every step while wanted).</summary>
        protected abstract void GatherTheirs(List<Collider2D> into);

        /// <summary>Call once from Awake with the passing body.</summary>
        public void Initialise(GameObject owner) => owner.GetComponents(myColliders);

        /// <summary>Call every physics step. `wanted` = pass through now? Includes things appearing mid-move.</summary>
        public void Tick(bool wanted)
        {
            if (wanted) IgnoreAll();
            else RestoreSeparated();
        }

        /// <summary>Re-enable all ignored collisions now (disable, destroy).</summary>
        public void RestoreAll()
        {
            foreach ((Collider2D mine, Collider2D theirs) in ignored)
                if (mine != null && theirs != null) Physics2D.IgnoreCollision(mine, theirs, false);
            ignored.Clear();
        }

        /// <summary>GatherTheirs helper: all colliders on an object and children.</summary>
        protected void AddCollidersOf(GameObject owner, List<Collider2D> into)
        {
            owner.GetComponentsInChildren(scratch);
            into.AddRange(scratch);
        }

        private void IgnoreAll()
        {
            theirColliders.Clear();
            GatherTheirs(theirColliders);
            foreach (Collider2D theirs in theirColliders)
            {
                if (theirs == null || theirs.isTrigger) continue; // triggers are hitboxes, not bodies: nothing to bump into
                foreach (Collider2D mine in myColliders)
                {
                    if (mine == null || mine.isTrigger || Physics2D.GetIgnoreCollision(mine, theirs)) continue;
                    Physics2D.IgnoreCollision(mine, theirs, true);
                    ignored.Add((mine, theirs));
                }
            }
        }

        private void RestoreSeparated()
        {
            for (int i = ignored.Count - 1; i >= 0; i--)
            {
                (Collider2D mine, Collider2D theirs) = ignored[i];
                if (mine == null || theirs == null) { ignored.RemoveAt(i); continue; }
                if (mine.Distance(theirs).isOverlapped) continue; // still inside it: wait until we're clear
                Physics2D.IgnoreCollision(mine, theirs, false);
                ignored.RemoveAt(i);
            }
        }
    }
}
