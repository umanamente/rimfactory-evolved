#version 450
#include "RFE_Shearing.glsl"
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(location=0) in vec4 paint;
layout(location=0) out vec4 outColor;

void main(){
    if(paint.w>.5){
        outColor=texture(_MainTex,paint.xy);
        outColor.a*=paint.z;
        return;
    }
    float edge=abs(paint.y);
    float light=paint.y*paint.z;
    float phase=paint.x+.12*edge*edge;
    float seam=abs(fract(phase+.5)-.5);
    float aa=clamp(fwidth(phase)*.55,.015,.27);
    float side=clamp(fwidth(edge)*.5,.025,.20);
    float wall=smoothstep(.092-aa,.092+aa,seam)*(1.-smoothstep(.82-side,.82+side,edge));
    vec3 steel=vec3(.52,.56,.57)*(.98+.34*light-.32*edge*edge);
    steel+=vec3(.24,.23,.19)*exp(-24.*pow(abs(light-.38),2.));
    steel+=vec3(.13)*(1.-smoothstep(.1,.22,seam));
    vec3 rim=vec3(.13,.12,.12);
    outColor=vec4(mix(rim,steel,wall),1.-smoothstep(1.-side,1.,edge));
}
