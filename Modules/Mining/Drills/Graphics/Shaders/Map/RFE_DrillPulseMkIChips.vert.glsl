#version 450
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(std430, set=2, binding=2) readonly buffer _DrillData { vec4 data[]; };
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } uVertex;
layout(set=2,binding=0) uniform MaterialUniforms {
    float _GameTime;
} u;

layout(location=0) out vec2 v;
layout(location=1) out vec4 params;
layout(location=2) out vec2 uv;
const float stroke=.73;
const float accel=.12;
const float decel=.23;
#include "RFE_DrillSignal.glsl"
#include "RFE_DrillPulseMkI.glsl"

float rnd(float x){
 vec3 p=fract(vec3(x)*vec3(.1031,.11369,.13787));
 p+=dot(p,p.yzx+19.19);
 return fract((p.x+p.y)*p.z);
}
void main(){
    int idx=gl_InstanceIndex/26*3;
    readSignal(idx);
    vec4 base=data[idx];
    int piece=gl_InstanceIndex%26;
    bool dust=piece<6;
    bool shadow=piece>=6&&piece<16;
    int k=dust?piece:(piece-6)%10;
    float t=hitAge(base.w);
    float cycle=mod(floor((epochAge+.22*(base.w-.5))/period),4096.);
    float key=float(k)+(dust?25.:0.)+base.w*73.+cycle*37.123;
    float r=rnd(key+9.02),a=rnd(key+2.86),b=rnd(key+73.45),c=rnd(key+22.8);
    float dt=(t-.042*r)/(dust?.548:.32+.177*a);
    float force=dt<=.0||dt>=1.?0.:impact(t);
    float side=(k%2)==0?-1.:1.;
    dt=clamp(dt,0.,1.);
    float spread=side*(.035+.028*r+dt*(.078+.136*b));
    float h=4.*dt*(1.-dt)*(.068+.090*a);
    vec2 origin=vec2(.5+spread,.802+(.1*c-.073)*dt);
    float theta=r*6.28+dt*(c-.5)*17.;
    float size=.012+.020*(1.-b);
    float fade=force*smoothstep(0.,.08,dt)*(1.-smoothstep(.65,.99,dt));
    v=inPosition.xy;
    if(dust){
        uv=vec2(.50+side*(.024+dt*(.09+.059*c)),.799-(.047+.065*b)*dt)+v*mix(.022,.114,dt);
        fade*=.40*(1.-dt);
    }else if(shadow){
        uv=origin+v*vec2(size*1.3,size*.45);
        fade*=.39;
    }else{
        mat2 spin=mat2(cos(theta),sin(theta),-sin(theta),cos(theta));
        uv=origin+vec2(0.,-h)+spin*v*vec2(size,size*(.71+.35*a));
    }
    params=vec4(fade,dust?0.:shadow?1.:2.,theta,c);
    vec3 world=base.xyz+vec3((uv.x-.5)*2.196,.054+.006*(1.-uv.y),.069+(.5-uv.y)*2.196);
    gl_Position=fade<.001?vec4(3.,3.,0.,1.):uVertex.ViewProj*vec4(world,1.);
}
