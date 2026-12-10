using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GarlicGame.World
{
    /// <summary>A 2D light that follows a WorldSignal: lit torch when on. Fades; flickers a little. View only.</summary>
    [RequireComponent(typeof(Light2D))]
    public class SignalLight2D : MonoBehaviour
    {
        [Tooltip("The switch, group or gate that lights it.")]
        [SerializeField] private WorldSignal signal;
        [Tooltip("Brightness when on.")]
        [SerializeField, Min(0f)] private float onIntensity = 1.2f;
        [Tooltip("Brightness when off. 0 = dark.")]
        [SerializeField, Min(0f)] private float offIntensity;
        [Tooltip("Fade speed (intensity per s).")]
        [SerializeField, Min(0.1f)] private float fadeSpeed = 4f;
        [Tooltip("Flicker size while on (share of brightness). 0 = steady.")]
        [SerializeField, Range(0f, 0.5f)] private float flicker = 0.08f;
        [Tooltip("Flicker speed.")]
        [SerializeField, Min(0f)] private float flickerSpeed = 7f;

        private Light2D lamp;
        private float level;
        private float seed;

        private void Awake()
        {
            lamp = GetComponent<Light2D>();
            seed = Random.value * 100f;
            level = signal != null && signal.IsOn ? onIntensity : offIntensity;
        }

        private void LateUpdate()
        {
            bool on = signal != null && signal.IsOn;
            level = Mathf.MoveTowards(level, on ? onIntensity : offIntensity, fadeSpeed * Time.deltaTime);
            float wobble = on ? 1f + flicker * (Mathf.PerlinNoise(seed, Time.time * flickerSpeed) * 2f - 1f) : 1f;
            lamp.intensity = level * wobble;
            lamp.enabled = lamp.intensity > 0.001f;
        }

        private void OnDrawGizmosSelected()
        {
            if (signal == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, signal.transform.position);
        }
    }
}
