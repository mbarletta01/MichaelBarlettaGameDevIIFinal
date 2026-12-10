using System.Collections.Generic;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Systems
{
    // CoinPickup, MAGNET: the list of live coins, and being pulled in by a CoinMagnet.
    public partial class CoinPickup
    {
        private static readonly List<CoinPickup> Live = new List<CoinPickup>();

        /// <summary>Coins on the floor now (magnets read this; no physics queries).</summary>
        public static IReadOnlyList<CoinPickup> All => Live;

        /// <summary>Magnet pulling this coin in, or null. Once caught, it homes in until taken.</summary>
        public CoinMagnet PulledBy { get; private set; }

        private float pullSpeed; // tiles/s, grows while pulled

        // Domain reload may be off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLive() => Live.Clear();

        private void OnEnable() => Live.Add(this);
        private void OnDisable() => Live.Remove(this);

        /// <summary>Caught by `magnet`: start homing in from standstill.</summary>
        public void StartPull(CoinMagnet magnet)
        {
            PulledBy = magnet;
            pullSpeed = 0f;
        }

        /// <summary>One step toward `point`. True = close enough to catch.</summary>
        public bool PullStep(Vector2 point, float deltaTime, LootSettings loot)
        {
            Vector2 next = CoinMagnetRules.Step(transform.position, point, ref pullSpeed,
                loot.MagnetAcceleration, loot.MagnetMaxSpeed, deltaTime);
            transform.position = next;
            return CoinMagnetRules.Caught(next, point, loot.MagnetCatchDistance);
        }
    }
}
