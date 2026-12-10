using GarlicGame.Data;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Weapons
{
    /// <summary>Upgrade station look: pop + sound on a successful upgrade (real time: the screen pauses). Watches UpgradeStation only.</summary>
    public class UpgradeStationView : MonoBehaviour
    {
        [Tooltip("Station to show. Searches parents if empty.")]
        [SerializeField] private UpgradeStation station;
        [Tooltip("Sprite to pop. Found in children if empty.")]
        [SerializeField] private SpriteRenderer body;
        [Tooltip("Played on a successful upgrade. Empty = silent.")]
        [SerializeField] private SoundEffect upgradeSound;
        [Tooltip("Pop size (x scale at the peak).")]
        [SerializeField, Min(1f)] private float popScale = 1.2f;
        [Tooltip("Pop length (real s).")]
        [SerializeField, Min(0.01f)] private float popDuration = 0.25f;

        private Vector3 baseScale;
        private float poppedAt = -999f;

        private void Awake()
        {
            if (station == null) station = GetComponentInParent<UpgradeStation>();
            if (body == null) body = GetComponentInChildren<SpriteRenderer>();
            if (body != null) baseScale = body.transform.localScale;
        }

        private void OnEnable() { if (station != null) station.Upgraded += OnUpgraded; }
        private void OnDisable() { if (station != null) station.Upgraded -= OnUpgraded; }

        private void OnUpgraded(WeaponDefinition weapon, int tier)
        {
            poppedAt = Time.unscaledTime; // the screen pauses the game
            SoundPlayer.Play(upgradeSound, transform.position);
        }

        private void LateUpdate()
        {
            if (body == null) return;
            float t = (Time.unscaledTime - poppedAt) / popDuration;
            float pop = t < 1f ? Mathf.Sin(t * Mathf.PI) * (popScale - 1f) : 0f;
            body.transform.localScale = baseScale * (1f + pop);
        }
    }
}
