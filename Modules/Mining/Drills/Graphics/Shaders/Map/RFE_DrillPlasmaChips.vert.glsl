#version 450
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(std430, set=2, binding=2) readonly buffer _DrillData { vec4 data[]; };
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } uVertex;
layout(set=2,binding=0) uniform MaterialUniforms {
    float _GameTime;
} u;

layout(location=0) out vec2 v;
layout(location=1) out vec4 state;
const float stroke=.73;
const float accel=.12;
const float decel=.23;
#include "RFE_DrillSignal.glsl"
#include "RFE_DrillPlasma.glsl"

float rnd(float x){
    vec3 r=fract(vec3(x)*vec3(.1031,.11369,.13787));
    r+=dot(r,r.yzx+19.19);return fract((r.x+r.y)*r.z);
}
void main(){
    int idx=(gl_InstanceIndex/24)*3;
    readSignal(idx);
    vec4 base=data[idx];
    int k=gl_InstanceIndex%24;
    bool stone=k<8;
    float seed=float(k)*41.3+base.w*97.7;
    float interval=stone?.88+.36*rnd(seed+52.):.47+.17*rnd(seed+52.);
    float clock=phaseAt(base.w)+rnd(seed)*1.3;
    float age=mod(clock,interval);
    float key=seed+mod(floor(clock/interval),4096.)*93.27;
    float r=rnd(key+5.),s=rnd(key+73.),b=rnd(key+19.),c=rnd(key+9.);
    float dt=age/(stone?.36+.17*r:.16+.20*r);
    float side=(k%2)==0?-1.:1.;
    float amp=dt>=1.||!level(edgeAge-age)?0.:smoothstep(.45,.94,powerAt(age));
    float u=clamp(dt,0.,1.);
    float spread=side*(15.+20.*s+(stone?82.+107.*b:36.+119.*b)*u);
    float height=stone?60.+122.*r:65.+163.*r;
    float dy=stone?4.*u*(1.-u):u*(1.82-.82*u);
    vec2 center=vec2(526.+spread,966.-height*dy-u*29.*s);
    float a=stone?c*6.28+(b-.5)*u*17.:atan(-height*(1.82-1.64*u),side*(36.+119.*b));
    vec2 size=stone?vec2(8.+9.*s,6.+8.*r):vec2(12.+10.*c,2.5+1.5*b);
    float alpha=amp*smoothstep(0.,.085,u)*(1.-smoothstep(.55,1.,u));
    v=inPosition.xy;
    vec2 uv=(center+mat2(cos(a),sin(a),-sin(a),cos(a))*(v*size))/1254.;
    state=vec4(alpha,stone?1.:0.,u,c);
    vec3 position=base.xyz+vec3((uv.x-.5)*3.,.05,.08+(.5-uv.y)*3.12);
    gl_Position=alpha<.002?vec4(3.,3.,0.,1.):uVertex.ViewProj*vec4(position,1.);
}
