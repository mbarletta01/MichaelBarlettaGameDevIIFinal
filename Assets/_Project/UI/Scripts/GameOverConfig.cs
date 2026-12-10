using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>End-of-fight feel: death (slow-mo, fade, Retry) and victory. GameOverScreen. Real seconds.</summary>
    [CreateAssetMenu(fileName = "GameOverConfig", menuName = "GarlicGame/Game Over Config")]
    public class GameOverConfig : ScriptableObject
    {
        [Header("Defeat")]
        [Tooltip("Game speed right after the player dies. 1 = no slow motion.")]
        [SerializeField, Range(0.05f, 1f)] private float deathSlowMotionScale = 0.3f;
        [Tooltip("How long the death slow motion lasts (real seconds).")]
        [SerializeField, Min(0f)] private float deathSlowMotionDuration = 1.2f;
        [Tooltip("Death to Retry prompt (real s); game freezes then.")]
        [SerializeField, Min(0f)] private float defeatPromptDelay = 1.6f;
        [Tooltip("Death tint. Alpha = darkness.")]
        [SerializeField] private Color defeatFadeColor = new Color(0f, 0f, 0f, 0.65f);
        [Tooltip("Real seconds for the tint to fade in.")]
        [SerializeField, Min(0.01f)] private float defeatFadeDuration = 1.2f;
        [Tooltip("On: Retry at full health. Off: health on room entry.")]
        [SerializeField] private bool retryWithFullHealth = true;

        [Header("Victory")]
        [Tooltip("Game speed right after the fight is won. 1 = no slow motion.")]
        [SerializeField, Range(0.05f, 1f)] private float victorySlowMotionScale = 0.4f;
        [Tooltip("How long the victory slow motion lasts (real seconds).")]
        [SerializeField, Min(0f)] private float victorySlowMotionDuration = 1f;
        [Tooltip("Real seconds from winning until the Victory prompt appears.")]
        [SerializeField, Min(0f)] private float victoryPromptDelay = 2f;
        [Tooltip("Freeze behind Victory. Off = room keeps running.")]
        [SerializeField] private bool pauseBehindVictoryPrompt = true;

        public float DeathSlowMotionScale => deathSlowMotionScale;
        public float DeathSlowMotionDuration => deathSlowMotionDuration;
        public float DefeatPromptDelay => defeatPromptDelay;
        public Color DefeatFadeColor => defeatFadeColor;
        public float DefeatFadeDuration => defeatFadeDuration;
        public bool RetryWithFullHealth => retryWithFullHealth;

        public float VictorySlowMotionScale => victorySlowMotionScale;
        public float VictorySlowMotionDuration => victorySlowMotionDuration;
        public float VictoryPromptDelay => victoryPromptDelay;
        public bool PauseBehindVictoryPrompt => pauseBehindVictoryPrompt;
    }
}
