#version 450

#include "PRF_FieldCaseLighting.glsl"

layout(location = 0) in vec4 vColor;
layout(location = 1) in vec2 vUv;
layout(location = 0) out vec4 outColor;

layout(set = 2, binding = 0) uniform MaterialUniforms
{
    vec4 _MainTex_ST;  // @default = vec4(0.0, 0.0, 1.0, 1.0)
    vec4 _EmptyBand;   // @color @default = vec4(0.92, 0.17, 0.12, 1.0)
    vec4 _LowBand;     // @color @default = vec4(0.98, 0.79, 0.18, 1.0)
    vec4 _NormalBand;  // @color @default = vec4(0.54, 0.84, 0.14, 1.0)
    vec4 _NearFullBand; // @color @default = vec4(0.2078431, 0.8901961, 0.3254902, 1.0)
    vec4 _Thresholds;  // @default = vec4(0.1, 0.4, 0.98, 0.0)
    float _FillUpward; // @default = 0.0
    float _Charge;     // @default = 0.0
    float _PulseSeed;  // @default = 0.0
    float _PRF_BatteryGlowTime;
} meter;

layout(set = 2, binding = 1) uniform sampler2D _MainTex;

void main()
{
    vec2 uv = vUv * meter._MainTex_ST.zw + meter._MainTex_ST.xy;
    vec2 uvDx = dFdx(uv);
    vec2 uvDy = dFdy(uv);
    float level = clamp(meter._Charge, 0.0, 1.0);
    float fillPosition = meter._FillUpward > 0.5 ? 1.0 - uv.y : uv.x;
    float edgeDistance = level - fillPosition;
    float edgeWidth = max(fwidth(edgeDistance), 0.00001);
    float fillCoverage = level >= 1.0 ? 1.0 : clamp(0.5 + edgeDistance / edgeWidth, 0.0, 1.0);
    if (fillCoverage <= 0.0 || level <= 0.0)
        discard;

    // Sample the mask across the screen pixel so narrow dividers survive minification.
    vec2 pixelX = 0.25 * uvDx;
    vec2 pixelY = 0.25 * uvDy;
    float maskCoverage = 0.25 * (
        textureGrad(_MainTex, uv - pixelX - pixelY, uvDx, uvDy).a +
        textureGrad(_MainTex, uv + pixelX - pixelY, uvDx, uvDy).a +
        textureGrad(_MainTex, uv - pixelX + pixelY, uvDx, uvDy).a +
        textureGrad(_MainTex, uv + pixelX + pixelY, uvDx, uvDy).a);
    if (maskCoverage <= 0.0)
        discard;

    vec4 color = prfBatteryBand(level, meter._Thresholds.xyz,
        meter._EmptyBand, meter._LowBand, meter._NormalBand, meter._NearFullBand);
    if (level >= 1.0)
    {
        float pulse = prfBatteryPulse(meter._PRF_BatteryGlowTime, meter._PulseSeed);
        color.rgb *= 1.0 + 0.08 * pulse;
    }

    outColor = color * vColor;
    outColor.a *= maskCoverage * fillCoverage;
}
