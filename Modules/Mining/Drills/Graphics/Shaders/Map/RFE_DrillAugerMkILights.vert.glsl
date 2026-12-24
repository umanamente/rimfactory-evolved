#version 450
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(std430, set=2, binding=2) readonly buffer _DrillData { vec4 data[]; };
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } uVertex;
layout(set=2,binding=0) uniform MaterialUniforms {
    float _GameTime;
} u;
layout(location=0) out vec2 v;
layout(location=1) out vec2 atlasUV;
layout(location=2) out float intensity;

// Coordinates from the active SVG overlay.
const vec4 surfaceRects[3]=vec4[3](vec4(159.0,438.5,85.0,88.0),vec4(1080.0,487.0,67.0,75.0),vec4(627.0,1094.0,255.0,194.0));
const vec2 surfaceCenters[3]=vec2[3](vec2(52.0,50.0),vec2(52.0,144.0),vec2(244.0,108.0));
const vec2 atlasSize=vec2(384.0,192.0);
const float texelScale=0.5;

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
    int idx=(gl_InstanceIndex/3)*3;
    vec4 base=data[idx];
    readSignal(idx);
    int surface=gl_InstanceIndex%3;
    intensity=surface==2?boreLevel(depthAt(0.),base.w):lampLevel(7);
    v=inPosition.xy;
    vec4 rect=surfaceRects[surface];
    vec2 offset=v*rect.zw;
    vec2 uv=(rect.xy+offset)/1254.;
    atlasUV=(surfaceCenters[surface]+texelScale*offset)/atlasSize;
    // Waylith samples the image from the top row, matching the SVG canvas.
    // Reuse one debris triangle behind the metal and above the printed housing.
    vec3 position=base.xyz+vec3((uv.x-.5)*2.,.009,(.5-uv.y)*2.);
    gl_Position=intensity<=.001?vec4(3.,3.,0.,1.):uVertex.ViewProj*vec4(position,1.);
}
