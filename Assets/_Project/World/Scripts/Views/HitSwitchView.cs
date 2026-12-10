using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>Placeholder HitSwitch view: Off / On colour, hit pop, timed blink. From HitSwitchConfig.</summary>
    public class HitSwitchView : MonoBehaviour
    {
        [Tooltip("Switch to show. Searches this object and parents if empty.")]
        [SerializeField] private HitSwitch hitSwitch;
        [Tooltip("The sprite to colour and pop. Found in children if empty.")]
        [SerializeField] private SpriteRenderer body;

        private Vector3 baseScale;
        private float popStartedAt = -999f;

        private void Awake()
        {
            if (hitSwitch == null) hitSwitch = GetComponentInParent<HitSwitch>();
            if (body == null) body = GetComponentInChildren<SpriteRenderer>();
            if (body != null) baseScale = body.transform.localScale;
        }

        private void OnEnable() { if (hitSwitch != null) hitSwitch.Struck += OnStruck; }
        private void OnDisable() { if (hitSwitch != null) hitSwitch.Struck -= OnStruck; }

        private void OnStruck(HitSwitch _) => popStartedAt = Time.unscaledTime;

        private void LateUpdate()
        {
            if (hitSwitch == null || body == null || hitSwitch.Config == null) return;
            HitSwitchConfig config = hitSwitch.Config;

            bool lit = hitSwitch.IsOn;
            // Timed switch ending: blink.
            float left = hitSwitch.TimeLeft;
            if (lit && hitSwitch.Mode == SwitchMode.Timed && left > 0f && left <= config.WarnBeforeOff)
                lit = Mathf.Repeat(Time.time * config.WarnBlinkRate, 1f) < 0.5f;
            body.color = lit ? config.OnColor : config.OffColor;

            // Pop up and back over Hit Pop Duration (real time).
            float t = config.HitPopDuration > 0f ? (Time.unscaledTime - popStartedAt) / config.HitPopDuration : 1f;
            float pop = t < 1f ? Mathf.Sin(t * Mathf.PI) * config.HitPopScale : 0f;
            body.transform.localScale = baseScale * (1f + pop);
        }
    }
}
