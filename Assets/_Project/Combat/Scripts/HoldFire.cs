using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Targets asking enemies not to START attacks on them (player mid-ricochet). Attacks under way finish.
    /// Enemies check their own target: in co-op the other player is still fair game.
    /// Whether enemies listen, and the grace after, is Encounter Pacing's call.
    /// </summary>
    public static class HoldFire
    {
        private static readonly Dictionary<Transform, HashSet<object>> Askers = new Dictionary<Transform, HashSet<object>>();
        private static readonly Dictionary<Transform, float> LastEndedAt = new Dictionary<Transform, float>();

        // Clear statics each Play (domain reload may be off).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Askers.Clear();
            LastEndedAt.Clear();
        }

        /// <summary>`by` asks enemies to hold fire on `target` until End.</summary>
        public static void Begin(Transform target, object by)
        {
            if (target == null || by == null) return;
            if (!Askers.TryGetValue(target, out HashSet<object> set)) Askers[target] = set = new HashSet<object>();
            set.Add(by);
        }

        public static void End(Transform target, object by) => End(target, by, Time.time);

        /// <summary>`by` is done. Last asker leaving starts the grace clock. Safe to call twice.</summary>
        public static void End(Transform target, object by, float now)
        {
            if (target == null || !Askers.TryGetValue(target, out HashSet<object> set) || !set.Remove(by)) return;
            if (set.Count > 0) return;
            Askers.Remove(target);
            LastEndedAt[target] = now;
        }

        public static bool IsAsked(Transform target, float grace) => IsAsked(target, grace, Time.time);

        /// <summary>Asked now, or the last ask ended under `grace` seconds ago.</summary>
        public static bool IsAsked(Transform target, float grace, float now)
        {
            if (target == null) return false;
            if (Askers.ContainsKey(target)) return true;
            return LastEndedAt.TryGetValue(target, out float ended) && now - ended < grace;
        }
    }
}
