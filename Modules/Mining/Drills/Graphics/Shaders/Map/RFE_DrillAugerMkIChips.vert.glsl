#version 450
layout(location = 0) in vec3 inPosition; // @vertex Position required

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
layout(location = 0) out vec2 v;
layout(location = 1) out vec4 params;
layout(location = 2) out vec2 uv;
float rnd(float x){
 vec3 p=fract(vec3(x)*vec3(.1031,.11369,.13787));
 p+=dot(p,p.yzx+19.19);
 return fract((p.x+p.y)*p.z);
}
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
    int idx=(gl_InstanceIndex/44)*3;
    vec4 base=data[idx];
    readSignal(idx);
    float time=u._GameTime*(stepTime*60.);
 float index=float(gl_InstanceIndex%44);
 bool dust=index<8.;
 bool shadow=index>=8.&&index<26.;
 float key=(dust?index+25.:mod(index-8.,18.))+base.w*93.;
 float side=mod(index,2.)<.5?1.:-1.;
 float r=rnd(key+9.02),b=rnd(key+73.45);
 float cycle=time*1.25-r;

 float seed=key+mod(floor(cycle),4096.)*71.34;
 float a=rnd(seed+2.86),c=rnd(seed+22.80),d=rnd(seed+33.4);
 float dt=min(1.,fract(cycle)/(dust?.92:mix(.55,.735,a)));
 // A particle keeps the launch state from its own birth, even after a switch.
 float lag=fract(cycle)/1.25;
 bool emitting=dt<1. && epochAge>lag && level(edgeAge-lag);
 float depth=emitting?depthAt(lag):0.;
 float fade=smoothstep(.0,.08,dt)*(1.-smoothstep(.75,1.,dt))*smoothstep(.58,.88,depth);
 float h=4.*dt*(1.-dt)*(.081+.083*a);
 float dy=dt*(-.106+.094*(d-.5));
 fade*=smoothstep(.017,.075,h-dy);
 vec2 center=vec2(.50+side*(.033+dt*(.188+.196*c)),.938+dy);
 float radius=.012+.021*b;
 float theta=(d-.5)*17.*dt+6.28*r;
 v=inPosition.xy;
 if(dust){
   center=vec2(.5+side*(.041+dt*(.043+.121*a)),.906-dt*(.074+.083*d));
   uv=center+v*mix(.036,.098,dt);
   fade*=.29*(1.-dt);
 }else if(shadow){
   uv=center+v*radius*vec2(1.12,.50);
   fade*=(.57-h)*smoothstep(.28,.72,dt);
 }else{
   center.y-=h;
   mat2 spin=mat2(cos(theta),sin(theta),-sin(theta),cos(theta));
   uv=center+spin*(v*radius*vec2(1.07,.68+.4*r));
 }
 params=vec4(fade,dust?0.:shadow?1.:2.,theta,d);
 vec3 world=base.xyz+vec3((uv.x-.5)*2.,.047+.01*(1.-uv.y),(.5-uv.y)*2.);
 gl_Position=uVertex.ViewProj*vec4(world,1.);
 if(fade<.001)gl_Position=vec4(3.,3.,0.,1.);
}
