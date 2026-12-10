using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Runs the CRT shader over the finished frame (Renderer2D).
    /// Custom pass, After Rendering: after the 640x360 upscale, so scanlines stay crisp. IMGUI draws on top.
    /// Skipped when CRT is off and for non-game cameras.
    /// </summary>
    public class CrtRendererFeature : ScriptableRendererFeature
    {
        [SerializeField] private Material material;

        private CrtPass pass;

        public override void Create() => pass = new CrtPass { renderPassEvent = RenderPassEvent.AfterRendering };

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (material == null || !PlayerOptions.CrtFilter) return;
            if (renderingData.cameraData.cameraType != CameraType.Game) return;
            pass.Material = material;
            renderer.EnqueuePass(pass);
        }

        private class CrtPass : ScriptableRenderPass
        {
            public Material Material;

            private static readonly int GameRect = Shader.PropertyToID("_CrtGameRect");

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                // Read the finished game picture and draw it through the shader to the screen, per screen pixel.
                TextureHandle picture = resources.cameraColor;
                TextureHandle screen = resources.backBufferColor;
                if (!picture.IsValid() || !screen.IsValid()) return;
                // Global, not material: setting it on CRT.mat would rewrite the file.
                Shader.SetGlobalVector(GameRect, GameRectOnScreen(frameData.Get<UniversalCameraData>().camera));
                // Metal / DirectX flip textures vs the screen: read flipped.
                bool flip = SystemInfo.graphicsUVStartsAtTop;
                Vector2 scale = flip ? new Vector2(1f, -1f) : Vector2.one;
                Vector2 offset = flip ? new Vector2(0f, 1f) : Vector2.zero;
                renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(picture, screen, scale, offset, Material, 0),
                    "CRT: draw through the tube");
            }

            /// <summary>Pixel Perfect Camera rect (0..1). Non-16:9 has bars; draw inside them, don't stretch.</summary>
            private static Vector4 GameRectOnScreen(Camera camera)
            {
                Rect r = camera.pixelRect;
                float w = Mathf.Max(1, Screen.width), h = Mathf.Max(1, Screen.height);
                if (r.width <= 0f || r.height <= 0f) return new Vector4(0f, 0f, 1f, 1f);
                return new Vector4(r.x / w, r.y / h, r.width / w, r.height / h);
            }
        }
    }
}
