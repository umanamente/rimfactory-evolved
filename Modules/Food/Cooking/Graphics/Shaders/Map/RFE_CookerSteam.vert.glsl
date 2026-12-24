#version 450
#include "RFE_CookerSteamParameters.glsl"
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(location=3) in vec4 inUv0; // @vertex TexCoord0 required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location=0) out vec2 uv;
layout(location=1) out vec4 cloud;
float rand1(float a){
    vec3 k=fract(vec3(.1031,.1030,.0973)*a);
    k+=dot(k,k.yxz+19.19);
    return fract((k.x+k.y)*k.z);
}
void main(){
    float t=elapsed();
    float id=inUv0.x;
    float side=mod(id,2.);
    vec2 port=mix(fx._Ports.xy,fx._Ports.zw,side);
    // Reuse the same 24 quads for furnace smoke and six rising embers.
    bool smoke=fx._Smoke>.5;
    bool spark=smoke && mod(id,4.)==0.;
    float alive=spark ? .86 : fx._Flow.x;
    float phase=t/alive+inUv0.y;
    float age=fract(phase);
    float seed=id+fx._Flow.w+mod(floor(phase),1024.)*47.;
    float n1=rand1(seed),n2=rand1(seed+11.4),n3=rand1(seed+18.24),n4=rand1(seed+24.2);
    float birth=t-age*alive;
    // Emission is modulated at birth, not while the particle is in free flight.
    float cycle=fract((birth-fx._Flow.z)*fx._Flow.y-.09*side);
    float pulse=smoothstep(.01,.23,cycle)*(1.-smoothstep(.40,.83,cycle));
    float strength=(.28+.72*pulse)*smoothstep(.45,1.,birth)*(1.-smoothstep(fx._Duration-.44,fx._Duration,birth));
    float fade=smoothstep(0.,.12,age)*(1.-smoothstep(.22,1.,age));
    float alpha=fx._Plume.w*strength*fade*(.68+.47*n4);
    float r=fx._Plume.y*(.15+age*.99)*(.82+.31*n3);
    float angle=(n2-.5)*3.4*age+n1*6.283;
    vec2 offset=inPosition.xz;
    uv=offset;
    cloud=vec4(alpha,n1*6.283+age*2.7,n3,age);
    float drift=fx._Plume.z;
    float lift=fx._Plume.x*(age*.84+age*age*.16)*(.87+n3*.24);
    float wind=(side*2.-1.)*drift*(1.-exp(-2.7*age));
    if(smoke)
        wind=drift*age*(.5+age)+sin(age*4.+birth*1.25)*age*drift*.25;
    float curl=sin(6.*age+n1*4.+birth*1.3)*r*.43;
    vec2 center=port+vec2(wind+curl+(n2-.5)*r*.92, -lift);
    mat2 rotation=mat2(cos(angle),sin(angle),-sin(angle),cos(angle));
    vec2 pos=(center+rotation*(offset*vec2(r,r*1.09)))/1254.;
    if(spark){
        float scale=fx._Plume.y;
        vec2 origin=mix(fx._Ports.xy,fx._Ports.zw,n2);
        center=origin+vec2((n1-.5)*scale+wind*.6+curl*.45,-lift*.69);
        pos=(center+offset*scale*vec2(.073,.125))/1254.;
        cloud.x=fade*strength*1.8;
        cloud.z=-1.;
    }
    vec3 world=vec3(pos.x-.5,0.,.5-pos.y);
    gl_Position=camera.ViewProj*push.modelMatrix*vec4(world,1.);
    if(alpha<.002)gl_Position=vec4(3.,3.,0.,1.);
}
