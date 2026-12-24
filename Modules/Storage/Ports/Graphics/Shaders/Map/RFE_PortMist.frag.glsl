#version 450
#include "RFE_PortMist.glsl"
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(location=0) in vec2 uv;
layout(location=1) flat in float strength;
layout(location=0) out vec4 outColor;

void main() {
    outColor = texture(_MainTex,uv);
    outColor.a *= strength;
}
