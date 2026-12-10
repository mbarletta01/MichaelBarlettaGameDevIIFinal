using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.World
{
    /// <summary>
    /// Placeholder Gate view: sinks to Open Height and fades to Open Alpha over Move Duration.
    /// Already open on load = appears open. Timings: GateConfig. Sinks toward its bottom edge.
    /// </summary>
    public class GateView : MonoBehaviour
    {
        [Tooltip("Gate to show. Searches this object and parents if empty.")]
        [SerializeField] private Gate gate;
        [Tooltip("The sprite to move. Found in children if empty.")]
        [SerializeField] private SpriteRenderer body;

        private Vector3 closedScale;
        private Vector3 closedPosition;
        private float pivotFromBottom; // closed body extent below the pivot (parent units)
        private Color closedColor;
        private float openAmount; // 0 = closed, 1 = open

        private void Awake()
        {
            if (gate == null) gate = GetComponentInParent<Gate>();
            if (body == null) body = GetComponentInChildren<SpriteRenderer>();
            if (body != null)
            {
                closedScale = body.transform.localScale;
                closedPosition = body.transform.localPosition;
                closedColor = body.color;
                if (body.sprite != null)
                    pivotFromBottom = body.sprite.pivot.y / body.sprite.pixelsPerUnit * closedScale.y;
            }
        }

        private void OnEnable() { if (gate != null) gate.Changed += OnChanged; }
        private void OnDisable() { if (gate != null) gate.Changed -= OnChanged; }

        private void Start()
        {
            if (gate != null) openAmount = gate.IsOpen ? 1f : 0f; // whatever it is at the start, no animation
            Apply();
        }

        private void OnChanged(WorldSignal _)
        {
            if (gate.LastChangeWasInstant) openAmount = gate.IsOpen ? 1f : 0f;
        }

        private void LateUpdate()
        {
            if (gate == null || gate.Config == null) return;
            float target = gate.IsOpen ? 1f : 0f;
            float duration = gate.Config.MoveDuration;
            openAmount = duration > 0f ? Mathf.MoveTowards(openAmount, target, Time.deltaTime / duration) : target;
            Apply();
        }

        private void Apply()
        {
            if (body == null || gate == null || gate.Config == null) return;
            GateConfig config = gate.Config;
            float eased = Mathf.SmoothStep(0f, 1f, openAmount);
            float height = Mathf.Lerp(1f, config.OpenHeight, eased);
            body.transform.localScale = new Vector3(closedScale.x, closedScale.y * height, closedScale.z);
            // Keep the bottom edge fixed.
            body.transform.localPosition = closedPosition + Vector3.down * (pivotFromBottom * (1f - height));
            Color c = closedColor;
            c.a = closedColor.a * Mathf.Lerp(1f, config.OpenAlpha, eased);
            body.color = c;
        }
    }
}
