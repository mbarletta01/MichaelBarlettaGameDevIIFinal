using System.Collections.Generic;
using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>World objects F1 lists when a player is near: signals, push blocks. Join in OnEnable, leave in OnDisable.</summary>
    public static class WorldDebugList
    {
        private static readonly List<MonoBehaviour> Entries = new List<MonoBehaviour>();

        public static IReadOnlyList<MonoBehaviour> All => Entries;

        public static void Join<T>(T entry) where T : MonoBehaviour, IDebugInfo
        {
            if (entry != null && !Entries.Contains(entry)) Entries.Add(entry);
        }

        public static void Leave(MonoBehaviour entry) => Entries.Remove(entry);
    }
}
