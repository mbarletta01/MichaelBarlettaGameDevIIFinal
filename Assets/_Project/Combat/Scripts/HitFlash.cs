using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Brief flash on a hit. Unscaled time, visible through hitstop.
    /// Character Sprite material: pure flash colour through SpriteEffects. Otherwise: a colour tint (old way).
    /// Damage-over-time ticks don't flash (StatusTintView shows them).
    /// </summary>
    public class HitFlash : MonoBehaviour
    {
        [Tooltip("Found on this object or children if left empty.")]
        [SerializeField] private Hurtbox hurtbox;
        [Tooltip("Found with the SpriteEffects (else first child sprite) if left empty.")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Tooltip("Flash colour. White = classic hit flash.")]
        [SerializeField] private Color flashColor = Color.white;
        [Tooltip("Flash length (real s).")]
        [SerializeField, Min(0f)] private float flashDuration = 0.1f;
        [Tooltip("Reduce Flashing option: flash strength 0..1.")]
        [SerializeField, Range(0f, 1f)] private float reducedFlashAmount = 0.35f;

        private SpriteEffects effects;
        private Color baseColor;
        private float flashUntil = -1f;

        /// <summary>Hit flash showing. Other tinting scripts should wait.</summary>
        public bool IsFlashing => flashUntil >= 0f;

        private void Awake()
        {
            if (hurtbox == null) hurtbox = GetComponentInChildren<Hurtbox>();
            effects = SpriteEffects.On(this);
            if (spriteRenderer == null) spriteRenderer = effects != null ? effects.Renderer : GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null) baseColor = spriteRenderer.color;
        }

        private void OnEnable() { if (hurtbox != null) hurtbox.Hit += OnHit; }
        private void OnDisable() { if (hurtbox != null) hurtbox.Hit -= OnHit; }

        private void OnHit(HitInfo hit)
        {
            if (spriteRenderer == null || hit.IsDamageOverTime) return;
            flashUntil = Time.unscaledTime + flashDuration;
            float amount = Systems.PlayerOptions.ReduceFlashing ? reducedFlashAmount : 1f;
            if (UsesShader) effects.SetFlash(flashColor, amount);
            else spriteRenderer.color = Color.Lerp(baseColor, flashColor, amount);
        }

        private bool UsesShader => effects != null && effects.ShaderReady;

        private void Update()
        {
            if (flashUntil < 0f || Time.unscaledTime < flashUntil) return;
            flashUntil = -1f;
            if (UsesShader) effects.SetFlash(flashColor, 0f);
            else spriteRenderer.color = baseColor;
        }
    }
}
