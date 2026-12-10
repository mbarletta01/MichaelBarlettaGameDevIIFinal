using System.Collections.Generic;
using System.Text;
using GarlicGame.Systems;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Draws every ground warning in the scene (GarlicGame/GroundWarning shader): danger disc filling to impact,
    /// white blink just before, shadow of the falling thing, flash on landing. On GameSystems. Draws only.
    /// </summary>
    public class GroundWarningsView : MonoBehaviour, IDebugInfo
    {
        [SerializeField] private GroundWarningStyle style;

        private class Marker
        {
            public IGroundWarning Warning;   // null once ended
            public SpriteRenderer Disc;
            public SpriteRenderer Shadow;
            public float Age;                // game s shown
            public float FlashLeft;          // real s of landing flash left
            public float LastRadius;
            public Color LastColor;
        }

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int FillId = Shader.PropertyToID("_Fill");
        private static readonly int RadiusPxId = Shader.PropertyToID("_RadiusPx");
        private static readonly int RingPxId = Shader.PropertyToID("_RingPx");
        private static readonly int BaseAlphaId = Shader.PropertyToID("_BaseAlpha");
        private static readonly int FillAlphaId = Shader.PropertyToID("_FillAlpha");
        private static readonly int CheckerId = Shader.PropertyToID("_Checker");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly int RingFlashId = Shader.PropertyToID("_RingFlash");
        private static readonly int ShadowId = Shader.PropertyToID("_Shadow");

        private readonly List<Marker> markers = new List<Marker>();
        private readonly Stack<Marker> spare = new Stack<Marker>();
        private MaterialPropertyBlock block;

        private void OnEnable()
        {
            block = new MaterialPropertyBlock();
            GroundWarnings.Appeared += OnAppeared;
            GroundWarnings.Ended += OnEnded;
            if (style == null || style.Material == null || style.Quad == null)
                Debug.LogError("GroundWarningsView: style, material or quad missing. Ground warnings won't show.", this);
        }

        private void OnDisable()
        {
            GroundWarnings.Appeared -= OnAppeared;
            GroundWarnings.Ended -= OnEnded;
        }

        private void OnAppeared(IGroundWarning warning)
        {
            if (style == null || style.Material == null || style.Quad == null) return;
            Marker m = spare.Count > 0 ? spare.Pop() : NewMarker();
            m.Warning = warning;
            m.Age = 0f;
            m.FlashLeft = 0f;
            m.Disc.enabled = true;
            markers.Add(m);
        }

        private void OnEnded(IGroundWarning warning, bool impact)
        {
            foreach (Marker m in markers)
            {
                if (m.Warning != warning) continue;
                // Ended before ever drawn (instant blast): flash at full size.
                if (m.Age <= 0f) { m.LastRadius = warning.Radius; m.LastColor = style.ColorFor(warning); }
                m.Warning = null;
                m.Shadow.enabled = false;
                m.FlashLeft = impact ? style.ImpactFlashTime : 0f;
                return;
            }
        }

        private void LateUpdate()
        {
            for (int i = markers.Count - 1; i >= 0; i--)
            {
                Marker m = markers[i];
                bool alive = m.Warning != null ? DrawLive(m) : DrawFlash(m);
                if (alive) continue;
                m.Disc.enabled = false;
                m.Shadow.enabled = false;
                markers.RemoveAt(i);
                spare.Push(m);
            }
        }

        // ---------- Drawing ----------

        private bool DrawLive(Marker m)
        {
            IGroundWarning w = m.Warning;
            m.Age += Time.deltaTime;
            bool lingering = w.Kind == GroundWarningKind.Lingering;

            float grow = lingering || style.AppearTime <= 0f ? 1f
                : Mathf.Lerp(style.AppearScale, 1f, Mathf.Clamp01(m.Age / style.AppearTime));
            float radius = w.Radius * grow;
            Color color = style.ColorFor(w);
            float flash = 0f;
            float fill = Mathf.Clamp01(w.Progress);

            if (lingering)
            {
                // No countdown fill: a steady area that fades out at the end.
                fill = 0f;
                if (style.LingeringFadeTime > 0f) color.a *= Mathf.Clamp01(w.TimeLeft / style.LingeringFadeTime);
            }
            else if (w.TimeLeft <= style.BlinkBeforeImpact && Mathf.Repeat(w.TimeLeft, style.BlinkPeriod) < style.BlinkPeriod * 0.5f)
            {
                flash = FlashStrength;
            }

            Place(m.Disc, w.Center, radius, color, fill, flash, shadow: false, FreezeShimmer());
            m.LastRadius = w.Radius;
            m.LastColor = color;

            m.Shadow.enabled = w.FallHeight >= 0f;
            if (m.Shadow.enabled)
                Place(m.Shadow, w.Center, w.Radius * style.ShadowSize(w.FallHeight), style.ShadowColor, 0f, 0f, shadow: true);
            return true;
        }

        /// <summary>Landing flash: full white disc growing and fading. Real time, so it shows through hitstop.</summary>
        private bool DrawFlash(Marker m)
        {
            if (m.FlashLeft <= 0f) return false;
            m.FlashLeft -= Time.unscaledDeltaTime;
            float t = 1f - Mathf.Clamp01(m.FlashLeft / Mathf.Max(0.01f, style.ImpactFlashTime)); // 0 -> 1
            Color color = m.LastColor;
            color.a *= 1f - t;
            float radius = m.LastRadius * Mathf.Lerp(1f, style.ImpactFlashGrow, t);
            Place(m.Disc, m.Disc.transform.position, radius, color, 1f, FlashStrength, shadow: false);
            return m.FlashLeft > 0f;
        }

        private static float FlashStrength => PlayerOptions.ReduceFlashing ? 0.35f : 1f;

        /// <summary>Edge shimmer while a freeze-frame holds the countdown (not pause). Real time.</summary>
        private float FreezeShimmer()
        {
            if (!style.ShimmerDuringFreeze || !HitStop.IsActive || HitStop.IsPaused) return 0f;
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * style.ShimmerSpeed * 2f * Mathf.PI);
            return wave * style.ShimmerAmount * FlashStrength;
        }

        private void Place(SpriteRenderer r, Vector2 center, float radius, Color color, float fill, float flash, bool shadow, float ringFlash = 0f)
        {
            r.transform.position = center;
            r.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            r.GetPropertyBlock(block);
            block.SetColor(ColorId, color);
            block.SetFloat(FillId, fill);
            block.SetFloat(RadiusPxId, Mathf.Max(1f, Mathf.Round(radius * style.PixelsPerUnit)));
            block.SetFloat(RingPxId, style.RingPixels);
            block.SetFloat(BaseAlphaId, style.BaseAlpha);
            block.SetFloat(FillAlphaId, style.FillAlpha);
            block.SetFloat(CheckerId, style.Checker ? 1f : 0f);
            block.SetFloat(FlashId, flash);
            block.SetFloat(RingFlashId, ringFlash);
            block.SetFloat(ShadowId, shadow ? 1f : 0f);
            r.SetPropertyBlock(block);
        }

        private Marker NewMarker()
        {
            return new Marker
            {
                Disc = NewRenderer("GroundWarning", style.SortingOrder),
                Shadow = NewRenderer("GroundWarningShadow", style.SortingOrder + 1), // over the disc
            };
        }

        private SpriteRenderer NewRenderer(string label, int order)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = style.Quad;
            r.sharedMaterial = style.Material;
            r.sortingLayerID = SortingLayers.GroundDetail; // on the floor, under shadows
            r.sortingOrder = order;
            return r;
        }

        // ---------- F1 ----------

        public string DebugTitle => "Ground warnings";

        public void AppendDebugInfo(StringBuilder into)
        {
            int live = 0;
            foreach (Marker m in markers) if (m.Warning != null) live++;
            into.Append("showing: ").Append(live).Append("   landing flashes: ").AppendLine((markers.Count - live).ToString());
        }
    }
}
