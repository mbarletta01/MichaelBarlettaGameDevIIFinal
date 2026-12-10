using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>
    /// Caster's aim line: thin and faint while tracking, solid once locked. View only.
    /// Length = the Caster's attack range.
    /// </summary>
    [RequireComponent(typeof(CasterEnemy))]
    public class CasterView : MonoBehaviour
    {
        [SerializeField] private Material lineMaterial;
        [SerializeField] private Color trackingColor = new Color(1f, 0.6f, 0.2f, 0.35f);
        [SerializeField] private Color lockedColor = new Color(1f, 0.3f, 0.1f, 0.9f);
        [Tooltip("Line width (tiles).")]
        [SerializeField, Min(0.01f)] private float width = 0.06f;

        private CasterEnemy caster;
        private LineRenderer line;

        private void Awake()
        {
            caster = GetComponent<CasterEnemy>();
            line = DebugShapes.CreateLine(transform, "AimLine", lineMaterial, 5, width);
            line.loop = false;
            line.positionCount = 2;
            line.enabled = false;
        }

        private void LateUpdate()
        {
            line.enabled = caster.IsAiming;
            if (!line.enabled) return;

            Color color = caster.AimLocked ? lockedColor : trackingColor;
            line.startColor = color;
            line.endColor = new Color(color.r, color.g, color.b, 0f);
            line.SetPosition(0, caster.BodyCenter);
            line.SetPosition(1, caster.BodyCenter + caster.AimDirection * caster.AttackRange);
        }
    }
}
