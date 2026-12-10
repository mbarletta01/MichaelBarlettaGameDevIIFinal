using UnityEngine;

namespace GarlicGame.Data
{
    /// <summary>CRT filter at full strength (player option scales it). Resources/CrtSettings; live.</summary>
    [CreateAssetMenu(fileName = "CrtSettings", menuName = "GarlicGame/Video/CRT Settings")]
    public class CrtSettings : ScriptableObject
    {
        [Tooltip("Screen bulge (0 = flat). Past ~0.25 corners curl.")]
        [SerializeField, Range(0f, 0.5f)] private float curvature = 0.12f;
        [Tooltip("Scanline darkness (0 = none, 1 = black).")]
        [SerializeField, Range(0f, 1f)] private float scanlines = 0.45f;
        [Tooltip("RGB aperture-grille pattern (0 = none).")]
        [SerializeField, Range(0f, 1f)] private float mask = 0.25f;
        [Tooltip("Bright pixels bleed light into their neighbours (0 = none).")]
        [SerializeField, Range(0f, 1.5f)] private float glow = 0.35f;
        [Tooltip("How much the corners darken (0 = none).")]
        [SerializeField, Range(0f, 2f)] private float vignette = 0.6f;
        [Tooltip("Colour fringing (screen px, 0 = none).")]
        [SerializeField, Range(0f, 3f)] private float colorFringe = 0.6f;

        public float Curvature => curvature;
        public float Scanlines => scanlines;
        public float Mask => mask;
        public float Glow => glow;
        public float Vignette => vignette;
        public float ColorFringe => colorFringe;

        private static CrtSettings current;
        /// <summary>CRT settings from Resources, or defaults.</summary>
        public static CrtSettings Current
        {
            get
            {
                if (current == null) current = Resources.Load<CrtSettings>("CrtSettings");
                if (current == null) current = CreateInstance<CrtSettings>();
                return current;
            }
        }
    }
}
