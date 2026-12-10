using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>Charger's aim line during the windup: faint while tracking, solid once locked. View only.</summary>
    [RequireComponent(typeof(ChargerEnemy))]
    public class ChargerView : MonoBehaviour
    {
        [SerializeField] private Material lineMaterial;
        [SerializeField] private Color aimingColor = new Color(1f, 0.3f, 0.3f, 0.3f);
        [SerializeField] private Color lockedColor = new Color(1f, 0.1f, 0.1f, 0.9f);
        [Tooltip("Aim line length (tiles).")]
        [SerializeField, Min(0f)] private float telegraphLength = 4f;
        [Tooltip("Line width (tiles).")]
        [SerializeField, Min(0.01f)] private float width = 0.1f;

        private ChargerEnemy charger;
        private LineRenderer line;

        private void Awake()
        {
            charger = GetComponent<ChargerEnemy>();
            line = DebugShapes.CreateLine(transform, "ChargeTelegraph", lineMaterial, 5, width);
            line.loop = false;
            line.positionCount = 2;
            line.enabled = false;
        }

        private void LateUpdate()
        {
            line.enabled = charger.IsWindingUp;
            if (!line.enabled) return;

            Color color = charger.AimLocked ? lockedColor : aimingColor;
            line.startColor = color;
            line.endColor = new Color(color.r, color.g, color.b, 0f);
            line.SetPosition(0, charger.BodyCenter);
            line.SetPosition(1, charger.BodyCenter + charger.Facing * telegraphLength);
        }
    }
}
