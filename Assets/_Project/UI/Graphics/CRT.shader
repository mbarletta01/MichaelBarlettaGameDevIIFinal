// The CRT look (Options > Video > CRT filter). Run by CrtRendererFeature over the finished, full-resolution frame.
// Every setting is a global value set each frame by CrtFilter from the player's options and the CrtSettings asset,
// so nothing here needs editing to tune it.
Shader "GarlicGame/CRT"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            Name "CRT"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _CrtStrength;   // 0 = off, 1 = full
            float _CrtCurvature;  // how much the glass bulges
            float _CrtScanlines;  // how dark the gaps between rows get
            float _CrtMask;       // red / green / blue aperture grille
            float _CrtGlow;       // bright pixels bleed light
            float _CrtVignette;   // darker corners
            float _CrtChroma;     // colour fringing, in screen pixels
            float _CrtRows;       // rows of game pixels on screen (scanlines line up with them)
            float4 _CrtGameRect;  // where the game picture sits on screen (xy = corner, zw = size, 0..1), set by
                                  // CrtRendererFeature: smaller than the screen when the window's shape isn't 16:9

            // Point sampling keeps the pixel art's edges sharp; the glow uses smooth sampling on purpose.
            float3 Sample(float2 uv) { return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv).rgb; }
            float3 SampleSoft(float2 uv) { return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb; }

            float4 Frag(Varyings input) : SV_Target
            {
                // From the whole screen to the game's own rectangle, so the picture keeps its shape (black bars
                // outside it, like Unity's own upscale). The rectangle is centred, so flipping doesn't move it.
                float2 uv = (input.texcoord - _CrtGameRect.xy) / _CrtGameRect.zw;
                float outsideGame = any(uv < 0.0) || any(uv > 1.0) ? 1.0 : 0.0;
                float3 original = lerp(Sample(uv), float3(0, 0, 0), outsideGame);
                if (_CrtStrength <= 0.0) return float4(original, 1.0);
                float gameAspect = (_CrtGameRect.z * _ScreenParams.x) / (_CrtGameRect.w * _ScreenParams.y);

                // Bulging glass: push the picture outward more toward the corners (barrel distortion).
                float2 centered = uv * 2.0 - 1.0;
                float2 bent = centered * (1.0 + _CrtCurvature * dot(centered, centered) * 0.25);
                float2 tubeUV = bent * 0.5 + 0.5;
                float outside = any(tubeUV < 0.0) || any(tubeUV > 1.0) ? 1.0 : 0.0;

                // Colour fringing: red and blue pulled a hair apart sideways.
                float fringe = _CrtChroma / (_ScreenParams.x * _CrtGameRect.z);
                float3 color = float3(Sample(tubeUV + float2(fringe, 0)).r, Sample(tubeUV).g, Sample(tubeUV - float2(fringe, 0)).b);

                // Glow: a soft blur of the picture added on top, so bright things bleed.
                float2 spread = 1.5 / _CrtRows * float2(1.0 / gameAspect, 1.0); // about one game pixel
                float3 blur = (SampleSoft(tubeUV + spread) + SampleSoft(tubeUV - spread) +
                               SampleSoft(tubeUV + float2(spread.x, -spread.y)) + SampleSoft(tubeUV + float2(-spread.x, spread.y))) * 0.25;
                color += blur * blur * _CrtGlow;

                // Scanlines: dark between rows of game pixels, bright through the middle of each row.
                float row = frac(tubeUV.y * _CrtRows);
                float scan = lerp(1.0 - _CrtScanlines, 1.0, sin(row * PI));
                color *= scan * (1.0 + _CrtScanlines * 0.35); // win back the brightness the lines took

                // Aperture grille: each screen column leans red, green or blue.
                int column = (int)fmod(input.positionCS.x, 3.0);
                float3 grille = column == 0 ? float3(1.0, 0.75, 0.75) : column == 1 ? float3(0.75, 1.0, 0.75) : float3(0.75, 0.75, 1.0);
                color *= lerp(float3(1, 1, 1), grille, _CrtMask);

                // Vignette: the tube's edges are darker.
                color *= saturate(1.0 - dot(centered, centered) * _CrtVignette * 0.35);

                color = lerp(color, float3(0, 0, 0), outside); // outside the bulging glass: the TV's black bezel
                return float4(lerp(original, color, _CrtStrength), 1.0);
            }
            ENDHLSL
        }
    }
}
