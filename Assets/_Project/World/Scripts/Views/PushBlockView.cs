using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>Placeholder PushBlock view: shakes when a push can't move it. From PushBlockConfig.</summary>
    public class PushBlockView : MonoBehaviour
    {
        [Tooltip("Block to show. Searches this object and parents if empty.")]
        [SerializeField] private PushBlock block;
        [Tooltip("The sprite to shake. Found in children if empty.")]
        [SerializeField] private SpriteRenderer body;

        private Vector3 basePosition;
        private float shakeStartedAt = -999f;

        private void Awake()
        {
            if (block == null) block = GetComponentInParent<PushBlock>();
            if (body == null) body = GetComponentInChildren<SpriteRenderer>();
            if (body != null) basePosition = body.transform.localPosition;
        }

        private void OnEnable() { if (block != null) block.Blocked += OnBlocked; }
        private void OnDisable() { if (block != null) block.Blocked -= OnBlocked; }

        private void OnBlocked(PushBlock _) => shakeStartedAt = Time.unscaledTime;

        private void LateUpdate()
        {
            if (block == null || body == null || block.Config == null) return;
            PushBlockConfig config = block.Config;
            float t = config.BlockedShakeDuration > 0f ? (Time.unscaledTime - shakeStartedAt) / config.BlockedShakeDuration : 1f;
            float offset = t < 1f ? Mathf.Sin(t * Mathf.PI * 6f) * config.BlockedShakeDistance * (1f - t) : 0f;
            body.transform.localPosition = basePosition + Vector3.right * offset;
        }
    }
}
