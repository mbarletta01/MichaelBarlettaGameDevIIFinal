using GarlicGame.Combat;
using UnityEngine;

namespace GarlicGame.Enemies
{
    /// <summary>Swarmer's lunge line during the windup, as long as the lunge carries. View only.</summary>
    [RequireComponent(typeof(SwarmerEnemy))]
    public class SwarmerView : MonoBehaviour
    {
        [SerializeField] private Material lineMaterial;
        [SerializeField] private Color windupColor = new Color(1f, 0.2f, 0.2f, 0.9f);
        [Tooltip("Drawn past the lunge's real reach (tiles).")]
        [SerializeField, Min(0f)] private float extraLength = 0.6f;
        [Tooltip("Line width (tiles).")]
        [SerializeField, Min(0.01f)] private float width = 0.08f;

        private SwarmerEnemy swarmer;
        private LineRenderer line;

        private void Awake()
        {
            swarmer = GetComponent<SwarmerEnemy>();
            line = DebugShapes.CreateLine(transform, "LungeTelegraph", lineMaterial, 5, width);
            line.loop = false;
            line.positionCount = 2;
            line.enabled = false;
        }

        private void LateUpdate()
        {
            line.enabled = swarmer.IsWindingUp;
            if (!line.enabled) return;

            line.startColor = windupColor;
            line.endColor = new Color(windupColor.r, windupColor.g, windupColor.b, 0f);
            line.SetPosition(0, swarmer.BodyCenter);
            line.SetPosition(1, swarmer.BodyCenter + swarmer.Facing * (swarmer.LungeDistance + extraLength));
        }
    }
}
