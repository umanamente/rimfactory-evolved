#version 450
layout(location = 0) in vec3 inPosition; // @vertex Position required
layout(location = 2) in vec4 inColor; // @vertex Color required

layout(std430, set = 2, binding = 2) readonly buffer _DrillData
{
    vec4 data[];
};
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } uVertex;
layout(set = 2, binding = 0) uniform MaterialUniforms
{
    float _GameTime;
} u;
layout(location = 0) out vec2 uv;
layout(location = 1) out vec3 normalWorld;
layout(location = 2) out vec3 info;
layout(location = 3) out vec2 blade;
// Five words store the switch level for the 160 ticks before the last edge.
// At the slowest rate we need ceil((1.70 + .80) * 60 / .96) = 157 ticks
// for a particle and ceil((2 / 1.08 + .52) * 60 / .96) = 149 for the rotor.
const float stroke=1.70;
const float rpm60=1.08;
const float period=1./rpm60;
const float spinUp=.52;
const float accel=.17;
const float decel=.42;
#include "RFE_DrillSignal.glsl"
#include "RFE_DrillAugerMkI.glsl"
void main(){
    int idx=gl_InstanceIndex*3;
    vec4 base=data[idx];
    readSignal(idx);
    float feed=depthAt(0.);
    float turns=turnsNow();
    float theta=-6.283185307*(.45128+fract(turns)+base.w);
    mat2 spin=mat2(cos(theta),sin(theta),-sin(theta),cos(theta));
    float plunge=.188*feed-.005*feed*feed*sin(2.*theta);
    const float s=.405;
    float c=sqrt(1.-s*s);
    float id=floor(inColor.a*255.+.5);
    bool sleeve=id==9.;
    vec3 p=vec3(sleeve?inPosition.xy:spin*inPosition.xy,inPosition.z-plunge/c);
    vec3 n=inColor.rgb*2.-1.;
    normalWorld=sleeve?vec3(0.,0.,-c*inPosition.z):vec3(spin*n.xy,n.z);
    uv=vec2(.50+p.x,.526-s*p.y-c*p.z);
    info=vec3(id,feed,boreLevel(feed,base.w));
    blade=vec2(p.y,step(.004,dot(p.xy,p.xy)));
    float nearDepth=-c*p.y+s*p.z+(sleeve?.023:0.);
    vec3 world=base.xyz+vec3((uv.x-.5)*2.,.027+.037*nearDepth+.010*(1.-uv.y),(.5-uv.y)*2.);
    gl_Position=uVertex.ViewProj*vec4(world,1.);
}
