#version 450
#include "RFE_CookerSteamParameters.glsl"
layout(location=0) in vec2 uv;
layout(location=1) in vec4 cloud;
layout(location=0) out vec4 outColor;
void main(){
    vec2 v=uv;
    float radial=dot(v,v);
    if(radial>=1. || elapsed()<0.) discard;
    if(cloud.z<0.){
        outColor=vec4(1.,.45+.49*exp(-radial*6.),.17,min(1.,cloud.x)*(1.-smoothstep(.025,.85,radial)));
        return;
    }
    float wave=cloud.y;
    vec2 fold=vec2(sin(v.y*5.2+wave)+sin(7.*v.x+wave*1.13),
                   sin(6.*v.x-wave)+sin(v.y*4.+1.26*wave));
    vec2 q=v+fold*.067;
    float d=dot(q,q);
    float body=1.-smoothstep(.05,.86,d);
    float edge=1.-smoothstep(.46,1.,radial);
    float density=body*edge*(.86+.14*cos(wave+q.x*7.+q.y*5.));
    float coverage=cloud.x*density;
    vec3 cool=vec3(.79,.865,.90);
    vec3 color=mix(cool,vec3(1.,1.,.995),clamp(.69-.27*q.y+.17*cloud.z-.12*cloud.w,0.,1.));
    if(fx._Smoke>.5)
        color=mix(vec3(.155,.139,.13),vec3(.60,.59,.57),clamp(.24+.56*cloud.w-.18*q.y+.2*cloud.z-density*.17,0.,1.));
    outColor=vec4(color,coverage);
}
