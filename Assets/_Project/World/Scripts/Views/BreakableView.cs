using GarlicGame.Data;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// Placeholder Breakable view: shake and darken per hit, pop and fade when broken (BreakableConfig).
    /// Break: sound + debris burst (a ParticleSystem child, tinted like the body). Crack: its own sound.
    /// </summary>
    public class BreakableView : MonoBehaviour
    {
        [Tooltip("Breakable to show. Searches this object and parents if empty.")]
        [SerializeField] private Breakable breakable;
        [Tooltip("The sprite to shake and fade. Found in children if empty.")]
        [SerializeField] private SpriteRenderer body;

        [Header("Break effects")]
        [Tooltip("Played on breaking. Empty = silent.")]
        [SerializeField] private SoundEffect breakSound;
        [Tooltip("Played on a hit that doesn't break it yet. Empty = silent.")]
        [SerializeField] private SoundEffect crackSound;
        [Tooltip("Debris burst on breaking. Empty = none.")]
        [SerializeField] private ParticleSystem debris;
        [Tooltip("Debris takes the body's colour.")]
        [SerializeField] private bool tintDebris = true;

        private Vector3 baseScale, basePosition;
        private Color baseColor;
        private float shakeStartedAt = -999f;
        private float brokeAt = -999f;
        private bool broken;

        private void Awake()
        {
            if (breakable == null) breakable = GetComponentInParent<Breakable>();
            if (body == null) body = GetComponentInChildren<SpriteRenderer>();
            if (body == null) return;
            baseScale = body.transform.localScale;
            basePosition = body.transform.localPosition;
            baseColor = body.color;
        }

        private void OnEnable()
        {
            if (breakable == null) return;
            breakable.Cracked += OnCracked;
            breakable.Changed += OnChanged;
        }

        private void OnDisable()
        {
            if (breakable == null) return;
            breakable.Cracked -= OnCracked;
            breakable.Changed -= OnChanged;
        }

        private void Start()
        {
            // Remembered as broken: gone from the first frame.
            if (breakable != null && breakable.IsOn && body != null) body.enabled = false;
            broken = breakable != null && breakable.IsOn;
        }

        private void OnCracked(Breakable _)
        {
            shakeStartedAt = Time.unscaledTime;
            SoundPlayer.Play(crackSound, transform.position);
        }

        private void OnChanged(WorldSignal _)
        {
            broken = breakable.IsOn;
            brokeAt = breakable.LastChangeWasInstant ? -999f : Time.unscaledTime;
            if (broken && breakable.LastChangeWasInstant && body != null) body.enabled = false;
            if (broken && !breakable.LastChangeWasInstant) PlayBreakEffects();
        }

        private void PlayBreakEffects()
        {
            SoundPlayer.Play(breakSound, transform.position);
            if (debris == null) return;
            if (tintDebris && body != null)
            {
                ParticleSystem.MainModule main = debris.main;
                main.startColor = baseColor;
            }
            debris.Play();
        }

        private void LateUpdate()
        {
            if (breakable == null || body == null || breakable.Config == null || !body.enabled) return;
            BreakableConfig config = breakable.Config;

            if (broken)
            {
                // Pop and fade, then hide.
                float t = config.BreakFadeTime > 0f ? (Time.unscaledTime - brokeAt) / config.BreakFadeTime : 1f;
                if (t >= 1f) { body.enabled = false; return; }
                body.transform.localScale = baseScale * (1f + config.BreakPopScale * t);
                body.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (1f - t));
                return;
            }

            // Darker the closer it is to breaking.
            float damage = breakable.HitsToBreak > 1 ? (float)breakable.HitsTaken / (breakable.HitsToBreak - 1) : 0f;
            Color dark = Color.Lerp(baseColor, Color.black, config.CrackDarken * Mathf.Clamp01(damage));
            body.color = new Color(dark.r, dark.g, dark.b, baseColor.a);

            // Shake side to side, fading out.
            float s = config.HitShakeDuration > 0f ? (Time.unscaledTime - shakeStartedAt) / config.HitShakeDuration : 1f;
            float offset = s < 1f ? Mathf.Sin(s * Mathf.PI * 6f) * config.HitShakeDistance * (1f - s) : 0f;
            body.transform.localPosition = basePosition + Vector3.right * offset;
        }
    }
}
