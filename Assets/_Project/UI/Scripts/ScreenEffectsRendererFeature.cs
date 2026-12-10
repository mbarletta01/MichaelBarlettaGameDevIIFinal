using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace GarlicGame.Systems
{
    /// <summary>
    /// Runs the Screen Effects shader (low-health edge, bullet-time focus) over the game picture (Renderer2D).
    /// Before post-processing: on the 640x360 picture, before the upscale, so it's as chunky as the art.
    /// Skipped when nothing is showing (ScreenEffects) and for non-game cameras. CRT still runs after, on top.
    /// </summary>
    public class ScreenEffectsRendererFeature : ScriptableRendererFeature
    {
        [SerializeField] private Material material;
        [SerializeField] private ScreenEffectsSettings settings;

        private ScreenEffectsPass pass;

        public override void Create() =>
            pass = new ScreenEffectsPass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (material == null || settings == null || !ScreenEffects.AnyActive) return;
            if (renderingData.cameraData.cameraType != CameraType.Game) return;
            pass.Material = material;
            pass.Settings = settings;
            renderer.EnqueuePass(pass);
        }

        private class ScreenEffectsPass : ScriptableRenderPass
        {
            public Material Material;
            public ScreenEffectsSettings Settings;

            // Globals, not material: setting them on the .mat would rewrite the file every frame.
            private static readonly int LowHealthId = Shader.PropertyToID("_SfxLowHealth");
            private static readonly int VignetteColorId = Shader.PropertyToID("_SfxVignetteColor");
            private static readonly int VignetteShapeId = Shader.PropertyToID("_SfxVignetteShape");
            private static readonly int FocusId = Shader.PropertyToID("_SfxFocus");
            private static readonly int FocusLookId = Shader.PropertyToID("_SfxFocusLook");
            private static readonly int FocusTintId = Shader.PropertyToID("_SfxFocusTint");
            private static readonly int FocusCountId = Shader.PropertyToID("_SfxFocusCount");
            private static readonly int FocusPointsId = Shader.PropertyToID("_SfxFocusPoints");
            private static readonly int AspectId = Shader.PropertyToID("_SfxAspect");

            private readonly Vector4[] points = new Vector4[ScreenEffects.MaxFocusPoints];

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                TextureHandle picture = resources.cameraColor;
                if (!picture.IsValid()) return;
                SetGlobals(frameData.Get<UniversalCameraData>().camera);

                // Copy, then draw the copy back through the shader.
                TextureDesc desc = renderGraph.GetTextureDesc(picture);
                desc.name = "ScreenEffectsCopy";
                desc.clearBuffer = false;
                TextureHandle copy = renderGraph.CreateTexture(desc);
                renderGraph.AddBlitPass(picture, copy, Vector2.one, Vector2.zero, passName: "Screen effects: copy");
                renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(copy, picture, Material, 0),
                    "Screen effects: low health + focus");
            }

            private void SetGlobals(Camera camera)
            {
                Shader.SetGlobalFloat(AspectId, camera.aspect);
                Shader.SetGlobalFloat(LowHealthId, ScreenEffects.LowHealth);
                Shader.SetGlobalColor(VignetteColorId, Settings.VignetteColor);
                Shader.SetGlobalVector(VignetteShapeId, new Vector4(Settings.VignetteSize, Settings.VignetteSoftness, 0f, 0f));

                // Circles: world -> screen (0..1); radius in screen heights.
                float screenHeight = camera.orthographic ? camera.orthographicSize * 2f : 1f;
                IReadOnlyList<ScreenEffects.FocusPoint> focus = ScreenEffects.FocusPoints;
                for (int i = 0; i < focus.Count; i++)
                {
                    Vector3 v = camera.WorldToViewportPoint(focus[i].World);
                    points[i] = new Vector4(v.x, v.y, focus[i].Radius / screenHeight, 0f);
                }
                Shader.SetGlobalFloat(FocusId, ScreenEffects.Focus);
                Shader.SetGlobalFloat(FocusCountId, focus.Count);
                Shader.SetGlobalVectorArray(FocusPointsId, points);
                Shader.SetGlobalVector(FocusLookId, new Vector4(Settings.FocusDim, Settings.FocusDesaturate,
                    Settings.FocusSoftness / screenHeight, 0f));
                Shader.SetGlobalColor(FocusTintId, Settings.FocusTint);
            }
        }
    }
}
