#version 450
#include "RFE_PackLayer.glsl"
layout(location=0) in vec2 at;
layout(location=1) flat in vec4 window;
layout(location=2) flat in vec4 shade;
layout(location=3) flat in vec4 numbers;
layout(location=0) out vec4 outColor;

layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(set=2,binding=2) uniform sampler2D _MaskTex;

// Column of the strip that shows a digit, or its point as digit 10.
float digit(int value, float x) {
    return 4.*u._Strip.w+u._Words.x+u._Words.y+u._Words.z+float(value)*(u._Words.w+u._Strip.w)+x;
}

float inside(vec2 number, float decimals, float x) {
    int value = int(number.x+.5);
    float whole = number.y*u._Words.w;
    if (x < whole) {
        int column = int(x/u._Words.w), power = int(number.y)-1-column+int(decimals);
        for (int i=0; i<power; i++) value /= 10;
        return digit(value%10,x-float(column)*u._Words.w);
    }
    x -= whole;
    return x < u._Strip.z ? digit(10,x) : digit(value%10,x-u._Strip.z);
}

// The strip holds the words, then the digits. The text is put together from them here.
float column(float x) {
    float gap = u._Strip.w;
    if (x < u._Words.x) return gap+x;
    x -= u._Words.x;
    float size = numberWidth(numbers.y,u._Number0.w);
    if (x < size) return inside(numbers.xy,u._Number0.w,x);
    x -= size;
    if (x < u._Words.y) return 2.*gap+u._Words.x+x;
    x -= u._Words.y;
    size = numberWidth(numbers.w,u._Number1.w);
    if (x < size) return inside(numbers.zw,u._Number1.w,x);
    x -= size;
    return x < u._Words.z ? 3.*gap+u._Words.x+u._Words.y+x : -1.;
}

void main() {
    vec2 pixel = max(fwidth(at),vec2(.00001));
    outColor = vec4(u._Tint.rgb,u._Tint.a*shade.x);
    if (u._Frame.z > .5) {
        float x = at.x < 0. ? -1. : column(at.x);
        float size = max(pixel.x,pixel.y);
        if (x < 0. || at.y < 0. || at.y > u._Strip.y) discard;
        // The strip holds the distance to the outline: 14 columns from clear to solid.
        float distance = textureLod(_MainTex,vec2(x,at.y)/u._Strip.xy,clamp(log2(size),0.,2.)).a;
        outColor.a *= clamp((distance-.5)*14./size+.5,0.,1.)*(1.-smoothstep(9.,14.,size));
    } else {
        vec2 uv = (at-.5)*shade.zw+.5;
        vec4 picture = texture(_MainTex,uv), mask = texture(_MaskTex,uv);
        vec2 low = (at-window.xy)/pixel, high = (window.zw-at)/pixel;
        float cover = clamp(min(min(low.x,low.y),min(high.x,high.y))+.5,0.,1.);
        if (max(abs(uv.x-.5),abs(uv.y-.5)) > .5) cover = 0.;
        float soft = clamp(fwidth(mask.r),.01,.06);
        cover *= mask.a*clamp((shade.y*(1.+soft)-mask.r)/soft,0.,1.);
        outColor *= vec4(picture.rgb,picture.a*cover);
    }
    if (outColor.a < .004) discard;
}
