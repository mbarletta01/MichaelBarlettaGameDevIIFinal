using System;
using System.Collections.Generic;
using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// How drops look and behave, game-wide: coin pieces, pop-out, lifetime, blink, heart and item pickups.
    /// Resources/LootSettings. What drops = each LootTable; this = how it lands.
    /// </summary>
    [CreateAssetMenu(fileName = "LootSettings", menuName = "GarlicGame/Items/Loot Settings")]
    public class LootSettings : ScriptableObject
    {
        [Serializable]
        public struct CoinPiece
        {
            [Tooltip("Coins this piece is worth.")]
            [Min(1)] public int Value;
            public Color Color;
            [Tooltip("Drawn size (tiles).")]
            [Min(0.05f)] public float Size;
        }

        [Header("Coins")]
        [Tooltip("Coin prefab (Pickup_Coin).")]
        [SerializeField] private GameObject coinPrefab;
        [Tooltip("Coin pieces. Any order; split uses largest first.")]
        [SerializeField] private List<CoinPiece> coinPieces = new List<CoinPiece>
        {
            new CoinPiece { Value = 1, Color = new Color(0.85f, 0.6f, 0.3f), Size = 0.25f },
            new CoinPiece { Value = 5, Color = new Color(0.85f, 0.85f, 0.9f), Size = 0.3f },
            new CoinPiece { Value = 20, Color = new Color(1f, 0.85f, 0.25f), Size = 0.4f },
        };
        [Tooltip("Most coin pieces per drop. Extra value goes into the last piece.")]
        [SerializeField, Min(1)] private int maxCoinPieces = 8;
        [Tooltip("Coin lifetime (s). 0 = never vanish.")]
        [SerializeField, Min(0f)] private float coinLifetime = 12f;
        [Tooltip("Blink this long before vanishing (s).")]
        [SerializeField, Min(0f)] private float coinBlinkStart = 3f;
        [Tooltip("Blink on / off period (s).")]
        [SerializeField, Min(0.02f)] private float coinBlinkPeriod = 0.15f;
        [Tooltip("Alpha at the low point of the Reduce Flashing fade. 0..1.")]
        [SerializeField, Range(0f, 1f)] private float coinFadeMinAlpha = 0.35f;

        [Header("Coin magnet (CoinMagnet on the player)")]
        [Tooltip("Coins this close to the player get pulled in (tiles). 0 = magnet off.")]
        [SerializeField, Min(0f)] private float magnetRadius = 1.5f;
        [Tooltip("How fast a caught coin speeds up (tiles/s²).")]
        [SerializeField, Min(0f)] private float magnetAcceleration = 40f;
        [Tooltip("Top speed of a caught coin (tiles/s).")]
        [SerializeField, Min(0f)] private float magnetMaxSpeed = 14f;
        [Tooltip("Paid once this close to the player (tiles).")]
        [SerializeField, Min(0.01f)] private float magnetCatchDistance = 0.25f;

        [Header("Pop-out (coins and hearts)")]
        [Tooltip("Pieces land up to this far from the drop spot (tiles).")]
        [SerializeField, Min(0f)] private float popDistance = 0.9f;
        [Tooltip("Hop duration (s).")]
        [SerializeField, Min(0.01f)] private float popSeconds = 0.35f;
        [Tooltip("Hop height (tiles).")]
        [SerializeField, Min(0f)] private float popHeight = 0.5f;
        [Tooltip("Can't be taken for this long after dropping (s). Lets the hop be seen.")]
        [SerializeField, Min(0f)] private float noCollectDelay = 0.4f;
        [Tooltip("Landing spots keep this far from walls and pits (tiles).")]
        [SerializeField, Min(0f)] private float landingClearance = 0.15f;

        [Header("Hearts")]
        [Tooltip("Heart prefab (Pickup_Health). Empty = hearts never drop.")]
        [SerializeField] private GameObject heartPrefab;

        [Header("Item drops (placeholder look)")]
        [SerializeField] private Sprite itemSprite;
        [SerializeField] private Color itemColor = new Color(0.6f, 0.9f, 1f);
        [Tooltip("Item pickup size (tiles).")]
        [SerializeField, Min(0.05f)] private float itemSize = 0.3f;

        public GameObject CoinPrefab => coinPrefab;
        public IReadOnlyList<CoinPiece> CoinPieces => coinPieces;
        public int MaxCoinPieces => maxCoinPieces;
        public float CoinLifetime => coinLifetime;
        public float CoinBlinkStart => coinBlinkStart;
        public float CoinBlinkPeriod => coinBlinkPeriod;
        public float CoinFadeMinAlpha => coinFadeMinAlpha;
        public float MagnetRadius => magnetRadius;
        public float MagnetAcceleration => magnetAcceleration;
        public float MagnetMaxSpeed => magnetMaxSpeed;
        public float MagnetCatchDistance => magnetCatchDistance;
        public float PopDistance => popDistance;
        public float PopSeconds => popSeconds;
        public float PopHeight => popHeight;
        public float NoCollectDelay => noCollectDelay;
        public float LandingClearance => landingClearance;
        public GameObject HeartPrefab => heartPrefab;
        public Sprite ItemSprite => itemSprite;
        public Color ItemColor => itemColor;
        public float ItemSize => itemSize;

        /// <summary>Piece values, for CoinSplitRules.</summary>
        public int[] PieceValues()
        {
            var values = new int[coinPieces.Count];
            for (int i = 0; i < values.Length; i++) values[i] = coinPieces[i].Value;
            return values;
        }

        /// <summary>Look for a piece value; the closest smaller one if not listed.</summary>
        public CoinPiece PieceFor(int value)
        {
            CoinPiece best = new CoinPiece { Value = 1, Color = Color.yellow, Size = 0.3f };
            int bestValue = int.MinValue;
            foreach (CoinPiece piece in coinPieces)
                if (piece.Value <= value && piece.Value > bestValue) { best = piece; bestValue = piece.Value; }
            return best;
        }

        private static LootSettings current;
        /// <summary>Settings from Resources, or defaults.</summary>
        public static LootSettings Current
        {
            get
            {
                if (current == null) current = Resources.Load<LootSettings>("LootSettings");
                if (current == null) current = CreateInstance<LootSettings>();
                return current;
            }
        }
    }
}
