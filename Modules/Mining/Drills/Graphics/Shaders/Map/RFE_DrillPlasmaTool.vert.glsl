#version 450
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(std430, set=2, binding=2) readonly buffer _DrillData { vec4 data[]; };
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } uVertex;
layout(set=2,binding=0) uniform MaterialUniforms {
    float _GameTime;
} u;

layout(location=0) out vec2 p;
layout(location=1) out vec4 guide;
layout(location=2) out vec4 pulse;
const float stroke=.73;
const float accel=.12;
const float decel=.23;
#include "RFE_DrillSignal.glsl"
#include "RFE_DrillPlasma.glsl"

void main(){
    int idx=gl_InstanceIndex*3;
    readSignal(idx);
    vec4 base=data[idx];
    float t=phaseAt(base.w);
    float power=powerAt(0.);
    float pump=glowAt(t);
    p=mix(vec2(-222.,-47.),vec2(222.,269.),inPosition.xy);
    guide=vec4(power,pump,6.2831853*fract(.93*t),6.2831853*fract(1.73*t));
    pulse=vec4(4.*sin(t*10.5)+1.5*sin(t*31.),fract(t*1.95),fract(t*3.77),.5+.5*sin(t*17.17));
    vec2 uv=(vec2(526.,734.)+p)/1254.;
    vec3 position=base.xyz+vec3((uv.x-.5)*3.,.024,.080+(.5-uv.y)*3.12);
    gl_Position=power<=.001?vec4(3.,3.,0.,1.):uVertex.ViewProj*vec4(position,1.);
}
