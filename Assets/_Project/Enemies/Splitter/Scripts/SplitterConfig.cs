using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Splitter: waddles in, belly-flops (ground warning, then a hit all around it).
    /// Dies into smaller copies (Split Into). The small one is its own prefab + config with nothing to split into.
    /// </summary>
    [CreateAssetMenu(fileName = "SplitterConfig", menuName = "GarlicGame/Enemies/Splitter Config")]
    public class SplitterConfig : EnemyConfigBase
    {
        [Header("Wake Up")]
        [Tooltip("Stands still after appearing (s). Gives split halves a beat before they attack.")]
        [SerializeField, Min(0f)] private float wakeUpDelay;

        [Header("Slam")]
        [Tooltip("Starts the windup when the player is this close (tiles).")]
        [SerializeField, Min(0f)] private float slamRange = 1.4f;
        [Tooltip("Ground warning time before the hit (s).")]
        [SerializeField, Min(0.05f)] private float windup = 0.6f;
        [Tooltip("Hit radius around its feet (tiles).")]
        [SerializeField, Min(0f)] private float slamRadius = 1.2f;
        [SerializeField, Min(0f)] private float damage = 10f;
        [Tooltip("Knockback speed (tiles/s).")]
        [SerializeField, Min(0f)] private float knockback = 7f;
        [Tooltip("Freeze-frame on a landed hit (s).")]
        [SerializeField, Min(0f)] private float hitstop = 0.06f;
        [Tooltip("Stands still after the slam (s). The punish window.")]
        [SerializeField, Min(0f)] private float recovery = 0.7f;
        [Tooltip("Time between slams (s).")]
        [SerializeField, Min(0f)] private float cooldown = 1.8f;

        [Header("Split")]
        [Tooltip("Prefab spawned on death. Empty = doesn't split.")]
        [SerializeField] private GameObject splitInto;
        [SerializeField, Min(0)] private int splitCount = 2;
        [Tooltip("Spawn distance from where it died (tiles).")]
        [SerializeField, Min(0f)] private float splitSpread = 0.5f;
        [Tooltip("Outward pop speed of each half (tiles/s).")]
        [SerializeField, Min(0f)] private float splitPopSpeed = 5f;

        public SplitterConfig()
        {
            moveSpeed = 1.8f;
            acceleration = 12f;
            noticeDelay = 0.5f;
            waitDistance = 3f;
        }

        public float WakeUpDelay => wakeUpDelay;
        public float SlamRange => slamRange;
        public float Windup => windup;
        public float SlamRadius => slamRadius;
        public float Damage => damage;
        public float Knockback => knockback;
        public float Hitstop => hitstop;
        public float Recovery => recovery;
        public float Cooldown => cooldown;
        public GameObject SplitInto => splitInto;
        public int SplitCount => splitInto != null ? splitCount : 0;
        public float SplitSpread => splitSpread;
        public float SplitPopSpeed => splitPopSpeed;
    }
}
