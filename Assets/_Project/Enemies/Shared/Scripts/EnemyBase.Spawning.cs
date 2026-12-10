using System;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Enemies
{
    // EnemyBase, enemies made by other enemies (Splitter halves). Room fights and arenas count them.
    public abstract partial class EnemyBase
    {
        /// <summary>(parent, spawned). RoomEncounter / ArenaDirector add the new one to the parent's fight.</summary>
        public static event Action<EnemyBase, EnemyBase> AnySpawnedFrom;

        /// <summary>Made by another enemy (splitter half, boss add): drops no loot, so it can't be farmed.</summary>
        public bool SpawnedByEnemy { get; private set; }

        /// <summary>Mark as made by another enemy. Call right after spawning.</summary>
        public void MarkSpawnedByEnemy() => SpawnedByEnemy = true;

        /// <summary>Skip the "!" reaction beat: already in the fight.</summary>
        public void Alert()
        {
            noticed = true;
            noticeTime = 0f;
        }

        /// <summary>Copy of `prefab` at `position`, next to this one in the hierarchy, already alert. Null if not an enemy.</summary>
        protected EnemyBase SpawnOffspring(GameObject prefab, Vector2 position)
        {
            if (prefab == null) return null;
            GameObject go = Instantiate(prefab, position, Quaternion.identity, transform.parent);
            go.SetActive(true);
            if (!go.TryGetComponent(out EnemyBase spawned))
            {
                Debug.LogError($"{name}: spawned {prefab.name}, which has no enemy script.", this);
                return null;
            }
            spawned.MarkSpawnedByEnemy();
            spawned.Alert();
            SafeEvent.Raise(AnySpawnedFrom, this, spawned, this);
            return spawned;
        }

        // Domain reload may be off: forget old listeners each Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSpawnListeners() => AnySpawnedFrom = null;
    }
}
