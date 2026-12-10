using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Turns a body's solid collision off (walls, bodies, everything); triggers keep working. Ricochet trips.
    /// Driven each physics step, like BodyPassThrough. Restores at once: overlapping a wall = physics pushes us out.
    /// </summary>
    public class BodyCollisionOff
    {
        private readonly List<Collider2D> solids = new List<Collider2D>();
        private readonly List<LayerMask> originalExcludes = new List<LayerMask>();
        private bool off;

        /// <summary>Collision is off (F1).</summary>
        public bool IsOff => off;

        /// <summary>Once, from Awake.</summary>
        public void Initialise(GameObject owner)
        {
            solids.Clear();
            foreach (Collider2D c in owner.GetComponents<Collider2D>())
                if (!c.isTrigger) solids.Add(c);
        }

        /// <summary>Every physics step.</summary>
        public void Tick(bool wanted)
        {
            if (wanted && !off) SwitchOff();
            else if (!wanted && off) Restore();
        }

        /// <summary>Back on now.</summary>
        public void Restore()
        {
            if (!off) return;
            off = false;
            for (int i = 0; i < solids.Count; i++)
                if (solids[i] != null) solids[i].excludeLayers = originalExcludes[i];
        }

        private void SwitchOff()
        {
            off = true;
            originalExcludes.Clear();
            foreach (Collider2D c in solids)
            {
                originalExcludes.Add(c != null ? c.excludeLayers : (LayerMask)0);
                if (c != null) c.excludeLayers = ~0; // every layer; this collider only, triggers unaffected
            }
        }
    }
}
