#ifndef GARLIC_CHARACTER_SPRITE_EFFECTS
#define GARLIC_CHARACTER_SPRITE_EFFECTS

// Character sprite effects, set per renderer by SpriteEffects (C#). All default to "off".
//   colour scheme  hue / saturation / brightness, before lighting
//   status tint    burn, chill..., before lighting
//   flash          hit flash, after lighting (pure white even in the dark)
//   outline        sprite's own edge pixels recoloured, after lighting (always readable; works on tight-sliced sheets)

// Same layout in every pass: SRP batcher needs it.
CBUFFER_START(UnityPerMaterial)
    half4 _Color;
    half _HueShift;          // degrees
    half _Saturation;        // 1 = unchanged
    half _Brightness;        // 1 = unchanged
    half4 _StatusColor;
    half _StatusAmount;      // 0..1
    half4 _FlashColor;
    half _FlashAmount;       // 0..1
    half4 _OutlineColor;
    half _OutlineAmount;     // 0..1
    float4 _SpriteUVRect;    // xMin, yMin, xMax, yMax of the current frame
    float4 _SpriteTexelSize; // 1/width, 1/height; set by SpriteEffects (_MainTex_TexelSize breaks 2D batching)
CBUFFER_END

half3 RgbToHsv(half3 c)
{
    half4 k = half4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
    half4 p = c.g < c.b ? half4(c.bg, k.wz) : half4(c.gb, k.xy);
    half4 q = c.r < p.x ? half4(p.xyw, c.r) : half4(c.r, p.yzx);
    half d = q.x - min(q.w, q.y);
    half e = 1.0e-4;
    return half3(abs(q.z + (q.w - q.y) / (6.0 * d + e)), d / (q.x + e), q.x);
}

half3 HsvToRgb(half3 c)
{
    half3 p = abs(frac(c.xxx + half3(1.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0);
    return c.z * lerp(half3(1, 1, 1), saturate(p - 1.0), c.y);
}

half3 ApplyColorScheme(half3 rgb)
{
    half3 hsv = RgbToHsv(rgb);
    hsv.x = frac(hsv.x + _HueShift / 360.0);
    hsv.y = saturate(hsv.y * _Saturation);
    hsv.z = hsv.z * _Brightness;
    return HsvToRgb(hsv);
}

// Keeps the shading, swaps the colour: a burnt / frozen look.
half3 ApplyStatus(half3 rgb)
{
    half shade = dot(rgb, half3(0.299, 0.587, 0.114));
    return lerp(rgb, _StatusColor.rgb * (0.35 + 0.65 * shade), saturate(_StatusAmount));
}

half3 ApplyFlash(half3 rgb)
{
    return lerp(rgb, _FlashColor.rgb, saturate(_FlashAmount));
}

// Alpha of a texel, or 0 outside the current frame (sheets: no bleed from the next frame).
half FrameAlpha(TEXTURE2D_PARAM(tex, samp), float2 uv)
{
    bool inside = uv.x >= _SpriteUVRect.x && uv.y >= _SpriteUVRect.y && uv.x <= _SpriteUVRect.z && uv.y <= _SpriteUVRect.w;
    return inside ? SAMPLE_TEXTURE2D(tex, samp, uv).a : 0;
}

// 1 on a solid texel at the sprite's edge (empty or out-of-frame neighbour), else 0.
// Inside the art on purpose: sheets sliced tight to the art leave no room around it.
half OutlineAt(TEXTURE2D_PARAM(tex, samp), float2 uv, half alphaHere)
{
    if (_OutlineAmount <= 0 || alphaHere <= 0.5) return 0;
    float2 t = _SpriteTexelSize.xy;
    half around = min(min(FrameAlpha(TEXTURE2D_ARGS(tex, samp), uv + float2(t.x, 0)),
                          FrameAlpha(TEXTURE2D_ARGS(tex, samp), uv - float2(t.x, 0))),
                      min(FrameAlpha(TEXTURE2D_ARGS(tex, samp), uv + float2(0, t.y)),
                          FrameAlpha(TEXTURE2D_ARGS(tex, samp), uv - float2(0, t.y))));
    return around <= 0.5 ? 1 : 0;
}

half4 ApplyOutline(half4 color, half outline)
{
    half amount = outline * _OutlineColor.a * saturate(_OutlineAmount);
    return half4(lerp(color.rgb, _OutlineColor.rgb, amount), color.a);
}

#endif
