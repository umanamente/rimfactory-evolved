#version 450

#include "PRF_FieldCaseLighting.glsl"

layout(location = 0) in vec4 vColor;
layout(location = 1) in vec2 vUv;
layout(location = 0) out vec4 outColor;

layout(set = 2, binding = 0) uniform MaterialUniforms
{
    vec4 _NearFullBand; // @color @default = vec4(0.2078431, 0.8901961, 0.3254902, 1.0)
    vec4 _GlowGeometry; // @default = vec4(1.0, 1.0, 0.30, 0.0)
    vec4 _DisplayRect;  // @default = vec4(0.0, 0.3, 0.34, 0.11)
    float _PulseSeed;   // @default = 0.0
    float _PRF_BatteryGlowTime;
} glow;

float roundedBoxDistance(vec2 position, vec2 halfSize, float radius)
{
    vec2 edge = abs(position) - halfSize + radius;
    return length(max(edge, vec2(0.0))) + min(max(edge.x, edge.y), 0.0) - radius;
}

void main()
{
    vec2 artUv = vec2(vUv.x, 1.0 - vUv.y);
    vec2 position = (artUv - 0.5) * (glow._GlowGeometry.xy + 2.0 * glow._GlowGeometry.z);

    float housing = roundedBoxDistance(position, 0.5 * glow._GlowGeometry.xy - 0.031, 0.068);
    float halo = smoothstep(-0.054, -0.010, housing)
        * (1.0 - smoothstep(-0.010, glow._GlowGeometry.z, housing));

    float display = roundedBoxDistance(position - glow._DisplayRect.xy, glow._DisplayRect.zw, 0.023);
    float displayCoverage = 1.0 - smoothstep(-0.011, 0.0, display);
    if (halo + displayCoverage <= 0.0)
        discard;

    float pulse = prfBatteryPulse(glow._PRF_BatteryGlowTime, glow._PulseSeed);

    // Keep the center of the glass dark enough for the readout.
    float rim = smoothstep(-0.063, -0.014, display);
    float displayStrength = displayCoverage * (0.01 + pulse * mix(0.02, 0.065, rim));
    float emission = halo * (0.025 + 0.055 * pulse) + displayStrength;
    outColor = vec4(emission * glow._NearFullBand.rgb * vColor.rgb, glow._NearFullBand.a * vColor.a);
}
