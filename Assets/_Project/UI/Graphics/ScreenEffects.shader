// Full-screen gameplay effects, run by ScreenEffectsRendererFeature on the 640x360 picture.
//   focus       dims + greys everything outside a few circles (bullet time)
//   low health  darkens the screen edge
// Every value is a global set each frame from ScreenEffects + ScreenEffectsSettings: nothing here to tune.
Shader "GarlicGame/Screen Effects"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            Name "ScreenEffects"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _SfxAspect;            // screen width / height
            float _SfxLowHealth;         // 0..1
            float4 _SfxVignetteColor;    // a = darkest
            float4 _SfxVignetteShape;    // x = clear middle, y = softness (screen heights)
            float _SfxFocus;             // 0..1
            float4 _SfxFocusLook;        // x = dim, y = desaturate, z = softness (screen heights)
            float4 _SfxFocusTint;
            float _SfxFocusCount;
            float4 _SfxFocusPoints[4];   // xy = screen 0..1, z = radius (screen heights)

            // Distance in screen heights, so circles stay round on wide screens.
            float ScreenDistance(float2 a, float2 b) { return length((a - b) * float2(_SfxAspect, 1.0)); }

            float3 ApplyFocus(float3 color, float2 uv)
            {
                float bright = 0.0;
                for (int i = 0; i < 4; i++)
                {
                    if (i >= (int)_SfxFocusCount) break;
                    float d = ScreenDistance(uv, _SfxFocusPoints[i].xy);
                    bright = max(bright, 1.0 - smoothstep(_SfxFocusPoints[i].z, _SfxFocusPoints[i].z + _SfxFocusLook.z, d));
                }
                float grey = dot(color, float3(0.299, 0.587, 0.114));
                float3 dimmed = lerp(color, grey.xxx, _SfxFocusLook.y) * (1.0 - _SfxFocusLook.x) * _SfxFocusTint.rgb;
                return lerp(color, lerp(dimmed, color, bright), _SfxFocus);
            }

            float3 ApplyLowHealth(float3 color, float2 uv)
            {
                float d = ScreenDistance(uv, float2(0.5, 0.5));
                float edge = smoothstep(_SfxVignetteShape.x, _SfxVignetteShape.x + _SfxVignetteShape.y, d);
                return lerp(color, _SfxVignetteColor.rgb, edge * _SfxVignetteColor.a * _SfxLowHealth);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float3 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv).rgb;
                if (_SfxFocus > 0.0) color = ApplyFocus(color, uv);
                if (_SfxLowHealth > 0.0) color = ApplyLowHealth(color, uv);
                return float4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
