#version 450
#include "RFE_PortCargo.glsl"
layout(set=2,binding=1) uniform sampler2D _PortTexture;
layout(location=0) in vec2 uv;
layout(location=1) flat in vec4 tint;
layout(location=2) flat in float cutoff;
layout(location=0) out vec4 outColor;

void main() {
    vec4 pixel = texture(_PortTexture,uv)*tint;
    if (pixel.a < cutoff) discard;
    outColor = pixel;
}
