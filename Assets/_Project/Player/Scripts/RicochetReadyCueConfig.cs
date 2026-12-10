using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// The "ricochet is ready" cue, when it goes from not ready to ready: a pulse on the HUD square, a glint on the
    /// garlic, a sound (PlayerSounds Ricochet Ready). Views only; the gameplay is untouched.
    /// </summary>
    [CreateAssetMenu(fileName = "RicochetReadyCue", menuName = "GarlicGame/Player/Ricochet Ready Cue")]
    public class RicochetReadyCueConfig : ScriptableObject
    {
        [Header("HUD square pulse")]
        [Tooltip("Size at the top of the pulse. 1 = no pulse.")]
        [SerializeField, Min(1f)] private float pulseScale = 1.3f;
        [Tooltip("Pulse length (real s).")]
        [SerializeField, Min(0.01f)] private float pulseSeconds = 0.2f;

        [Header("Glint on the garlic")]
        [Tooltip("Glint on / off.")]
        [SerializeField] private bool glintEnabled = true;
        [SerializeField] private Color glintColor = Color.white;
        [Tooltip("Glint strength at its peak, 0..1.")]
        [SerializeField, Range(0f, 1f)] private float glintStrength = 0.55f;
        [Tooltip("Glint length (real s).")]
        [SerializeField, Min(0.01f)] private float glintSeconds = 0.22f;
        [Tooltip("Least time between glints (real s). Ready again sooner = no glint.")]
        [SerializeField, Min(0f)] private float glintQuietSeconds = 4f;
        [Tooltip("Reduce Flashing option: glint strength x this. 0 = no glint.")]
        [SerializeField, Range(0f, 1f)] private float reducedFlashingScale = 0f;

        public float PulseScale => pulseScale;
        public float PulseSeconds => pulseSeconds;
        public bool GlintEnabled => glintEnabled;
        public Color GlintColor => glintColor;
        public float GlintStrength => glintStrength;
        public float GlintSeconds => glintSeconds;
        public float GlintQuietSeconds => glintQuietSeconds;
        public float ReducedFlashingScale => reducedFlashingScale;
    }
}
