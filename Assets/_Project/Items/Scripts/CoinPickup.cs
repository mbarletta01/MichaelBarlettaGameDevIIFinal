using System;
using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Systems
{
    /// <summary>
    /// One coin piece on the floor: walk over to take, after a short no-collect delay. Vanishes after its lifetime.
    /// Spawn() is the one entry point: splits a total into pieces (LootSettings). Runtime drops only, not remembered.
    /// Co-op: whoever touches it pays into the shared purse. Look and blink: CoinView, DropPopView.
    /// A CoinMagnet can pull it in (.Magnet.cs).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public partial class CoinPickup : MonoBehaviour, IPoppedDrop
    {
        [Tooltip("Coins this piece is worth. Set by Spawn.")]
        [SerializeField, Min(1)] private int value = 1;

        private LootSettings settings;
        private Collider2D trigger;
        private Vector2 poppedFrom;
        private float age;
        private bool gone;
        private bool overlapChecked;

        private static readonly List<int> SplitBuffer = new List<int>();
        private static readonly List<Collider2D> OverlapBuffer = new List<Collider2D>();

        /// <summary>(piece, taker).</summary>
        public static event Action<CoinPickup, IInteractor> AnyTaken;
        /// <summary>Ran out of time on the floor.</summary>
        public static event Action<CoinPickup> AnyExpired;

        public int Value => value;
        public Vector2 PoppedFrom => poppedFrom;
        public float Age => age;
        public bool CanBeTaken => !gone && age >= Settings.NoCollectDelay;
        /// <summary>Seconds until it vanishes. Infinity = never.</summary>
        public float TimeLeft => Settings.CoinLifetime <= 0f ? float.PositiveInfinity : Settings.CoinLifetime - age;

        private LootSettings Settings => settings != null ? settings : settings = LootSettings.Current;

        /// <summary>Drop `total` coins at `dropSpot` as pieces (largest first, capped). Returns pieces placed.</summary>
        public static int Spawn(int total, Vector2 dropSpot)
        {
            if (total <= 0) return 0;
            LootSettings loot = LootSettings.Current;
            CoinSplitRules.Split(total, loot.PieceValues(), loot.MaxCoinPieces, SplitBuffer);

            int placed = 0, lost = 0;
            foreach (int piece in SplitBuffer)
            {
                if (!DropPlacement.TryFindLanding(dropSpot, loot.PopDistance, loot.LandingClearance, out Vector2 landing))
                {
                    lost += piece;
                    continue;
                }
                CoinPickup coin = Create(loot, landing);
                coin.value = piece;
                coin.poppedFrom = dropSpot;
                placed++;
            }

            GameLog.Write(LogCategory.World, lost > 0
                ? $"Coins: {total} dropped at {dropSpot:0.0}, {placed} pieces placed, {lost} coins lost over a pit"
                : $"Coins: {total} dropped at {dropSpot:0.0} as {string.Join("+", SplitBuffer)} ({placed} pieces)");
            return placed;
        }

        private static CoinPickup Create(LootSettings loot, Vector2 at)
        {
            if (loot.CoinPrefab != null)
            {
                GameObject go = Instantiate(loot.CoinPrefab, at, Quaternion.identity);
                if (go.TryGetComponent(out CoinPickup coin)) { coin.settings = loot; return coin; }
                Debug.LogError($"{loot.CoinPrefab.name} has no CoinPickup. Using a plain coin.", loot);
                Destroy(go);
            }
            // No prefab set: a bare trigger, still takeable.
            var fallback = new GameObject("Coin") { layer = PhysicsLayers.Pickup };
            fallback.transform.position = at;
            var circle = fallback.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 0.25f;
            CoinPickup bare = fallback.AddComponent<CoinPickup>();
            bare.settings = loot;
            return bare;
        }

        private void Awake()
        {
            trigger = GetComponent<Collider2D>();
            poppedFrom = transform.position;
        }

        private void Update()
        {
            if (gone) return;
            age += Time.deltaTime;

            if (TimeLeft <= 0f)
            {
                gone = true;
                GameLog.Write(LogCategory.World, $"Coins: a {value} piece vanished after {Settings.CoinLifetime:0.#}s", this);
                SafeEvent.Raise(AnyExpired, this, this);
                Destroy(gameObject);
                return;
            }

            // Someone already standing on it when the delay ends: no Enter event comes.
            if (!overlapChecked && CanBeTaken)
            {
                overlapChecked = true;
                trigger.Overlap(PhysicsLayers.PlayersFilter, OverlapBuffer);
                foreach (Collider2D other in OverlapBuffer) if (TryTake(other)) return;
            }
        }

        private void OnTriggerEnter2D(Collider2D other) => TryTake(other);
        private void OnTriggerStay2D(Collider2D other) => TryTake(other);

        private bool TryTake(Collider2D other) => TakeBy(other.GetComponentInParent<IInteractor>());

        /// <summary>Paid into `taker`'s purse (touch, or a magnet catching it). False = not takeable yet / no purse.</summary>
        public bool TakeBy(IInteractor taker)
        {
            if (!CanBeTaken || taker?.Wallet == null) return false;

            gone = true;
            taker.Wallet.Add(value);
            GameLog.Write(LogCategory.State, $"Coins: {value} taken by {taker.GameObject.name}", this);
            SafeEvent.Raise(AnyTaken, this, taker, this);
            Destroy(gameObject);
            return true;
        }
    }
}
