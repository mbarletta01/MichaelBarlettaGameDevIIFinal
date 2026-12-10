using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>How the picture fills a window that isn't an exact multiple of the reference.</summary>
    public enum WindowFit
    {
        /// <summary>No bars: shows more world instead. Sharp pixels, but view size varies with the window.</summary>
        FillWindow,
        /// <summary>Exact reference view at a whole-number zoom, black bars around.</summary>
        BlackBars,
        /// <summary>
        /// Default. Same view at any size: whole-number upscale, then light smoothing (Retro AA).
        /// Bars only when the aspect differs.
        /// </summary>
        FixedView = 2, // was "Stretch": same value, so existing assets keep working
    }

    /// <summary>How pixel art stays steady (Pixel Perfect Camera Grid Snapping).</summary>
    public enum PixelSnapMode
    {
        /// <summary>No snapping: smoothest, may shimmer.</summary>
        None,
        /// <summary>Snap sprites to pixels: no shimmer, visible pixel steps.</summary>
        SnapSpritesToPixels,
        /// <summary>Render at reference resolution, then upscale. Steadiest.</summary>
        UpscaleRenderTexture,
    }

    /// <summary>Follow-camera feel, applied by GameCamera. Edit this asset, not the Cinemachine fields (overwritten).</summary>
    [CreateAssetMenu(fileName = "CameraConfig", menuName = "GarlicGame/Camera Config")]
    public class CameraConfig : ScriptableObject
    {
        [Header("Zoom")]
        [Tooltip("World on screen in pixels before upscaling; tiles = this / 32. 640x360 = 20 x 11.25 (default), 960x540 = see more, 480x270 = see less.")]
        [SerializeField] private Vector2Int referenceResolution = new Vector2Int(640, 360);

        [Tooltip("Non-multiple window sizes. Fixed View (recommended): same view, smoothly scaled. Fill Window: sharp, more world. Black Bars: exact view, bars.")]
        [SerializeField] private WindowFit windowFit = WindowFit.FixedView;

        [Header("Follow")]
        [Tooltip("Catch-up time per axis (~s). 0 = locked; higher = floatier.")]
        [SerializeField] private Vector2 followDamping = new Vector2(0.3f, 0.3f);

        [Tooltip("Free-move area around center (fraction of screen) before the camera moves. 0 = always follows.")]
        [SerializeField] private Vector2 deadZone = new Vector2(0.1f, 0.1f);

        [Header("Lookahead")]
        [Tooltip("Lead toward travel direction (s ahead). 0 = off (centered).")]
        [SerializeField, Min(0f)] private float lookaheadTime = 0f;

        [Tooltip("Lookahead smoothing. Higher = smoother, slower.")]
        [SerializeField, Range(0f, 30f)] private float lookaheadSmoothing = 10f;

        [Header("Pixel Steadiness")]
        [Tooltip("Fix pixel shimmer. Upscale Render Texture = steadiest; None = smoothest.")]
        [SerializeField] private PixelSnapMode pixelSnapping = PixelSnapMode.UpscaleRenderTexture;

        [Header("Room Edges")]
        [Tooltip("Smoothing at room bounds. 0 = hard stop.")]
        [SerializeField, Min(0f)] private float edgeDamping = 0.2f;

        [Tooltip("Slow-down distance before room bounds (tiles). 0 = none.")]
        [SerializeField, Min(0f)] private float edgeSlowingDistance = 0f;

        public Vector2Int ReferenceResolution => referenceResolution;
        public WindowFit Fit => windowFit;
        public Vector2 FollowDamping => followDamping;
        public Vector2 DeadZone => deadZone;
        public PixelSnapMode PixelSnapping => pixelSnapping;
        public float LookaheadTime => lookaheadTime;
        public float LookaheadSmoothing => lookaheadSmoothing;
        public float EdgeDamping => edgeDamping;
        public float EdgeSlowingDistance => edgeSlowingDistance;
    }
}
