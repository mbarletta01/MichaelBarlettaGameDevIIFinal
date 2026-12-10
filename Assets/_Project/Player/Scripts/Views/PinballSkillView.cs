using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using UnityEngine;

namespace GarlicGame.Player
{
    /// <summary>
    /// Pinball look. Read-only.
    ///   wind-up  bank-shot line (fading), ring at each bounce
    ///   flight   next-bounce ring: green = flip would count, red = too late; bounce counter (x3)
    /// Ring and FLIP / EARLY text: SpinningTopView. Look: SpinningTopViewConfig.
    /// </summary>
    [RequireComponent(typeof(PlayerPinballSkill))]
    public class PinballSkillView : MonoBehaviour, IGuiDrawer
    {
        [SerializeField] private SpinningTopViewConfig look;

        private const int LineOrder = 13;      // draw order among the placeholder lines (not a feel number)
        private const int MarkerSegments = 16;

        private PlayerPinballSkill skill;
        private LineRenderer previewLine, bounceMarker;
        private readonly List<LineRenderer> previewMarkers = new List<LineRenderer>();

        private void OnValidate() => ConfigAutoAssign.Fill(ref look, this);

        private void Awake()
        {
            ConfigAutoAssign.Fill(ref look, this);
            skill = GetComponent<PlayerPinballSkill>();
            if (look == null)
            {
                Debug.LogError($"{name}: PinballSkillView has no SpinningTopViewConfig.", this);
                enabled = false;
                return;
            }
            previewLine = CreateLine("PinballPreview", look.PreviewWidth);
            bounceMarker = CreateLine("PinballNextBounce", look.MarkerWidth);
        }

        private void OnDisable()
        {
            ImmediateGui.Remove(this);
            if (previewLine != null) previewLine.enabled = false;
            if (bounceMarker != null) bounceMarker.enabled = false;
            HidePreviewMarkersFrom(0);
        }

        // LateUpdate: uses this frame's aim.
        private void LateUpdate()
        {
            PinballSkillConfig config = skill.Config;
            if (config == null) return;
            DrawPreview(skill.IsWindingUp);
            DrawBounceMarker(skill.IsActive && config.UseFlipper, config);
        }

        private void DrawPreview(bool show)
        {
            IReadOnlyList<Vector2> points = skill.PreviewPoints;
            if (!show || points.Count < 2)
            {
                previewLine.enabled = false;
                HidePreviewMarkersFrom(0);
                return;
            }

            Color color = look.ChargeColor(skill.MinWindUpReached, skill.Charge);
            previewLine.enabled = true;
            previewLine.positionCount = points.Count;
            previewLine.startColor = color;
            previewLine.endColor = new Color(color.r, color.g, color.b, color.a * look.PreviewEndOpacity);
            for (int i = 0; i < points.Count; i++) previewLine.SetPosition(i, points[i]);

            // Ring at each bounce point.
            int bouncePoints = points.Count - 2;
            for (int i = 0; i < bouncePoints; i++)
            {
                LineRenderer marker = GetPreviewMarker(i);
                marker.enabled = true;
                DebugShapes.DrawCircle(marker, points[i + 1], look.BounceMarkerRadius, color, MarkerSegments);
            }
            HidePreviewMarkersFrom(Mathf.Max(0, bouncePoints));
        }

        private void DrawBounceMarker(bool show, PinballSkillConfig config)
        {
            if (!show || !skill.NextBounceKnown)
            {
                bounceMarker.enabled = false;
                return;
            }

            Color color = skill.FlipRuined ? look.FlipRuinedColor
                : skill.FlipQueued || skill.TimeToNextBounce <= config.WindowBefore ? look.PressNowColor
                : look.BounceMarkerColor;
            bounceMarker.enabled = true;
            DebugShapes.DrawCircle(bounceMarker, skill.NextBouncePoint, look.BounceMarkerRadius, color, MarkerSegments);
        }

        private void OnEnable() => ImmediateGui.Add(this);

        public void DrawGui()
        {
            if (look != null && skill.IsActive && skill.Bounces > 0)
                DebugGUI.WorldLabel(skill.OverHead + Vector3.up * 0.45f, $"x{skill.Bounces}");
        }

        private LineRenderer CreateLine(string lineName, float width)
        {
            LineRenderer line = DebugShapes.CreateLine(transform, lineName, look.LineMaterial, LineOrder, width);
            line.loop = false;
            line.enabled = false;
            return line;
        }

        private LineRenderer GetPreviewMarker(int index)
        {
            while (previewMarkers.Count <= index) previewMarkers.Add(CreateLine("PinballBounceMarker", look.MarkerWidth));
            return previewMarkers[index];
        }

        private void HidePreviewMarkersFrom(int first)
        {
            for (int i = first; i < previewMarkers.Count; i++) previewMarkers[i].enabled = false;
        }
    }
}
