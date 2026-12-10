using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>How falling into a pit works. One shared asset (World/Data/PitConfig).</summary>
    [CreateAssetMenu(fileName = "PitConfig", menuName = "GarlicGame/World/Pit Config")]
    public class PitConfig : ScriptableObject
    {
        [Header("Falling")]
        [Tooltip("Drop time before landing back / dying (s).")]
        [SerializeField, Min(0.05f)] private float fallDuration = 0.5f;
        [Tooltip("Feet over the hole this long before falling (s). Forgives grazing an edge.")]
        [SerializeField, Min(0f)] private float edgeGrace = 0.06f;

        [Header("Player")]
        [Tooltip("Damage per fall. 0 = only the walk back.")]
        [SerializeField, Min(0f)] private float playerDamage = 10f;
        [Tooltip("Invulnerable after coming back (s).")]
        [SerializeField, Min(0f)] private float respawnInvulnerability = 1f;
        [Tooltip("Safe ground = no hole within this distance (tiles). Respawn spot.")]
        [SerializeField, Min(0f)] private float safeGroundMargin = 0.6f;

        [Header("Enemies")]
        [Tooltip("Enemies knocked or walking into a pit fall and are defeated.")]
        [SerializeField] private bool enemiesFall = true;

        public float FallDuration => fallDuration;
        public float EdgeGrace => edgeGrace;
        public float PlayerDamage => playerDamage;
        public float RespawnInvulnerability => respawnInvulnerability;
        public float SafeGroundMargin => safeGroundMargin;
        public bool EnemiesFall => enemiesFall;
    }
}
