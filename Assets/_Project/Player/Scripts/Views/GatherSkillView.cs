using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Gather visuals. Watches PlayerGatherSkill and its vortex, never changes gameplay. Placeholder lines.
    ///   wind-up: line to the landing spot + faint reach ring there.
    ///   flying:  small ring on the vortex.
    ///   open:    reach ring tightening to the core, core ring, swirl arcs turning.
    /// Sizes and timings come from GatherSkillConfig; colours here (set on the Player prefab).
    /// </summary>
    [RequireComponent(typeof(PlayerGatherSkill))]
    public class GatherSkillView : MonoBehaviour
    {
        [Tooltip("Lines. Empty = default.")]
        [SerializeField] private Material lineMaterial;
        [Tooltip("Aim line + landing ring.")]
        [SerializeField] private Color aimColor = new Color(0.6f, 0.9f, 1f, 0.8f);
        [Tooltip("Reach ring while aiming.")]
        [SerializeField] private Color reachPreviewColor = new Color(0.6f, 0.9f, 1f, 0.25f);
        [Tooltip("Vortex rings and swirl.")]
        [SerializeField] private Color vortexColor = new Color(0.55f, 0.85f, 1f, 0.9f);
        [Tooltip("Line width (tiles).")]
        [SerializeField, Min(0.01f)] private float lineWidth = 0.06f;
        [Tooltip("Swirl turn speed (deg/s, real time).")]
        [SerializeField] private float swirlSpeed = 540f;
        [Tooltip("Swirl arcs.")]
        [SerializeField, Range(0, 6)] private int swirlArms = 3;

        private const int Order = 13; // over the floor, with the other skill lines (not a feel number)
        private const int ArcPoints = 8;

        private PlayerGatherSkill skill;
        private LineRenderer aimLine, landingRing, reachRing, coreRing;
        private LineRenderer[] arms;

        private void Awake()
        {
            skill = GetComponent<PlayerGatherSkill>();
            aimLine = Line("GatherAimLine");
            landingRing = Line("GatherLandingRing");
            reachRing = Line("GatherReachRing");
            coreRing = Line("GatherCoreRing");
            arms = new LineRenderer[swirlArms];
            for (int i = 0; i < arms.Length; i++) arms[i] = Line("GatherSwirl");
        }

        private void OnDisable() => HideAll();

        private void LateUpdate()
        {
            GatherSkillConfig config = skill.Config;
            if (config == null) return;
            HideAll();
            GatherVortex vortex = skill.Vortex;
            if (skill.IsWindingUp && skill.isActiveAndEnabled) DrawAim(config);
            else if (vortex != null) DrawVortex(vortex);
        }

        private void DrawAim(GatherSkillConfig config)
        {
            Vector2 from = skill.FeetCenter;
            Vector2 to = skill.AimPoint;
            aimLine.enabled = true;
            aimLine.loop = false;
            aimLine.positionCount = 2;
            aimLine.startColor = aimLine.endColor = aimColor;
            aimLine.SetPosition(0, from);
            aimLine.SetPosition(1, to);
            Circle(landingRing, to, config.CoreRadius, aimColor);
            Circle(reachRing, to, config.PullRadius, reachPreviewColor);
        }

        private void DrawVortex(GatherVortex vortex)
        {
            Vector2 center = vortex.Center;
            if (vortex.Current == GatherVortex.Phase.Flying)
            {
                Circle(coreRing, center, Mathf.Max(0.2f, vortex.CoreRadius * 0.5f), vortexColor);
                return;
            }

            float t = vortex.OpenProgress;
            Color fading = new Color(vortexColor.r, vortexColor.g, vortexColor.b, vortexColor.a * (1f - 0.6f * t));
            Circle(reachRing, center, Mathf.Lerp(vortex.PullRadius, vortex.CoreRadius, t), fading); // tightens as it pulls
            Circle(coreRing, center, vortex.CoreRadius, vortexColor);

            float spin = Time.unscaledTime * swirlSpeed;
            for (int i = 0; i < arms.Length; i++)
                DrawArm(arms[i], center, vortex.CoreRadius, Mathf.Lerp(vortex.PullRadius, vortex.CoreRadius, t),
                    spin + 360f * i / arms.Length, fading);
        }

        /// <summary>One curved arm from the outer ring in to the core.</summary>
        private void DrawArm(LineRenderer arm, Vector2 center, float inner, float outer, float startAngle, Color color)
        {
            arm.enabled = true;
            arm.loop = false;
            arm.positionCount = ArcPoints;
            arm.startColor = color;
            arm.endColor = new Color(color.r, color.g, color.b, 0f);
            for (int p = 0; p < ArcPoints; p++)
            {
                float u = p / (float)(ArcPoints - 1);
                float angle = (startAngle + 120f * u) * Mathf.Deg2Rad; // sweeps a third of a turn going in
                float radius = Mathf.Lerp(outer, inner, u);
                arm.SetPosition(p, center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
        }

        private void Circle(LineRenderer line, Vector2 center, float radius, Color color)
        {
            line.enabled = true;
            DebugShapes.DrawCircle(line, center, radius, color, 32);
        }

        private LineRenderer Line(string lineName)
        {
            LineRenderer line = DebugShapes.CreateLine(transform, lineName, lineMaterial, Order, lineWidth);
            line.enabled = false;
            return line;
        }

        private void HideAll()
        {
            foreach (LineRenderer line in new[] { aimLine, landingRing, reachRing, coreRing })
                if (line != null) line.enabled = false;
            if (arms != null)
                foreach (LineRenderer arm in arms) if (arm != null) arm.enabled = false;
        }
    }
}
