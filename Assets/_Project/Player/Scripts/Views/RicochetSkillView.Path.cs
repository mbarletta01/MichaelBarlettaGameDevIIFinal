using System.Collections.Generic;
using GarlicGame.Combat;
using GarlicGame.Data;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Player
{
    // RicochetSkillView, PATH PREVIEW (wind-up), from IRicochetPreview.PredictPath:
    //   dots   pixel dots drifting along each leg. Strong first legs, then fading; hold-longer legs faint.
    //   ghost  see-through garlic runs the route on the preview clock, with a tail. Hidden between loops.
    // Dots, not lines: lines smear at 640x360.
    public partial class RicochetSkillView
    {
        private const int PathOrder = 11; // under the rings and route lines (not a feel number)

        private readonly List<SpriteRenderer> pathDots = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> ghosts = new List<SpriteRenderer>(); // [0] = the ghost, then its tail
        private SpriteRenderer bodyArt;   // the garlic's own sprite, copied by the ghost
        private Sprite dotSprite;
        private int dotsUsed;

        private void CreatePathVisuals()
        {
            var pixel = new Texture2D(1, 1) { filterMode = FilterMode.Point };
            pixel.SetPixel(0, 0, Color.white);
            pixel.Apply();
            dotSprite = Sprite.Create(pixel, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            Transform visual = transform.Find("Visual");
            if (visual != null) bodyArt = visual.GetComponentInChildren<SpriteRenderer>(true);
        }

        private void DrawPathPreview(RicochetSkillConfig config)
        {
            dotsUsed = 0;
            bool windingUp = preview != null && skill.isActiveAndEnabled && preview.IsPreviewing;
            IReadOnlyList<RicochetPathLeg> legs = windingUp && (look.ShowPathDots || look.ShowGhost) ? preview.PredictPath() : null;

            if (legs != null && look.ShowPathDots)
                for (int i = 0; i < legs.Count; i++)
                    DrawLegDots(legs[i], LegAlpha(i, legs[i].Faint));
            for (int i = dotsUsed; i < pathDots.Count; i++) pathDots[i].enabled = false;

            DrawGhost(legs);
        }

        /// <summary>Strong first legs, then fading. Hold-longer legs faintest.</summary>
        private float LegAlpha(int index, bool faint)
        {
            if (faint) return look.PathPotentialAlpha;
            if (index < look.PathStrongLegs) return look.PathStrongAlpha;
            return look.PathLaterAlpha * Mathf.Pow(look.PathFadePerLeg, index - look.PathStrongLegs);
        }

        private void DrawLegDots(RicochetPathLeg leg, float alpha)
        {
            IReadOnlyList<Vector2> points = leg.Points;
            if (points == null || points.Count < 2 || alpha <= 0f) return;

            float length = 0f;
            for (int i = 1; i < points.Count; i++) length += Vector2.Distance(points[i - 1], points[i]);
            float spacing = look.PathDotSpacing;
            // Dots slide toward the target, wrapping.
            float phase = Mathf.Repeat(Time.unscaledTime * look.PathFlowSpeed, spacing);

            int segment = 1;
            float walkedToSegment = 0f;
            for (float along = phase; along < length; along += spacing)
            {
                while (segment < points.Count - 1 &&
                       walkedToSegment + Vector2.Distance(points[segment - 1], points[segment]) < along)
                {
                    walkedToSegment += Vector2.Distance(points[segment - 1], points[segment]);
                    segment++;
                }
                float segmentLength = Mathf.Max(Vector2.Distance(points[segment - 1], points[segment]), 0.0001f);
                Vector2 at = Vector2.Lerp(points[segment - 1], points[segment], (along - walkedToSegment) / segmentLength);

                float ends = look.PathEndFade > 0f ? Mathf.Clamp01(Mathf.Min(along, length - along) / look.PathEndFade) : 1f;
                PlaceDot(at, alpha * ends);
            }
        }

        private void PlaceDot(Vector2 at, float alpha)
        {
            if (dotsUsed == pathDots.Count)
            {
                var go = new GameObject("RicochetPathDot");
                go.transform.SetParent(transform, false);
                var dot = go.AddComponent<SpriteRenderer>();
                dot.sprite = dotSprite;
                dot.sharedMaterial = look.LineMaterial != null ? look.LineMaterial : DebugShapes.DefaultMaterial;
                dot.sortingLayerID = SortingLayers.Effects;
                dot.sortingOrder = PathOrder;
                pathDots.Add(dot);
            }
            SpriteRenderer d = pathDots[dotsUsed++];
            // Snap to the pixel grid: no shimmer.
            const float PixelsPerTile = 32f;
            d.transform.position = new Vector3(Mathf.Round(at.x * PixelsPerTile) / PixelsPerTile,
                                               Mathf.Round(at.y * PixelsPerTile) / PixelsPerTile, 0f);
            d.transform.localScale = Vector3.one * look.PathDotSize / Mathf.Max(transform.lossyScale.x, 0.0001f);
            Color c = look.PathDotColor;
            d.color = new Color(c.r, c.g, c.b, c.a * alpha);
            d.enabled = true;
        }

        // ---------- The ghost ----------

        private void DrawGhost(IReadOnlyList<RicochetPathLeg> legs)
        {
            int wanted = look.ShowGhost && legs != null && bodyArt != null && bodyArt.sprite != null ? 1 + look.GhostTailCount : 0;
            float loop = 0f;
            if (wanted > 0)
            {
                // Solid legs only, same loop as the rhythm preview.
                foreach (RicochetPathLeg leg in legs)
                    if (!leg.Faint) loop = Mathf.Max(loop, leg.Start + leg.Duration);
                if (loop <= 0f) wanted = 0;
            }

            for (int i = 0; i < Mathf.Max(wanted, ghosts.Count); i++)
            {
                if (i >= wanted)
                {
                    if (i < ghosts.Count) ghosts[i].enabled = false;
                    continue;
                }
                if (i == ghosts.Count) ghosts.Add(CreateGhost());

                float time = Mathf.Repeat(rhythmClock, loop + look.RhythmRestTime) - i * look.GhostTailSpacing;
                SpriteRenderer g = ghosts[i];
                if (time < 0f || time > loop || !GhostPosition(legs, time, out Vector2 at, out Vector2 heading))
                {
                    g.enabled = false; // resting, or tail not started
                    continue;
                }
                g.sprite = bodyArt.sprite;
                g.flipX = heading.x < -0.01f ? !bodyArt.flipX : bodyArt.flipX;
                g.transform.position = at;
                g.transform.localScale = bodyArt.transform.lossyScale * look.GhostScale / Mathf.Max(transform.lossyScale.x, 0.0001f);
                Color c = look.GhostColor;
                g.color = new Color(c.r, c.g, c.b, c.a * (1f - (float)i / (wanted + 0.5f)));
                g.enabled = true;
            }
        }

        private SpriteRenderer CreateGhost()
        {
            var go = new GameObject("RicochetPreviewGhost");
            go.transform.SetParent(transform, false);
            var g = go.AddComponent<SpriteRenderer>();
            g.sharedMaterial = look.LineMaterial != null ? look.LineMaterial : DebugShapes.DefaultMaterial; // unlit glow
            g.sortingLayerID = SortingLayers.Effects; // with the path, over bodies and telegraphs
            g.sortingOrder = PathOrder;
            return g;
        }

        /// <summary>Ghost position `time` s after launch, along the predicted legs.</summary>
        private static bool GhostPosition(IReadOnlyList<RicochetPathLeg> legs, float time, out Vector2 at, out Vector2 heading)
        {
            at = heading = Vector2.zero;
            foreach (RicochetPathLeg leg in legs)
            {
                if (leg.Faint || leg.Points == null || leg.Points.Count < 2) continue;
                if (time > leg.Start + leg.Duration) continue;
                // Points sampled evenly in time: time → index.
                float u = Mathf.Clamp01((time - leg.Start) / Mathf.Max(leg.Duration, 0.0001f)) * (leg.Points.Count - 1);
                int i = Mathf.Min((int)u, leg.Points.Count - 2);
                at = Vector2.Lerp(leg.Points[i], leg.Points[i + 1], u - i);
                heading = leg.Points[i + 1] - leg.Points[i];
                return true;
            }
            return false;
        }

        private void HidePathVisuals()
        {
            foreach (SpriteRenderer d in pathDots) if (d != null) d.enabled = false;
            foreach (SpriteRenderer g in ghosts) if (g != null) g.enabled = false;
        }
    }
}
