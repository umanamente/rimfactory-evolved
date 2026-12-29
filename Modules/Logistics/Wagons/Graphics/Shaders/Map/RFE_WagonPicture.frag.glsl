#version 450
// Gives a flat picture its sides. The camera of the game looks from the south, so a point of height h is seen
// h*rise further north. Every pixel looks for the highest part of the wagon that covers it.
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(set=2,binding=2) uniform sampler2D _HeightTex;
#include "RFE_WagonPicture.glsl"
layout(location=0) in vec2 spot;          // from the centre of the wagon, in cells
layout(location=1) flat in vec4 axes;     // the width and the length of the picture on the ground
layout(location=2) flat in vec2 slice;    // this section and the number of sections
layout(location=0) out vec4 outColor;

const int steps = 24;
const float outline = .042;

vec2 place(vec2 p) {
    return vec2(dot(p,axes.xy)/dot(axes.xy,axes.xy),dot(p,axes.zw)/dot(axes.zw,axes.zw));
}

vec4 paint(vec2 p, float lod) {
    vec2 l = place(p);
    if (max(abs(l.x),abs(l.y)) > .5) return vec4(0.);
    return textureLod(_MainTex,vec2(l.x+.5,(slice.x+.5-l.y)/slice.y),lod);
}

// Zero outside the wagon.
float height(vec2 p, float lod) {
    if (paint(p,lod).a < .5) return 0.;
    vec2 l = place(p);
    // Always the sharp picture: a blurred step between two heights would look like a slope.
    return max(.05,textureLod(_HeightTex,vec2(l.x+.5,(slice.x+.5-l.y)/slice.y),0.).r);
}

vec4 look(vec2 p, float lod) {
    for (int i = 0; i <= steps; i++) {
        float low = 1.-float(i)/float(steps), high = low+1./float(steps);
        if (height(p-vec2(0.,low*rise),lod) < max(low,.01)) continue;
        for (int j = 0; j < 4; j++) {
            float middle = .5*(low+high);
            if (height(p-vec2(0.,middle*rise),lod) >= middle) low = middle; else high = middle;
        }
        vec2 ground = p-vec2(0.,low*rise);
        vec4 color = paint(ground,lod);
        // On the very edge of a side the height is still on its way up, so look a little behind it too.
        float top = max(height(ground,lod),height(ground+vec2(0.,.018),lod));
        if (top < low+.03) return vec4(color.rgb,1.);
        // A side takes its paint from behind the outline and ends with an outline on the road.
        if (low*rise < outline*.8) return vec4(0.,0.,0.,1.);
        vec4 inner = paint(ground+vec2(0.,outline*2.),lod);
        return vec4((inner.a > .5 ? inner.rgb : color.rgb)*mix(.50,.66,low),1.);
    }
    return vec4(0.,0.,0.,paint(p-shadow,lod).a > .5 ? .35 : 0.);
}

void main() {
    vec2 dx = dFdx(spot), dy = dFdy(spot);
    vec2 texels = vec2(textureSize(_MainTex,0))*vec2(1.,1./slice.y);
    float lod = max(0.,log2(max(length(place(dx)*texels),length(place(dy)*texels)))-.5);
    vec4 sum = vec4(0.);
    for (int i = 0; i < 4; i++) {
        vec4 c = look(spot+(float(i&1)-.5)*.5*dx+(float(i>>1)-.5)*.5*dy,lod);
        sum += vec4(c.rgb*c.a,c.a);
    }
    if (sum.a < .16) discard;
    outColor = vec4(sum.rgb/sum.a,sum.a*.25);
}
