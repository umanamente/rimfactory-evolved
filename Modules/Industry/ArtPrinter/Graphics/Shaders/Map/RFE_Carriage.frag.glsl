#version 450
#include "RFE_Carriage.glsl"
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(set=2,binding=2) uniform sampler2D _Off;
layout(set=2,binding=3) uniform sampler2D _Soft;
layout(set=2,binding=4) uniform sampler2D _Rail;
layout(set=2,binding=5) uniform sampler2D _RailSoft;
layout(set=2,binding=6) uniform sampler2D _Glass;
layout(set=2,binding=7) uniform sampler2D _Glow;
layout(location=0) in vec2 uv;
layout(location=1) flat in int part;
layout(location=0) out vec4 outColor;

void main() {
    switch (part) {
        case 0: outColor = texture(_Rail,uv); break;
        case 1: outColor = texture(_RailSoft,uv); break;
        case 2: outColor = texture(_Off,uv); break;
        case 3: outColor = texture(_Soft,uv); break;
        case 4: outColor = texture(_MainTex,uv); break;
        case 5: outColor = texture(_Glass,uv); break;
        default: outColor = texture(_Glow,uv); break;
    }
    if (outColor.a < .004) discard;
    if (part == 5) outColor.a *= 1.-printer._Motion.w;
}
