using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>Look of every ground warning (lobbed shots, meteors, crushers, puddles). Timing comes from gameplay.</summary>
    [CreateAssetMenu(fileName = "GroundWarningStyle", menuName = "GarlicGame/Combat/Ground Warning Style")]
    public class GroundWarningStyle : ScriptableObject
    {
        [Header("Drawing")]
        [Tooltip("Material using GarlicGame/GroundWarning.")]
        [SerializeField] private Material material;
        [Tooltip("1x1 tile white square.")]
        [SerializeField] private Sprite quad;
        [Tooltip("Sorting order. Above the floor (-100), below shadows (-1).")]
        [SerializeField] private int sortingOrder = -2;
        [Tooltip("Art pixels per tile. Keeps edges on the pixel grid.")]
        [SerializeField, Min(1)] private int pixelsPerUnit = 32;

        [Header("Colours")]
        [SerializeField] private Color thrown = new Color(1f, 0.2f, 0.2f, 1f);
        [SerializeField] private Color addLanding = new Color(0.5f, 1f, 0.4f, 1f);
        [SerializeField] private Color meteor = new Color(1f, 0.55f, 0.1f, 1f);
        [Tooltip("Crusher while it still follows you.")]
        [SerializeField] private Color crusherTracking = new Color(0.9f, 0.4f, 0.9f, 0.7f);
        [Tooltip("Crusher once locked in place.")]
        [SerializeField] private Color crusherLocked = new Color(1f, 0.1f, 0.3f, 1f);
        [SerializeField] private Color lingering = new Color(0.6f, 1f, 0.2f, 0.9f);
        [Tooltip("Blasts (Exploder death, chain reactions).")]
        [SerializeField] private Color explosion = new Color(1f, 0.55f, 0.1f, 0.9f);

        [Header("Shape")]
        [Tooltip("Edge ring width (art pixels).")]
        [SerializeField, Min(1f)] private float ringPixels = 2f;
        [Tooltip("Inside before it fills. 0 = only the ring.")]
        [SerializeField, Range(0f, 1f)] private float baseAlpha = 0.3f;
        [Tooltip("Filled part.")]
        [SerializeField, Range(0f, 1f)] private float fillAlpha = 0.5f;
        [Tooltip("Checker pattern inside: reads as an area without hiding the floor.")]
        [SerializeField] private bool checker = true;
        [Tooltip("Incoming warnings appear at this share of full size and grow to it (0..1). 1 = no grow.")]
        [SerializeField, Range(0.1f, 1f)] private float appearScale = 0.6f;
        [Tooltip("Time to grow to full size (game s).")]
        [SerializeField, Min(0f)] private float appearTime = 0.12f;

        [Header("Countdown")]
        [Tooltip("Blinks white this long before impact (game s). 0 = no blink.")]
        [SerializeField, Min(0f)] private float blinkBeforeImpact = 0.35f;
        [Tooltip("One blink on + off (s).")]
        [SerializeField, Min(0.02f)] private float blinkPeriod = 0.16f;

        [Header("During hitstop")]
        [Tooltip("Edge ring shimmers while a freeze-frame holds the countdown, so it reads as paused, not stuck.")]
        [SerializeField] private bool shimmerDuringFreeze = true;
        [Tooltip("Shimmer strength: how white the ring gets (0..1).")]
        [SerializeField, Range(0f, 1f)] private float shimmerAmount = 0.6f;
        [Tooltip("Shimmers per real second.")]
        [SerializeField, Min(0.1f)] private float shimmerSpeed = 12f;

        [Header("Landing")]
        [Tooltip("White flash after impact (real s). 0 = none.")]
        [SerializeField, Min(0f)] private float impactFlashTime = 0.2f;
        [Tooltip("Flash grows to this size (x radius).")]
        [SerializeField, Min(1f)] private float impactFlashGrow = 1.3f;
        [Tooltip("Lingering hazards fade over their last this-many s.")]
        [SerializeField, Min(0f)] private float lingeringFadeTime = 0.5f;

        [Header("Shadow of the falling thing")]
        [SerializeField] private Color shadowColor = new Color(0f, 0f, 0f, 0.45f);
        [Tooltip("Shadow size at the ground (x radius).")]
        [SerializeField, Range(0.1f, 1.5f)] private float shadowSizeLanded = 0.8f;
        [Tooltip("Shadow size when high up (x radius).")]
        [SerializeField, Range(0.05f, 1.5f)] private float shadowSizeHigh = 0.25f;
        [Tooltip("Height counted as 'high up' (tiles).")]
        [SerializeField, Min(0.1f)] private float shadowHighAt = 5f;

        public Material Material => material;
        public Sprite Quad => quad;
        public int SortingOrder => sortingOrder;
        public int PixelsPerUnit => pixelsPerUnit;
        public float RingPixels => ringPixels;
        public float BaseAlpha => baseAlpha;
        public float FillAlpha => fillAlpha;
        public bool Checker => checker;
        public float AppearScale => appearScale;
        public float AppearTime => appearTime;
        public float BlinkBeforeImpact => blinkBeforeImpact;
        public float BlinkPeriod => blinkPeriod;
        public bool ShimmerDuringFreeze => shimmerDuringFreeze;
        public float ShimmerAmount => shimmerAmount;
        public float ShimmerSpeed => shimmerSpeed;
        public float ImpactFlashTime => impactFlashTime;
        public float ImpactFlashGrow => impactFlashGrow;
        public float LingeringFadeTime => lingeringFadeTime;
        public Color ShadowColor => shadowColor;

        public Color ColorFor(IGroundWarning w)
        {
            switch (w.Kind)
            {
                case GroundWarningKind.AddLanding: return addLanding;
                case GroundWarningKind.Meteor: return meteor;
                case GroundWarningKind.Crusher: return w.Locked ? crusherLocked : crusherTracking;
                case GroundWarningKind.Lingering: return lingering;
                case GroundWarningKind.Explosion: return explosion;
                default: return thrown;
            }
        }

        /// <summary>Shadow size (x radius) at a fall height.</summary>
        public float ShadowSize(float height) =>
            Mathf.Lerp(shadowSizeLanded, shadowSizeHigh, Mathf.Clamp01(height / shadowHighAt));
    }
}
