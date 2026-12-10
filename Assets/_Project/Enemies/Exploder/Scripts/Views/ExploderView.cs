using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>
    /// Exploder's fuse: ring = blast area, fill = countdown, blinking faster near the end (ExploderConfig). View only.
    /// </summary>
    [RequireComponent(typeof(ExploderEnemy))]
    public class ExploderView : MonoBehaviour
    {
        [SerializeField] private Material lineMaterial;
        [SerializeField] private Color fuseColor = new Color(1f, 0.45f, 0.1f, 0.9f);
        [Tooltip("Blink colour of the ring.")]
        [SerializeField] private Color blinkColor = Color.white;

        private ExploderEnemy exploder;
        private LineRenderer ring;
        private LineRenderer fill;

        private void Awake()
        {
            exploder = GetComponent<ExploderEnemy>();
            ring = DebugShapes.CreateLine(transform, "FuseRing", lineMaterial, 5, 0.08f);
            fill = DebugShapes.CreateLine(transform, "FuseFill", lineMaterial, 5, 0.05f);
            Show(false);
        }

        private void LateUpdate()
        {
            bool show = exploder.IsFuseBurning && exploder.BlastRadius > 0f;
            Show(show);
            if (!show) return;

            float radius = exploder.BlastRadius;
            float period = Mathf.Max(0.01f, exploder.FuseBlinkPeriod);
            bool blinkOff = Mathf.Repeat(exploder.FuseRemaining, period) < period * 0.5f;
            DebugShapes.DrawCircle(ring, exploder.BodyCenter, radius, blinkOff ? blinkColor : fuseColor);
            DebugShapes.DrawCircle(fill, exploder.BodyCenter, Mathf.Max(0.05f, radius * exploder.FuseProgress),
                new Color(fuseColor.r, fuseColor.g, fuseColor.b, fuseColor.a * 0.5f));
        }

        private void Show(bool show)
        {
            ring.enabled = show;
            fill.enabled = show;
        }
    }
}
