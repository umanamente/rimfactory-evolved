#version 450
#include "RFE_StationParts.glsl"
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(set=2,binding=2) uniform sampler2D _Doorway;
layout(set=2,binding=3) uniform sampler2D _LeftDoor;
layout(set=2,binding=4) uniform sampler2D _RightDoor;
layout(set=2,binding=5) uniform sampler2D _Window;
layout(location=0) in vec2 uv;
layout(location=1) flat in int part;
layout(location=0) out vec4 outColor;

void main() {
    if (part == 0) outColor = texture(_Doorway,uv);
    else if (part == -1) outColor = texture(_LeftDoor,uv);
    else if (part == 1) outColor = texture(_RightDoor,uv);
    else if (part == 5) outColor = texture(_Window,uv);
    else outColor = texture(_MainTex,uv);
    if (outColor.a < .5) discard;
}
