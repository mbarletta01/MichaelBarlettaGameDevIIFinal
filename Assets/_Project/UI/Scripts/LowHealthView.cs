using System.Text;
using GarlicGame.Combat;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.UI
{
    /// <summary>
    /// Darkens the screen edge when this player's health is low; pulses like a heartbeat. View only.
    /// Look: ScreenEffectsSettings. Reduce Flashing = no pulse.
    /// </summary>
    public class LowHealthView : MonoBehaviour, IDebugInfo
    {
        [Tooltip("Found on this object if empty.")]
        [SerializeField] private Health health;
        [Tooltip("Shows at or below this share of max health. 0.3 = 30%.")]
        [SerializeField, Range(0f, 1f)] private float threshold = 0.3f;
        [Tooltip("Strength right at the threshold, rising to 1 at 1 HP. 0..1.")]
        [SerializeField, Range(0f, 1f)] private float strengthAtThreshold = 0.4f;
        [Tooltip("Heartbeats per second.")]
        [SerializeField, Min(0f)] private float pulseRate = 1.2f;
        [Tooltip("How much the pulse fades it between beats. 0 = steady.")]
        [SerializeField, Range(0f, 1f)] private float pulseDepth = 0.35f;
        [Tooltip("How fast it follows health changes (per s).")]
        [SerializeField, Min(0.1f)] private float fadeSpeed = 2.5f;

        private float shown;

        private void Awake()
        {
            if (health == null) health = GetComponent<Health>();
        }

        private void OnDisable()
        {
            shown = 0f;
            ScreenEffects.SetLowHealth(this, 0f);
        }

        // Real time: keeps beating through hitstop and pause.
        private void Update()
        {
            shown = Mathf.MoveTowards(shown, Target(), fadeSpeed * Time.unscaledDeltaTime);
            ScreenEffects.SetLowHealth(this, shown * Pulse());
        }

        private float Target()
        {
            if (health == null || health.IsDead || threshold <= 0f) return 0f;
            float share = health.Current / Mathf.Max(1f, health.Max);
            if (share > threshold) return 0f;
            return Mathf.Lerp(strengthAtThreshold, 1f, 1f - share / threshold);
        }

        private float Pulse()
        {
            if (PlayerOptions.ReduceFlashing || pulseDepth <= 0f) return 1f;
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseRate * Mathf.PI * 2f); // 0..1
            return 1f - pulseDepth * (1f - beat);
        }

        public string DebugTitle => "Low health warning";

        public void AppendDebugInfo(StringBuilder into) =>
            into.AppendLine(shown > 0f ? $"showing {shown:0.00} (below {threshold * 100f:0}% health)" : "off");
    }
}
