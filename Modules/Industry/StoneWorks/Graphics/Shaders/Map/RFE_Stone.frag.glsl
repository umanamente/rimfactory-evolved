#version 450
#include "RFE_Stone.glsl"
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(set=2,binding=2) uniform sampler2D _First;
layout(set=2,binding=3) uniform sampler2D _Core;
layout(set=2,binding=4) uniform sampler2D _Half;
layout(set=2,binding=5) uniform sampler2D _Block;
layout(set=2,binding=6) uniform sampler2D _Left;
layout(set=2,binding=7) uniform sampler2D _Right;
layout(set=2,binding=8) uniform sampler2D _Cap;
layout(set=2,binding=9) uniform sampler2D _Sole;
layout(set=2,binding=10) uniform sampler2D _Blade;
layout(set=2,binding=11) uniform sampler2D _Press;
layout(location=0) in vec2 uv;
layout(location=1) flat in int part;
layout(location=0) out vec4 outColor;

void main() {
    vec4 texel;
    switch (part) {
        case 0: texel = texture(_MainTex,uv); break;
        case 1: texel = texture(_First,uv); break;
        case 2: texel = texture(_Core,uv); break;
        case 3: texel = texture(_Half,uv); break;
        case 4: texel = texture(_Block,uv); break;
        case 5: texel = texture(_Left,uv); break;
        case 6: texel = texture(_Right,uv); break;
        case 7: texel = texture(_Cap,uv); break;
        case 8: texel = texture(_Sole,uv); break;
        case 9: texel = vec4(.12,.13,.13,1.); break;
        case 10: texel = texture(_Blade,uv); break;
        default: texel = texture(_Press,uv); break;
    }
    if (texel.a < .004) discard;
    if (part < 9) texel.rgb = stroke._Tint.rgb*texel.r+stroke._Light.rgb*texel.g+texel.b;
    outColor = texel;
}
