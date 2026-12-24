#version 450
layout(std430,set=2,binding=2) readonly buffer _Transit { vec4 info[]; };
layout(set=2,binding=0) uniform MaterialUniforms { vec4 _RFETransitTick; } clockData;
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(location=0) in vec2 uv;
layout(location=1) flat in vec4 tint;
layout(location=0) out vec4 outColor;

void main() {
    vec4 pixel = texture(_MainTex,uv)*tint;
    if (pixel.a < .04) discard;
    outColor = pixel;
}
