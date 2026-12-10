using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>Dodge tuning. Seconds from dodge start. Move -> recovery (locked) -> cooldown.</summary>
    [CreateAssetMenu(fileName = "PlayerDodgeConfig", menuName = "GarlicGame/Player Dodge Config")]
    public class PlayerDodgeConfig : ScriptableObject
    {
        [Header("Motion")]
        [Tooltip("Distance (tiles). Speed derived from this, Duration and the curve.")]
        [SerializeField, Min(0f)] private float distance = 3f;

        [Tooltip("How long the dodge moves you, in seconds.")]
        [SerializeField, Min(0.01f)] private float duration = 0.25f;

        [Tooltip("Speed shape over the dodge; distance unchanged. Front-loaded = punchy; flat = glide.")]
        [SerializeField] private AnimationCurve speedCurve = AnimationCurve.Linear(0f, 1f, 1f, 0.25f);

        [Header("Invulnerability (seconds after dodge start)")]
        [SerializeField, Min(0f)] private float iFrameStart = 0.02f;
        [SerializeField, Min(0f)] private float iFrameEnd = 0.2f;

        [Header("Passing Through Enemies")]
        [Tooltip("Pass through enemies. Some opt out (boss).")]
        [SerializeField] private bool passThroughEnemies = true;
        [Tooltip("Off: pass through only during i-frames. On: whole dodge.")]
        [SerializeField] private bool passThroughWholeDodge = false;

        [Header("Timing")]
        [Tooltip("Locked after moving (s). Spam punish window.")]
        [SerializeField, Min(0f)] private float recovery = 0.08f;

        [Tooltip("After recovery ends, how long before you can dodge again.")]
        [SerializeField, Min(0f)] private float cooldown = 0.15f;

        [Tooltip("Input buffer (s).")]
        [SerializeField, Min(0f)] private float inputBuffer = 0.12f;

        [Header("Exit")]
        [Tooltip("Exit speed (fraction of walk max) if holding a direction. 0 = full stop.")]
        [SerializeField, Range(0f, 1f)] private float exitSpeedFraction = 0.5f;

        public float Distance => distance;
        public float Duration => duration;
        public AnimationCurve SpeedCurve => speedCurve;
        public float IFrameStart => iFrameStart;
        public float IFrameEnd => iFrameEnd;
        public bool PassThroughEnemies => passThroughEnemies;
        public bool PassThroughWholeDodge => passThroughWholeDodge;
        public float Recovery => recovery;
        public float Cooldown => cooldown;
        public float InputBuffer => inputBuffer;
        public float ExitSpeedFraction => exitSpeedFraction;
    }
}
