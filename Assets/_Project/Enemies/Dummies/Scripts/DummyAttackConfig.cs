using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Training dummy slam loop for guard practice:
    /// cooldown -> windup -> active -> recovery. Only within Trigger Range.
    /// </summary>
    [CreateAssetMenu(fileName = "DummyAttackConfig", menuName = "GarlicGame/Dummy Attack Config")]
    public class DummyAttackConfig : ScriptableObject
    {
        [Header("Rhythm (seconds)")]
        [SerializeField, Min(0f)] private float cooldown = 1.2f;
        [Tooltip("Telegraph length (s); reaction window.")]
        [SerializeField, Min(0f)] private float windup = 0.6f;
        [SerializeField, Min(0.01f)] private float active = 0.1f;
        [SerializeField, Min(0f)] private float recovery = 0.4f;

        [Header("Hit")]
        [SerializeField, Min(0f)] private float damage = 15f;
        [SerializeField, Min(0f)] private float knockbackSpeed = 9f;
        [Tooltip("Freeze-frame on unguarded hit (real s).")]
        [SerializeField, Min(0f)] private float hitstop = 0.08f;

        [Header("Area (tiles)")]
        [Tooltip("Square slam area centered on the dummy.")]
        [SerializeField, Min(0.1f)] private float areaSize = 3f;
        [Tooltip("Dummy only attacks while the player is within this distance.")]
        [SerializeField, Min(0f)] private float triggerRange = 4f;

        public float Cooldown => cooldown;
        public float Windup => windup;
        public float Active => active;
        public float Recovery => recovery;
        public float Damage => damage;
        public float KnockbackSpeed => knockbackSpeed;
        public float Hitstop => hitstop;
        public float AreaSize => areaSize;
        public float TriggerRange => triggerRange;
    }
}
