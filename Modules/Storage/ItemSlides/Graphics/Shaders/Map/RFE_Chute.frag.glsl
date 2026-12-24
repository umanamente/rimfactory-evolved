#version 450
#include "RFE_Chute.glsl"
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(set=2,binding=2) uniform sampler2D _ChuteItem;
layout(location=0) in vec2 uv;
layout(location=1) flat in int part;
layout(location=0) out vec4 outColor;

void main() {
    if (part==3) outColor = texture(_ChuteItem,uv)*u._ChuteTint;
    else if (part==1) outColor = abs(uv.x-.5)<.24 ? vec4(.74,.77,.73,1.) : vec4(.08,.11,.12,1.);
    else outColor = texture(_MainTex,uv);
    if (outColor.a < .04) discard;
}
