using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>Lamp showing a WorldSignal's state, e.g. one per switch above a door. View only; colours on the prefab.</summary>
    public class SignalLight : MonoBehaviour
    {
        [Tooltip("The switch, group or gate to show.")]
        [SerializeField] private WorldSignal signal;
        [Tooltip("The sprite to colour. Found in children if empty.")]
        [SerializeField] private SpriteRenderer lamp;
        [SerializeField] private Color offColor = new Color(0.25f, 0.25f, 0.3f);
        [SerializeField] private Color onColor = new Color(0.4f, 1f, 0.5f);

        private void Awake()
        {
            if (lamp == null) lamp = GetComponentInChildren<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            if (lamp != null) lamp.color = signal != null && signal.IsOn ? onColor : offColor;
        }

        private void OnDrawGizmosSelected()
        {
            // Show what this light is wired to while placing it.
            if (signal == null) return;
            Gizmos.color = onColor;
            Gizmos.DrawLine(transform.position, signal.transform.position);
        }
    }
}
