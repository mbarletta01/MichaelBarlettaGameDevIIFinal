using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Base for short-lived spawned effects (projectiles, hazards, strikes). Self-cleaning; outlive the spawner.
    /// Tracked so DestroyAll can reset a fight cleanly.
    /// </summary>
    public abstract class TransientEffect : MonoBehaviour
    {
        private static readonly List<TransientEffect> Live = new List<TransientEffect>();

        protected virtual void OnEnable() => Live.Add(this);
        protected virtual void OnDisable() => Live.Remove(this);

        /// <summary>Remove all effects (arena restart, boss despawn).</summary>
        public static void DestroyAll()
        {
            // Backwards: destroying an effect removes it from the list.
            for (int i = Live.Count - 1; i >= 0; i--)
                if (Live[i] != null) Destroy(Live[i].gameObject);
            Live.Clear();
        }

        /// <summary>Remove one attacker's effects.</summary>
        public static void DestroyAllFrom(GameObject source)
        {
            if (source == null) return;
            for (int i = Live.Count - 1; i >= 0; i--)
                if (Live[i] != null && Live[i].Source == source) Destroy(Live[i].gameObject);
        }

        /// <summary>Spawner. For cleanup; never damaged by its own effect.</summary>
        public GameObject Source { get; protected set; }
    }
}
