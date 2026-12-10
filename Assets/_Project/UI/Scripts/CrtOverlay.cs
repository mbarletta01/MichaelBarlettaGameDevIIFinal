using GarlicGame.Data;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Drives the CRT filter: hands the shader strength, CrtSettings and on-screen pixel rows (scanlines track zoom).
    /// Drawing: CrtRendererFeature + CRT shader. Self-creating. (Name from the overlay it replaced.)
    /// </summary>
    public class CrtOverlay : MonoBehaviour
    {
        private const int FallbackRows = 360; // game pixel rows if there's no pixel-perfect camera

        private static readonly int Strength = Shader.PropertyToID("_CrtStrength");
        private static readonly int Curvature = Shader.PropertyToID("_CrtCurvature");
        private static readonly int Scanlines = Shader.PropertyToID("_CrtScanlines");
        private static readonly int Mask = Shader.PropertyToID("_CrtMask");
        private static readonly int Glow = Shader.PropertyToID("_CrtGlow");
        private static readonly int Vignette = Shader.PropertyToID("_CrtVignette");
        private static readonly int Chroma = Shader.PropertyToID("_CrtChroma");
        private static readonly int Rows = Shader.PropertyToID("_CrtRows");

        private static CrtOverlay instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (instance != null) return;
            var go = new GameObject("CrtFilter");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<CrtOverlay>();
        }

        private void LateUpdate()
        {
            CrtSettings look = CrtSettings.Current;
            Shader.SetGlobalFloat(Strength, PlayerOptions.CrtFilter ? PlayerOptions.CrtStrength : 0f);
            Shader.SetGlobalFloat(Curvature, look.Curvature);
            Shader.SetGlobalFloat(Scanlines, look.Scanlines);
            Shader.SetGlobalFloat(Mask, look.Mask);
            Shader.SetGlobalFloat(Glow, look.Glow);
            Shader.SetGlobalFloat(Vignette, look.Vignette);
            Shader.SetGlobalFloat(Chroma, look.ColorFringe);
            Shader.SetGlobalFloat(Rows, GameRows());
        }

        /// <summary>Game pixel rows on screen now, zoom included.</summary>
        private static int GameRows()
        {
            Camera cam = Camera.main;
            PixelPerfectCamera ppc = cam != null ? cam.GetComponent<PixelPerfectCamera>() : null;
            return ppc != null && ppc.refResolutionY > 0 ? ppc.refResolutionY : FallbackRows;
        }
    }
}
