#version 450
#include "RFE_Shearing.glsl"
#include "RFE_Grip.glsl"
#include "RFE_Harvest.glsl"
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(location=3) in vec4 inUv0; // @vertex TexCoord0 required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location=0) out vec4 paint;

vec2 first, second, tip;
vec2 curve(float t){
    float v=1.-t;
    return 3.*t*v*mix(first,second,t)+t*t*t*tip;
}
mat2 turn(float a){
    return mat2(cos(a),sin(a),-sin(a),cos(a));
}
void main(){
    vec2 socket=vec2(0.);
    vec2 aim;
    float cut;
    if(arm._Head.w<0.){
        float size;
        gripAt(arm._Guide,arm._Head.x,socket,tip,size);
        tip-=socket;
        float bend=min(2.6,.45*length(tip));
        // Swing out over the socket, so a short hose does not cross the animal.
        float side=sign(socket.x);
        // The hose arches over the station and meets the wrist from above.
        first=vec2(.3*tip.x+side*bend*.52,.55*bend);
        second=tip+vec2(side*bend*.28,bend);
    }else if(!harvest(false,first,second,tip,aim,cut)){
        gl_Position=vec4(2.,2.,2.,1.);
        paint=vec4(0.);
        return;
    }
    float opening=smoothstep(0.,.32,length(tip));
    int part=int(inUv0.x+.5);
    vec2 corner=inPosition.xz;
    vec2 pos;
    if(part==0){
        float t=corner.x, v=1.-t;
        vec2 tangent=v*v*first+2.*v*t*(second-first)+t*t*(tip-second);
        vec2 normal=vec2(-tangent.y,tangent.x)/max(.00001,length(tangent));
        vec2 at=curve(t);
        pos=at+normal*(.096*corner.y*opening);
        // Measure the remaining arc so the rings feed from the socket.
        float run=0.;
        for(int i=1;i<=8;i++){
            vec2 next=curve(t+v*float(i)/8.);
            run+=length(next-at);
            at=next;
        }
        paint=vec4(run/.158,corner.y,dot(normal,vec2(-.6,.8)),0.);
    }else{
        vec2 tile;
        float alpha=1.;
        if(part<=4){
            mat2 basis=mat2(aim,vec2(aim.y,-aim.x));
            tile=vec2(0.);
            vec2 tool=corner;
            if(part==2 || part==3){
                tile.x=1.;
                float gap=.12+.35*smoothstep(-.19,0.,cut)*(1.-smoothstep(1.,1.19,cut))
                          *(.5+.5*cos(31.41593*cut));
                tool=turn(gap)*corner;
                if(part==3) tool.y=-tool.y;
            }else if(part==4)tile.y=1.;
            pos=tip+basis*tool*(.36*opening);
        }else{
            tile=vec2(1.);
            float k=float(part-5);
            float flight=clamp((cut-.074-floor(k/3.)*.2-mod(k,3.)*.014)*1.85,0.,1.);
            float seed=arm._Head.y+k*2.39996;
            vec2 dir=vec2(cos(seed),sin(seed));
            float lift=flight*(1.-flight);
            vec2 drift=dir*(.15+flight*(.7+.31*cos(3.*seed)))+vec2(0.,lift*1.36);
            float size=(.125+.045*sin(5.*seed))*(1.-.35*flight);
            pos=arm._Guide.xy+drift+turn(seed+flight*2.7)*corner*size;
            alpha=smoothstep(0.,.10,flight)*(1.-smoothstep(.47,1.,flight));
        }
        paint=vec4((tile+corner*.5+.5)*.5,alpha,1.);
    }
    pos+=socket;
    gl_Position=camera.ViewProj*push.modelMatrix*vec4(pos.x,0.,pos.y,1.);
}
