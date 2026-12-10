// Ground warning disc, pixel-crisp. Drawn on a 1x1 sprite scaled to the warning's size.
//   ring    = the danger edge (solid)
//   base    = faint checker inside: "this whole area"
//   fill    = disc growing from the middle; meets the ring at impact (_Fill 0..1)
//   flash   = blend to white (blink before impact, landing flash)
//   ringFlash = edge ring only toward white (shimmer while hitstop freezes the countdown)
//   shadow  = _Shadow 1: soft dark disc instead (under falling things)
// Values come per renderer from GroundWarningsView (MaterialPropertyBlock).
Shader "GarlicGame/GroundWarning"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Color", Color) = (1, 0.2, 0.2, 1)
        _Fill ("Fill (0..1)", Range(0, 1)) = 0
        _RadiusPx ("Radius (pixels)", Float) = 32
        _RingPx ("Ring width (pixels)", Float) = 2
        _BaseAlpha ("Base alpha", Range(0, 1)) = 0.25
        _FillAlpha ("Fill alpha", Range(0, 1)) = 0.5
        _Checker ("Checker base (0/1)", Float) = 1
        _Flash ("Flash to white (0..1)", Range(0, 1)) = 0
        _RingFlash ("Edge ring to white (0..1)", Range(0, 1)) = 0
        _Shadow ("Shadow mode (0/1)", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                float _Fill, _RadiusPx, _RingPx, _BaseAlpha, _FillAlpha, _Checker, _Flash, _RingFlash, _Shadow;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // Snap to the art's pixel grid: px = pixel cell from the centre.
                float radiusPx = max(_RadiusPx, 1.0);
                float2 px = floor((i.uv - 0.5) * 2.0 * radiusPx);
                float d = length(px + 0.5) / radiusPx; // 0 centre, 1 edge
                if (d > 1.0) discard;

                half4 tint = _Color * i.color;

                if (_Shadow > 0.5)
                {
                    // Darker in the middle, stepped (no smooth gradient on pixel art).
                    half a = d < 0.6 ? 1.0 : d < 0.85 ? 0.6 : 0.3;
                    return half4(tint.rgb, tint.a * a);
                }

                float ring = _RingPx / radiusPx;
                half alpha;
                bool edge = d > 1.0 - ring;
                if (edge) alpha = 1.0;                                   // edge
                else if (d <= _Fill && d > _Fill - ring) alpha = 0.9;    // leading edge of the fill
                else if (d <= _Fill) alpha = _FillAlpha;                 // filled part
                else
                {
                    bool on = _Checker < 0.5 || fmod(abs(px.x + px.y), 2.0) < 1.0;
                    alpha = on ? _BaseAlpha : 0.0;
                }

                half3 rgb = lerp(tint.rgb, half3(1, 1, 1), edge ? max(_Flash, _RingFlash) : _Flash);
                return half4(rgb, alpha * tint.a);
            }
            ENDHLSL
        }
    }
}
