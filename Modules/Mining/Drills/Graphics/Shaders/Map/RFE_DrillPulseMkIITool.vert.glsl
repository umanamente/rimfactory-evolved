#version 450
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(std430, set=2, binding=2) readonly buffer _DrillData { vec4 data[]; };
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } uVertex;
layout(set=2,binding=0) uniform MaterialUniforms {
    float _GameTime;
} u;

layout(location=0) out vec4 uv;
layout(location=1) out vec4 shade;
const float stroke=.73;
const float accel=.12;
const float decel=.23;
#include "RFE_DrillSignal.glsl"
#include "RFE_DrillPulseMkII.glsl"

void main(){
    int idx=gl_InstanceIndex*3;
    readSignal(idx);
    vec4 base=data[idx];
    float feed=depthAt(0.);
    float offset=travel(base.w,feed);
    vec2 local=inPosition.xy*vec2(224.,512.);
    // Sprite rest origin (515,342). The aperture stays in housing coordinates.
    uv=vec4(local+vec2(0.,186.-offset),local+vec2(0.,640.))/vec4(224.,1152.,224.,1152.);
    vec2 p=vec2(515.,528.)+local;
    float rings=lampLevel(10)*(.56+.44*charge(base.w,0.));
    shade=vec4(p.x-627.,p.y,rings,wellPower(base.w));
    vec2 sheet=p/1254.;
    vec3 world=base.xyz+vec3((sheet.x-.5)*3.,.027,.080+(.5-sheet.y)*3.12);
    gl_Position=uVertex.ViewProj*vec4(world,1.);
}
