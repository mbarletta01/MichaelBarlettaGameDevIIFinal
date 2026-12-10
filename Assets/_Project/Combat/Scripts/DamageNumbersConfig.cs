using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Fountain damage numbers (DamageNumbersView): pop, arc, fade. Cosmetic. Tiles, game seconds.</summary>
    [CreateAssetMenu(fileName = "DamageNumbersConfig", menuName = "GarlicGame/Damage Numbers Config")]
    public class DamageNumbersConfig : ScriptableObject
    {
        [Header("Motion (the fountain)")]
        [Tooltip("Upward speed when a number appears (tiles/sec).")]
        [SerializeField, Min(0f)] private float launchSpeed = 6f;
        [Tooltip("Random sideways speed (tiles/s). 0 = straight up.")]
        [SerializeField, Min(0f)] private float sidewaysSpread = 2.5f;
        [Tooltip("Push along the hit's direction.")]
        [SerializeField, Min(0f)] private float followHit = 1.5f;
        [Tooltip("Gravity (tiles/s²). Higher = shorter arc.")]
        [SerializeField, Min(0f)] private float gravity = 16f;
        [Tooltip("Seconds a number lives.")]
        [SerializeField, Min(0.05f)] private float lifetime = 0.8f;
        [Tooltip("Fraction of the lifetime before it starts fading out.")]
        [SerializeField, Range(0f, 1f)] private float fadeFrom = 0.6f;
        [Tooltip("Where numbers appear, in body heights above the feet.")]
        [SerializeField] private float spawnHeight = 1f;

        [Header("Size")]
        [Tooltip("Text size for a normal hit at 640x360.")]
        [SerializeField, Min(4)] private int fontSize = 9;
        [Tooltip("Bigger hits = bigger numbers.")]
        [SerializeField] private bool sizeByHitSize = true;
        [Tooltip("Pop-in scale, shrinks over Pop Time.")]
        [SerializeField, Min(1f)] private float popScale = 1.5f;
        [SerializeField, Min(0.01f)] private float popTime = 0.12f;

        [Header("Colours")]
        [SerializeField] private Color enemyDamageColor = Color.white;
        [SerializeField] private Color playerDamageColor = new Color(1f, 0.35f, 0.35f);
        [Tooltip("Blocked hits (chip damage through a guard).")]
        [SerializeField] private Color blockedColor = new Color(0.65f, 0.75f, 0.9f);
        [Tooltip("Damage-over-time ticks (poison, burn...).")]
        [SerializeField] private Color damageOverTimeColor = new Color(0.7f, 1f, 0.45f);
        [SerializeField] private Color shadowColor = new Color(0f, 0f, 0f, 0.8f);

        [Header("Limits")]
        [Tooltip("Most numbers on screen at once; the oldest goes first.")]
        [SerializeField, Min(1)] private int maxNumbers = 40;

        public float LaunchSpeed => launchSpeed;
        public float SidewaysSpread => sidewaysSpread;
        public float FollowHit => followHit;
        public float Gravity => gravity;
        public float Lifetime => lifetime;
        public float FadeFrom => fadeFrom;
        public float SpawnHeight => spawnHeight;
        public int FontSize => fontSize;
        public bool SizeByHitSize => sizeByHitSize;
        public float PopScale => popScale;
        public float PopTime => popTime;
        public Color EnemyDamageColor => enemyDamageColor;
        public Color PlayerDamageColor => playerDamageColor;
        public Color BlockedColor => blockedColor;
        public Color DamageOverTimeColor => damageOverTimeColor;
        public Color ShadowColor => shadowColor;
        public int MaxNumbers => maxNumbers;
    }
}
