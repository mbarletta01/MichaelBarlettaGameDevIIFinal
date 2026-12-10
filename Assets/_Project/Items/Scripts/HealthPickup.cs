using System;
using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Heart on the floor: walk over to heal at once (not a bag item). Left on the floor at full health.
    /// Stays until taken or the room is left. Spawn() = dropped by LootDrop; can also be placed by hand.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class HealthPickup : MonoBehaviour, IPoppedDrop
    {
        [Tooltip("Health restored (HP).")]
        [SerializeField, Min(0f)] private float healAmount = 15f;

        private Collider2D trigger;
        private Vector2 poppedFrom;
        private float age;
        private bool taken;
        private bool overlapChecked;

        private static readonly List<Collider2D> OverlapBuffer = new List<Collider2D>();

        /// <summary>(heart, taker, HP actually healed).</summary>
        public static event Action<HealthPickup, IInteractor, float> AnyTaken;

        public Vector2 PoppedFrom => poppedFrom;
        public float Age => age;
        public float HealAmount => healAmount;
        public bool CanBeTaken => !taken && age >= LootSettings.Current.NoCollectDelay;

        /// <summary>Drop a heart from `dropSpot` (LootSettings' heart prefab). Null = none set or no safe spot.</summary>
        public static HealthPickup Spawn(Vector2 dropSpot)
        {
            LootSettings loot = LootSettings.Current;
            if (loot.HeartPrefab == null) return null;
            if (!DropPlacement.TryFindLanding(dropSpot, loot.PopDistance, loot.LandingClearance, out Vector2 landing))
            {
                GameLog.Write(LogCategory.World, $"Heart: dropped over a pit at {dropSpot:0.0}, lost");
                return null;
            }
            GameObject go = Instantiate(loot.HeartPrefab, landing, Quaternion.identity);
            if (!go.TryGetComponent(out HealthPickup heart))
            {
                Debug.LogError($"{loot.HeartPrefab.name} has no HealthPickup.", loot);
                Destroy(go);
                return null;
            }
            heart.poppedFrom = dropSpot;
            GameLog.Write(LogCategory.World, $"Heart: dropped at {dropSpot:0.0} (heals {heart.healAmount:0.#})", heart);
            return heart;
        }

        private void Awake()
        {
            trigger = GetComponent<Collider2D>();
            poppedFrom = transform.position;
        }

        private void Update()
        {
            if (taken) return;
            age += Time.deltaTime;
            // Someone already standing on it when the delay ends: no Enter event comes.
            if (!overlapChecked && CanBeTaken)
            {
                overlapChecked = true;
                trigger.Overlap(PhysicsLayers.PlayersFilter, OverlapBuffer);
                foreach (Collider2D other in OverlapBuffer) if (TryTake(other, log: true)) return;
            }
        }

        private void OnTriggerEnter2D(Collider2D other) => TryTake(other, log: true);
        // Stay: a player standing on it at full health takes it once hurt.
        private void OnTriggerStay2D(Collider2D other) => TryTake(other, log: false);

        private bool TryTake(Collider2D other, bool log)
        {
            if (!CanBeTaken) return false;
            var taker = other.GetComponentInParent<IInteractor>();
            Health health = taker?.Health;
            if (health == null || health.IsDead) return false;
            if (health.Current >= health.Max)
            {
                if (log) GameLog.Write(LogCategory.State, $"Heart: left on the floor, {taker.GameObject.name} is at full health", this);
                return false;
            }

            taken = true;
            float before = health.Current;
            health.Heal(healAmount);
            float healed = health.Current - before;
            GameLog.Write(LogCategory.State, $"Heart: {taker.GameObject.name} healed {healed:0.#} ({before:0.#} -> {health.Current:0.#} / {health.Max:0.#})", this);
            SafeEvent.Raise(AnyTaken, this, taker, healed, this);
            Destroy(gameObject);
            return true;
        }
    }
}
