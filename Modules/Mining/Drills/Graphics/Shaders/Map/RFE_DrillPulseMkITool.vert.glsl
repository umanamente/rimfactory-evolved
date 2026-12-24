#version 450
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(std430, set=2, binding=2) readonly buffer _DrillData { vec4 data[]; };
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } uVertex;
layout(set=2,binding=0) uniform MaterialUniforms {
    float _GameTime;
} u;

layout(location=0) out vec4 uv;
layout(location=1) out vec3 shade;
const float stroke=.73;
const float accel=.12;
const float decel=.23;
#include "RFE_DrillSignal.glsl"
#include "RFE_DrillPulseMkI.glsl"

void main(){
    int idx=gl_InstanceIndex*3;
    readSignal(idx);
    vec4 base=data[idx];
    float feed=depthAt(0.);
    float offset=travel(base.w,feed);
    float lit=smoothstep(.69,.96,feed)*lampLevel(14);
    // Only the first UV pair translates. The second stays fixed to the housing.
    vec2 local=inPosition.xy*vec2(128.,256.);
    uv=vec4(local+vec2(0.,150.-offset),local+vec2(0.,352.))/vec4(128.,608.,128.,608.);
    vec2 p=vec2(563.,808.)+local;
    shade=vec3(p.x-627.,p.y,lit*(.25+.75*exp(-8.3*hitAge(base.w))));
    vec2 sheet=p/1254.;
    vec3 world=base.xyz+vec3((sheet.x-.5)*2.196,.027,.069+(.5-sheet.y)*2.196);
    gl_Position=uVertex.ViewProj*vec4(world,1.);
}
