#version 450
#include "RFE_Shearing.glsl"
#include "RFE_Harvest.glsl"
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(location=3) in vec4 inUv0; // @vertex TexCoord0 required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location=0) out vec4 paint;

layout(location=1) flat out float phase;
vec2 first, second, tip;

vec2 curve(float t){
    return 3.*t*(1.-t)*mix(first,second,t)+t*t*t*tip;
}
float arc(float t){
    vec2 at=curve(t);
    float distanceLeft=0.;
    for(int i=1;i<=8;i++){
        vec2 next=curve(t+(1.-t)*float(i)/8.);
        distanceLeft+=length(next-at);
        at=next;
    }
    return distanceLeft;
}

void main(){
    vec2 aim;
    if(!harvest(true,first,second,tip,aim,phase)){
        gl_Position=vec4(2.,2.,2.,1.);
        paint=vec4(0.);
        phase=-1.;
        return;
    }
    vec2 corner=inPosition.xz;
    float size=smoothstep(0.,.30,length(tip));
    vec2 p;
    if(inUv0.x<.5){
        float t=corner.x, v=1.-t;
        vec2 dir=v*v*first+2.*v*t*(second-first)+t*t*(tip-second);
        vec2 normal=vec2(-dir.y,dir.x)/max(.00001,length(dir));
        p=curve(t)+normal*(.111*size*corner.y);
        // Distance from the cup in cells and as a share of the full hose.
        float run=arc(t);
        paint=vec4(run,corner.y,run/max(.001,arc(0.)),0.);
    }else{
        float seal=smoothstep(-.06,0.,phase)*(1.-smoothstep(1.,1.06,phase));
        float beat=seal*pow(.5+.5*cos((phase-.08)*33.66),2.);
        mat2 basis=mat2(aim,vec2(aim.y,-aim.x));
        vec2 squeeze=vec2(1.-.06*beat,1.+.085*beat);
        p=tip+basis*(corner*squeeze+vec2(.05*beat,0.))*(.21*size);
        paint=vec4(corner*.5+.5,seal,1.);
    }
    gl_Position=camera.ViewProj*push.modelMatrix*vec4(p.x,0.,p.y,1.);
}
