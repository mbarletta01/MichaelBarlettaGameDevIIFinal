using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>
    /// Spinning-top skill looks (SpinningTopView, Ricochet / Pinball / Spin views). Cosmetic only.
    /// Timings that must match gameplay come from the skill configs. Asset: ScriptableObjects/Player/SpinningTopViewConfig.
    /// </summary>
    [CreateAssetMenu(fileName = "SpinningTopViewConfig", menuName = "GarlicGame/Spinning Top View Config")]
    public class SpinningTopViewConfig : ScriptableObject
    {
        [Tooltip("Lines, rings, trails. Empty = default.")]
        [SerializeField] private Material lineMaterial;

        [Header("Wind-up preview (all three skills)")]
        [Tooltip("Before min wind-up (would fizzle).")]
        [SerializeField] private Color windingColor = new Color(1f, 1f, 1f, 0.35f);
        [SerializeField] private Color readyColor = new Color(1f, 0.9f, 0.3f, 0.8f);
        [SerializeField] private Color fullColor = new Color(1f, 0.55f, 0.1f, 1f);
        [Tooltip("Green = press now, every skill.")]
        [SerializeField] private Color pressNowColor = new Color(0.4f, 1f, 0.4f, 1f);

        [Header("Ricochet: rhythm preview (wind-up)")]
        [Tooltip("Preview beat clock: ghost run + hit-number pops, looping. Off = all beat visuals off.")]
        [SerializeField] private bool showRhythmPreview = true;
        [Tooltip("Pause after the last beat (real s).")]
        [SerializeField, Min(0f)] private float rhythmRestTime = 0.4f;
        // Off since the 2026-11 playtest: rings in the preview read as confusing.
        [Tooltip("Closing ring on each target, landing on its beat.")]
        [SerializeField] private bool showPreviewApproachRing = false;
        [Tooltip("Gold flash on each target as its beat passes.")]
        [SerializeField] private bool showPreviewBeatFlash = false;
        [Header("Ricochet: path preview (wind-up)")]
        [Tooltip("Dots flowing along the real path.")]
        [SerializeField] private bool showPathDots = true;
        [SerializeField] private Color pathDotColor = new Color(1f, 0.95f, 0.8f, 1f);
        [Tooltip("Dot size (tiles). 0.0625 = 2 px.")]
        [SerializeField, Min(0.01f)] private float pathDotSize = 0.0625f;
        [Tooltip("Dot spacing (tiles).")]
        [SerializeField, Min(0.05f)] private float pathDotSpacing = 0.4f;
        [Tooltip("Dot drift speed (tiles / real s).")]
        [SerializeField, Min(0f)] private float pathFlowSpeed = 1.2f;
        [Tooltip("Legs drawn strong; later ones fade.")]
        [SerializeField, Min(0)] private int pathStrongLegs = 2;
        [Tooltip("Strong leg opacity.")]
        [SerializeField, Range(0f, 1f)] private float pathStrongAlpha = 0.85f;
        [Tooltip("First faded leg opacity; × Path Fade Per Leg after.")]
        [SerializeField, Range(0f, 1f)] private float pathLaterAlpha = 0.4f;
        [SerializeField, Range(0f, 1f)] private float pathFadePerLeg = 0.6f;
        [Tooltip("Opacity on hold-longer legs.")]
        [SerializeField, Range(0f, 1f)] private float pathPotentialAlpha = 0.15f;
        [Tooltip("Fade at leg ends (tiles).")]
        [SerializeField, Min(0f)] private float pathEndFade = 0.3f;

        [Header("Ricochet: ghost run (wind-up)")]
        [Tooltip("See-through garlic runs the route on the preview beat.")]
        [SerializeField] private bool showGhost = true;
        [SerializeField] private Color ghostColor = new Color(0.85f, 0.95f, 1f, 0.45f);
        [Tooltip("Tail copies.")]
        [SerializeField, Range(0, 8)] private int ghostTailCount = 4;
        [Tooltip("Tail spacing (real s).")]
        [SerializeField, Min(0.005f)] private float ghostTailSpacing = 0.035f;
        [Tooltip("Ghost size vs the garlic.")]
        [SerializeField, Min(0.1f)] private float ghostScale = 0.9f;

        [Tooltip("Preview approach ring opacity.")]
        [SerializeField, Range(0f, 1f)] private float rhythmRingOpacity = 0.8f;
        [Tooltip("Old straight route lines.")]
        [SerializeField] private bool showRouteLines = false;
        [Tooltip("First-target arrow length / width (tiles).")]
        [SerializeField, Min(0f)] private float firstArrowLength = 1.2f;
        [SerializeField, Min(0.01f)] private float firstArrowWidth = 0.06f;

        [Header("Spinning ring (all three skills)")]
        [SerializeField] private Color spinColor = new Color(1f, 0.9f, 0.6f, 0.9f);
        [Tooltip("Turn speed (deg/s) at full spin.")]
        [SerializeField] private float spinVisualSpeed = 900f;
        [Tooltip("Radius (body heights).")]
        [SerializeField, Min(0.05f)] private float spinRingRadius = 0.55f;
        [SerializeField, Range(30f, 360f)] private float spinRingArc = 270f;
        [SerializeField, Min(0.01f)] private float spinRingWidth = 0.08f;
        [Tooltip("PERFECT / GOOD flash (real s).")]
        [SerializeField, Min(0f)] private float spinFlashDuration = 0.25f;

        [Header("Result text over your head")]
        [Tooltip("Text duration (real s).")]
        [SerializeField, Min(0f)] private float resultTextDuration = 0.45f;
        [SerializeField] private Color perfectColor = new Color(1f, 0.85f, 0.2f, 1f);
        [SerializeField] private Color goodColor = new Color(0.4f, 1f, 0.4f, 1f);
        [SerializeField] private Color earlyColor = new Color(1f, 0.6f, 0.15f, 1f);
        [SerializeField] private Color missColor = new Color(1f, 0.25f, 0.25f, 1f);
        [Tooltip("EARLY / GOOD / MISS size. Plain texts: default.")]
        [SerializeField, Min(0)] private int resultFontSize = 20;
        [SerializeField, Min(0)] private int perfectFontSize = 28;
        [Tooltip("Top-left status line.")]
        [SerializeField] private bool showReadout = true;

        [Header("Ricochet: route preview")]
        [Tooltip("Hold-longer targets.")]
        [SerializeField] private Color potentialColor = new Color(1f, 1f, 1f, 0.15f);
        [SerializeField] private Color noTargetColor = new Color(1f, 0.3f, 0.3f, 0.6f);
        [Tooltip("Gap outline → ring (tiles).")]
        [SerializeField, Min(0f)] private float markerPadding = 0.12f;
        [SerializeField, Min(0.01f)] private float routeWidth = 0.06f;
        [SerializeField, Min(0.01f)] private float potentialWidth = 0.04f;
        [SerializeField, Min(0.01f)] private float markerWidth = 0.05f;
        [Tooltip("Fight preview: targets ringed, in order. 1 = first only.")]
        [SerializeField, Min(1)] private int fightPreviewTargets = 3;
        [Tooltip("First target's ring width (tiles).")]
        [SerializeField, Min(0.01f)] private float firstMarkerWidth = 0.1f;
        [Tooltip("Later targets' ring opacity. 1 = as strong as the first.")]
        [SerializeField, Range(0f, 1f)] private float laterMarkerOpacity = 0.5f;
        [Tooltip("Still order numbers over targets: fights from 2, puzzles from 1.")]
        [SerializeField] private bool showRouteNumbers = true;
        [Tooltip("Order number size (px at 640x360).")]
        [SerializeField, Min(4)] private int routeNumberFontSize = 10;
        [Tooltip("Straight numbered lines target to target, puzzle chains only.")]
        [SerializeField] private bool puzzleRouteLines = true;

        [Header("Ricochet: hit numbers (wind-up preview)")]
        [Tooltip("Targets pop 1, 2, 3… on their preview beat.")]
        [SerializeField] private bool showHitNumbers = true;
        [Tooltip("Hit 1 size (px at 640x360).")]
        [SerializeField, Min(4)] private int hitNumberFontSize = 14;
        [Tooltip("Growth per hit, up to max.")]
        [SerializeField, Min(0f)] private float hitNumberGrowPerHit = 1.5f;
        [SerializeField, Min(4)] private int hitNumberMaxFontSize = 24;
        [Tooltip("Height above target (tiles).")]
        [SerializeField] private float hitNumberHeight = 0.9f;
        [Tooltip("Rise (tiles/s) and life (real s).")]
        [SerializeField, Min(0f)] private float hitNumberRise = 1.4f;
        [SerializeField, Min(0.05f)] private float hitNumberLifetime = 0.7f;
        [Tooltip("Pop scale, settles over Pop Time (real s).")]
        [SerializeField, Min(1f)] private float hitNumberPopScale = 1.6f;
        [SerializeField, Min(0.01f)] private float hitNumberPopTime = 0.1f;
        [SerializeField] private Color hitNumberColor = Color.white;

        [Header("Ricochet: rings (the metronome)")]
        [Tooltip("Closing ring, lands on the beat.")]
        [SerializeField] private Color approachColor = new Color(1f, 1f, 1f, 0.45f);
        [Tooltip("Ring while locked out.")]
        [SerializeField] private Color lockedColor = new Color(0.55f, 0.55f, 0.55f, 0.7f);
        [Tooltip("Ring start size over the target (tiles).")]
        [SerializeField, Min(0f)] private float ringStartSize = 1.5f;
        [Tooltip("Fixed landing ring opacity (PERFECT colour).")]
        [SerializeField, Range(0f, 1f)] private float targetRingOpacity = 0.55f;
        [Tooltip("Beat flash growth (tiles).")]
        [SerializeField, Min(0f)] private float beatPulseGrow = 0.3f;
        [Tooltip("Beat flash (real s).")]
        [SerializeField, Min(0.01f)] private float beatPulseTime = 0.18f;
        [Tooltip("Press burst duration (real s) / size (tiles).")]
        [SerializeField, Min(0.01f)] private float burstDuration = 0.25f;
        [SerializeField, Min(0f)] private float burstSize = 1.2f;
        [Tooltip("Combo counter pop (font points).")]
        [SerializeField, Min(0)] private int comboPopExtraSize = 6;
        [SerializeField, Min(0.01f)] private float approachWidth = 0.05f;
        [SerializeField, Min(0.01f)] private float targetRingWidth = 0.07f;
        [SerializeField, Min(0.01f)] private float burstWidth = 0.08f;

        [Header("Ricochet: combo trail")]
        [SerializeField] private Color trailCool = new Color(1f, 1f, 1f, 0.45f);
        [SerializeField] private Color trailHot = new Color(1f, 0.35f, 0.1f, 0.9f);
        [Tooltip("Hits to fully hot (and 2x wide).")]
        [SerializeField, Min(1)] private int trailHotAtHits = 5;
        [Tooltip("Start width (tiles).")]
        [SerializeField, Min(0f)] private float trailWidth = 0.2f;
        [Tooltip("Trail length (s).")]
        [SerializeField, Min(0.01f)] private float trailTime = 0.3f;

        [Header("Ricochet: timing meter (debug)")]
        [Tooltip("Bottom strip: beat, windows to scale, press ticks, average offset.")]
        [SerializeField] private bool showTimingMeter = true;
        [SerializeField, Min(50f)] private float meterWidth = 360f;
        [Tooltip("Stays up after a chain (s).")]
        [SerializeField, Min(0f)] private float meterLinger = 2.5f;

        [Header("Pinball")]
        [Tooltip("Ring on the next bounce spot.")]
        [SerializeField] private Color bounceMarkerColor = new Color(1f, 1f, 1f, 0.5f);
        [Tooltip("Next bounce ruined (early press).")]
        [SerializeField] private Color flipRuinedColor = new Color(1f, 0.3f, 0.3f, 0.7f);
        [SerializeField, Min(0.05f)] private float bounceMarkerRadius = 0.25f;
        [Tooltip("Bank-shot line end opacity.")]
        [SerializeField, Range(0f, 1f)] private float previewEndOpacity = 0.3f;
        [SerializeField, Min(0.01f)] private float previewWidth = 0.06f;

        [Header("Spin")]
        [Tooltip("Arrow length (tiles): no / full wind-up.")]
        [SerializeField] private Vector2 arrowLength = new Vector2(1f, 3f);
        [SerializeField, Min(0.01f)] private float arrowWidth = 0.06f;
        [SerializeField] private Color spinMeterColor = new Color(1f, 0.9f, 0.6f, 0.9f);
        [SerializeField] private Color whipZoneMarkColor = new Color(1f, 1f, 1f, 0.9f);
        [Tooltip("Spin meter size (px).")]
        [SerializeField] private Vector2 spinMeterSize = new Vector2(48f, 6f);

        public Material LineMaterial => lineMaterial;

        public Color WindingColor => windingColor;
        public Color ReadyColor => readyColor;
        public Color FullColor => fullColor;
        public Color PressNowColor => pressNowColor;

        public bool ShowRhythmPreview => showRhythmPreview;
        public bool ShowPathDots => showPathDots;
        public Color PathDotColor => pathDotColor;
        public float PathDotSize => pathDotSize;
        public float PathDotSpacing => pathDotSpacing;
        public float PathFlowSpeed => pathFlowSpeed;
        public int PathStrongLegs => pathStrongLegs;
        public float PathStrongAlpha => pathStrongAlpha;
        public float PathLaterAlpha => pathLaterAlpha;
        public float PathFadePerLeg => pathFadePerLeg;
        public float PathPotentialAlpha => pathPotentialAlpha;
        public float PathEndFade => pathEndFade;
        public bool ShowGhost => showGhost;
        public Color GhostColor => ghostColor;
        public int GhostTailCount => ghostTailCount;
        public float GhostTailSpacing => ghostTailSpacing;
        public float GhostScale => ghostScale;
        public float RhythmRestTime => rhythmRestTime;
        public bool ShowPreviewApproachRing => showPreviewApproachRing;
        public bool ShowPreviewBeatFlash => showPreviewBeatFlash;
        public float RhythmRingOpacity => rhythmRingOpacity;
        public bool ShowRouteLines => showRouteLines;
        public float FirstArrowLength => firstArrowLength;
        public float FirstArrowWidth => firstArrowWidth;

        public Color SpinColor => spinColor;
        public float SpinVisualSpeed => spinVisualSpeed;
        public float SpinRingRadius => spinRingRadius;
        public float SpinRingArc => spinRingArc;
        public float SpinRingWidth => spinRingWidth;
        public float SpinFlashDuration => spinFlashDuration;

        public float ResultTextDuration => resultTextDuration;
        public Color PerfectColor => perfectColor;
        public Color GoodColor => goodColor;
        public Color EarlyColor => earlyColor;
        public Color MissColor => missColor;
        public int ResultFontSize => resultFontSize;
        public int PerfectFontSize => perfectFontSize;
        public bool ShowReadout => showReadout;

        public Color PotentialColor => potentialColor;
        public Color NoTargetColor => noTargetColor;
        public float MarkerPadding => markerPadding;
        public float RouteWidth => routeWidth;
        public float PotentialWidth => potentialWidth;
        public float MarkerWidth => markerWidth;
        public int FightPreviewTargets => fightPreviewTargets;
        public float FirstMarkerWidth => firstMarkerWidth;
        public float LaterMarkerOpacity => laterMarkerOpacity;
        public bool ShowRouteNumbers => showRouteNumbers;
        public int RouteNumberFontSize => routeNumberFontSize;
        public bool PuzzleRouteLines => puzzleRouteLines;

        public bool ShowHitNumbers => showHitNumbers;
        public int HitNumberFontSize => hitNumberFontSize;
        public float HitNumberGrowPerHit => hitNumberGrowPerHit;
        public int HitNumberMaxFontSize => hitNumberMaxFontSize;
        public float HitNumberHeight => hitNumberHeight;
        public float HitNumberRise => hitNumberRise;
        public float HitNumberLifetime => hitNumberLifetime;
        public float HitNumberPopScale => hitNumberPopScale;
        public float HitNumberPopTime => hitNumberPopTime;
        public Color HitNumberColor => hitNumberColor;

        public Color ApproachColor => approachColor;
        public Color LockedColor => lockedColor;
        public float RingStartSize => ringStartSize;
        public float TargetRingOpacity => targetRingOpacity;
        public float BeatPulseGrow => beatPulseGrow;
        public float BeatPulseTime => beatPulseTime;
        public float BurstDuration => burstDuration;
        public float BurstSize => burstSize;
        public int ComboPopExtraSize => comboPopExtraSize;
        public float ApproachWidth => approachWidth;
        public float TargetRingWidth => targetRingWidth;
        public float BurstWidth => burstWidth;

        public Color TrailCool => trailCool;
        public Color TrailHot => trailHot;
        public int TrailHotAtHits => trailHotAtHits;
        public float TrailWidth => trailWidth;
        public float TrailTime => trailTime;

        public bool ShowTimingMeter => showTimingMeter;
        public float MeterWidth => meterWidth;
        public float MeterLinger => meterLinger;

        public Color BounceMarkerColor => bounceMarkerColor;
        public Color FlipRuinedColor => flipRuinedColor;
        public float BounceMarkerRadius => bounceMarkerRadius;
        public float PreviewEndOpacity => previewEndOpacity;
        public float PreviewWidth => previewWidth;

        public Vector2 ArrowLength => arrowLength;
        public float ArrowWidth => arrowWidth;
        public Color SpinMeterColor => spinMeterColor;
        public Color WhipZoneMarkColor => whipZoneMarkColor;
        public Vector2 SpinMeterSize => spinMeterSize;

        /// <summary>Faint before min wind-up, then yellow → orange with power.</summary>
        public Color ChargeColor(bool minWindUpReached, float charge) =>
            !minWindUpReached ? windingColor
            : charge >= 1f ? fullColor
            : Color.Lerp(readyColor, fullColor, charge);
    }
}
