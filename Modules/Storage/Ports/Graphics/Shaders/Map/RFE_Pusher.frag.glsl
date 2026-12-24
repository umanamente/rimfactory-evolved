#version 450
#include "RFE_Pusher.glsl"
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(set=2,binding=2) uniform sampler2D _Rod;
layout(set=2,binding=3) uniform sampler2D _Tray;
layout(set=2,binding=4) uniform sampler2D _Arrow;
layout(location=0) in vec2 uv;
layout(location=1) flat in int part;
layout(location=0) out vec4 outColor;

void main() {
    if (part == 1) outColor = texture(_Arrow,uv);
    else if (part == 2) outColor = texture(_Tray,uv);
    else if (part == 3) outColor = texture(_Rod,uv);
    else outColor = texture(_MainTex,uv);
    if (outColor.a < .5) discard;
}
