using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Shared hit-switch feel. Filters and mode are per switch.
    /// Make another asset (e.g. HitSwitch_Short) for a harder puzzle.
    /// </summary>
    [CreateAssetMenu(fileName = "HitSwitch", menuName = "GarlicGame/World/Hit Switch Config")]
    public class HitSwitchConfig : ScriptableObject
    {
        [Header("Timing (game seconds)")]
        [Tooltip("Timed: on duration per hit (s). Longer = easier.")]
        [SerializeField, Min(0.1f)] private float timedDuration = 4f;
        [Tooltip("Hits closer than this count once (s). Too long = fast toggles feel ignored.")]
        [SerializeField, Min(0f)] private float rehitCooldown = 0.35f;

        [Header("Look (the view reads these)")]
        [Tooltip("Timed: blink warning before off (s).")]
        [SerializeField, Min(0f)] private float warnBeforeOff = 1.2f;
        [Tooltip("Blinks per second while warning.")]
        [SerializeField, Min(0.5f)] private float warnBlinkRate = 6f;
        [Tooltip("Hit pop length (real s).")]
        [SerializeField, Min(0f)] private float hitPopDuration = 0.12f;
        [Tooltip("How much bigger it gets at the peak of the pop (0.2 = 20%).")]
        [SerializeField, Min(0f)] private float hitPopScale = 0.2f;
        [SerializeField] private Color offColor = new Color(0.45f, 0.45f, 0.5f);
        [SerializeField] private Color onColor = new Color(1f, 0.85f, 0.25f);

        public float TimedDuration => timedDuration;
        public float RehitCooldown => rehitCooldown;
        public float WarnBeforeOff => warnBeforeOff;
        public float WarnBlinkRate => warnBlinkRate;
        public float HitPopDuration => hitPopDuration;
        public float HitPopScale => hitPopScale;
        public Color OffColor => offColor;
        public Color OnColor => onColor;
    }
}
