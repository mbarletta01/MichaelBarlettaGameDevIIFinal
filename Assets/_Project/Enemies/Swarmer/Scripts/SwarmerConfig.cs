using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Swarmer: small fast add. Chase, brief windup, short lunge, skid. Perfect-guardable.</summary>
    [CreateAssetMenu(fileName = "SwarmerConfig", menuName = "GarlicGame/Enemies/Swarmer Config")]
    public class SwarmerConfig : EnemyConfigBase
    {
        [Header("Spawn")]
        [Tooltip("Idle after appearing (s).")]
        [SerializeField, Min(0f)] private float wakeUpDelay = 0.5f;

        [Header("Attack")]
        [Tooltip("Starts the windup when the player is this close (tiles).")]
        [SerializeField, Min(0f)] private float attackRange = 1.6f;
        [SerializeField, Min(0f)] private float cooldown = 0.8f;
        [Tooltip("Telegraph length before the lunge.")]
        [SerializeField, Min(0f)] private float windup = 0.35f;
        [SerializeField, Min(0f)] private float lungeSpeed = 9f;
        [SerializeField, Min(0.01f)] private float lungeDuration = 0.15f;
        [Tooltip("Post-lunge deceleration (tiles/s²).")]
        [SerializeField, Min(0.01f)] private float lungeSkidDeceleration = 40f;
        [Tooltip("Stands still after stopping — punish window.")]
        [SerializeField, Min(0f)] private float recovery = 0.35f;

        [Header("Hit")]
        [SerializeField, Min(0.05f)] private float hitRadius = 0.5f;
        [SerializeField, Min(0f)] private float damage = 6f;
        [SerializeField, Min(0f)] private float knockbackSpeed = 6f;
        [SerializeField, Min(0f)] private float hitstop = 0.04f;

        public SwarmerConfig()
        {
            moveSpeed = 3.2f;
            acceleration = 25f;
            turnSpeed = 540f;
            detectionRange = 40f; // spawned mid-fight: always knows where you are
            noticeDelay = 0f;     // already has Wake Up Delay
            waitDistance = 3f;
        }

        public float WakeUpDelay => wakeUpDelay;
        public float AttackRange => attackRange;
        public float Cooldown => cooldown;
        public float Windup => windup;
        public float LungeSpeed => lungeSpeed;
        public float LungeDuration => lungeDuration;
        public float LungeSkidDeceleration => lungeSkidDeceleration;
        public float Recovery => recovery;
        public float HitRadius => hitRadius;
        public float Damage => damage;
        public float KnockbackSpeed => knockbackSpeed;
        public float Hitstop => hitstop;
    }
}
