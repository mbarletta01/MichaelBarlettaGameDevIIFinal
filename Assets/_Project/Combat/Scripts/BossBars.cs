using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>A boss the HUD shows a bar for. Read-only.</summary>
    public interface IBossBar
    {
        Health BarHealth { get; }
        /// <summary>Hits clang now (bar turns the immune colour).</summary>
        bool BarImmune { get; }
        /// <summary>Alive and fighting: show the bar.</summary>
        bool BarShown { get; }
    }

    /// <summary>
    /// Bosses announce themselves here (OnEnable / OnDisable); the HUD's boss bar watches. No scene search.
    /// </summary>
    public static class BossBars
    {
        private static readonly List<IBossBar> active = new List<IBossBar>();

        // Domain reload may be off: forget last Play's bosses.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => active.Clear();

        public static void Add(IBossBar boss)
        {
            if (boss != null && !active.Contains(boss)) active.Add(boss);
        }

        public static void Remove(IBossBar boss) => active.Remove(boss);

        /// <summary>The first boss whose bar should show, or null.</summary>
        public static IBossBar Current
        {
            get
            {
                for (int i = 0; i < active.Count; i++)
                    if (active[i] != null && active[i].BarShown) return active[i];
                return null;
            }
        }
    }
}
