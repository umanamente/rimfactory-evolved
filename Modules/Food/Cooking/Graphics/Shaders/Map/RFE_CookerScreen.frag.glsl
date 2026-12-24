#version 450
#include "RFE_CookerInputs.glsl"

const vec3 phosphor=vec3(0.04,0.62,1.0);
const vec3 blackPoint=vec3(0.012,0.042,0.090);
const float gridStrength=1.26;

// Sobel response in RGBA rather than luminance, so adjacent colors can match in value.
float trace(vec2 uv,float r)
{
    vec2 u=vec2(r,0), v=u.yx;
    vec4 tl=signalAt(uv-u-v), tr=signalAt(uv+u-v);
    vec4 bl=signalAt(uv-u+v), br=signalAt(uv+u+v);
    vec4 gx=tr+br-tl-bl+2.0*(signalAt(uv+u)-signalAt(uv-u));
    vec4 gy=bl+br-tl-tr+2.0*(signalAt(uv+v)-signalAt(uv-v));
    return 0.25*sqrt(peak(gx*gx+gy*gy));
}

#include "RFE_CookerReveal.glsl"
