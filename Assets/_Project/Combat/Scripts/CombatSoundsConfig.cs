using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Combat sound slots (CombatSoundsView). Swap clips in the SoundEffect asset. Empty = silent.</summary>
    [CreateAssetMenu(fileName = "CombatSounds", menuName = "GarlicGame/Combat Sounds")]
    public class CombatSoundsConfig : ScriptableObject
    {
        [Tooltip("Anything on the enemies' side takes a hit.")]
        [SerializeField] private SoundEffect enemyHit;
        [Tooltip("The player takes a hit.")]
        [SerializeField] private SoundEffect playerHurt;
        [Tooltip("A hit is blocked (the player's guard, the Shield enemy).")]
        [SerializeField] private SoundEffect block;
        [Tooltip("A perfect guard.")]
        [SerializeField] private SoundEffect perfectGuard;
        [Tooltip("An enemy's guard breaks (worn down or BreaksGuard). Empty = silent.")]
        [SerializeField] private SoundEffect guardBreak;
        [Tooltip("Something dies.")]
        [SerializeField] private SoundEffect death;
        [Tooltip("An explosion (Exploder blast).")]
        [SerializeField] private SoundEffect explosion;
        [Tooltip("A coin piece is picked up.")]
        [SerializeField] private SoundEffect coinPickup;
        [Tooltip("A heart is picked up (heals).")]
        [SerializeField] private SoundEffect heartPickup;

        public SoundEffect EnemyHit => enemyHit;
        public SoundEffect PlayerHurt => playerHurt;
        public SoundEffect Block => block;
        public SoundEffect PerfectGuard => perfectGuard;
        public SoundEffect GuardBreak => guardBreak;
        public SoundEffect Death => death;
        public SoundEffect Explosion => explosion;
        public SoundEffect CoinPickup => coinPickup;
        public SoundEffect HeartPickup => heartPickup;
    }
}
