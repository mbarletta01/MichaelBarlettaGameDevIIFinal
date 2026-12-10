using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// "No": a smoke puff, a small shake and a sound when a player's hit doesn't count (plain hit on a fire torch,
    /// sword on a cracked wall). Any WorldSignal (HitSwitch, Breakable, Torch). Watches HitRejected only.
    /// </summary>
    public class RejectedHitView : MonoBehaviour
    {
        [Tooltip("Object to watch. Searches this object and parents if empty.")]
        [SerializeField] private WorldSignal signal;
        [Tooltip("Sprite to shake; the puff starts at its centre. Found in children if empty.")]
        [SerializeField] private SpriteRenderer body;
        [Tooltip("Played on a hit that didn't count. Empty = silent.")]
        [SerializeField] private SoundEffect rejectSound;

        [Header("Puff")]
        [Tooltip("Smoke particles. 0 = none.")]
        [SerializeField, Min(0)] private int puffCount = 6;
        [SerializeField] private Color puffColor = new Color(0.6f, 0.6f, 0.62f, 0.85f);
        [Tooltip("Speed (tiles/s), min / max.")]
        [SerializeField] private Vector2 puffSpeed = new Vector2(0.6f, 1.4f);
        [Tooltip("Life (s).")]
        [SerializeField, Min(0.02f)] private float puffLifetime = 0.5f;
        [Tooltip("Particle size (tiles).")]
        [SerializeField, Min(0.01f)] private float puffSize = 0.25f;

        [Header("Shake")]
        [Tooltip("Side-to-side distance (tiles). 0 = no shake.")]
        [SerializeField, Min(0f)] private float shakeDistance = 0.04f;
        [Tooltip("Shake length (real s).")]
        [SerializeField, Min(0.01f)] private float shakeDuration = 0.15f;
        [Tooltip("Min gap between two 'no's (s). Stops a multi-hit swing from spamming.")]
        [SerializeField, Min(0f)] private float repeatGap = 0.2f;

        private Vector3 basePosition;
        private float shookAt = -999f;
        private bool shaking;

        private void Awake()
        {
            if (signal == null) signal = GetComponentInParent<WorldSignal>();
            if (body == null) body = GetComponentInChildren<SpriteRenderer>();
            if (body != null) basePosition = body.transform.localPosition;
        }

        private void OnEnable() { if (signal != null) signal.HitRejected += OnRejected; }
        private void OnDisable() { if (signal != null) signal.HitRejected -= OnRejected; }

        private void OnRejected(WorldSignal _)
        {
            if (Time.unscaledTime - shookAt < repeatGap) return;
            shookAt = Time.unscaledTime;
            shaking = shakeDistance > 0f;
            SoundPlayer.Play(rejectSound, transform.position);
            Vector2 at = body != null ? (Vector2)body.bounds.center : (Vector2)transform.position;
            SparkBurst.Spawn(at, Vector2.up, 100f, puffCount, puffSpeed, 1.5f, puffLifetime, puffSize, puffColor);
        }

        // Writes the position only while shaking: other views (BreakableView's crack shake) own it otherwise.
        private void LateUpdate()
        {
            if (body == null || !shaking) return;
            float t = (Time.unscaledTime - shookAt) / shakeDuration;
            shaking = t < 1f;
            float offset = shaking ? Mathf.Sin(t * Mathf.PI * 6f) * shakeDistance * (1f - t) : 0f;
            body.transform.localPosition = basePosition + Vector3.right * offset;
        }
    }
}
