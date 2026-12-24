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
const vec4 surfaceRects[3]=vec4[3](vec4(356.0,436.0,85.0,62.0),vec4(898.0,436.0,85.0,62.0),vec4(627.0,1015.0,225.0,158.0));
const vec2 surfaceCenters[3]=vec2[3](vec2(52.0,50.0),vec2(52.0,144.0),vec2(244.0,98.0));
const vec2 atlasSize=vec2(384.0,192.0);
const float texelScale=0.5;

const float stroke=.73;
const float accel=.12;
const float decel=.23;
#include "RFE_DrillSignal.glsl"
#include "RFE_DrillPulseMkI.glsl"

void main(){
    int idx=(gl_InstanceIndex/3)*3;
    vec4 base=data[idx];
    readSignal(idx);
    int surface=gl_InstanceIndex%3;
    intensity=surface==2?wellPower(base.w):bankPower(base.w);
    v=inPosition.xy;
    vec4 rect=surfaceRects[surface];
    vec2 offset=v*rect.zw;
    vec2 uv=(rect.xy+offset)/1254.;
    atlasUV=(surfaceCenters[surface]+texelScale*offset)/atlasSize;
    // Waylith samples the image from the top row, matching the SVG canvas.
    // Reuse one debris triangle behind the metal and above the printed housing.
    vec3 position=base.xyz+vec3((uv.x-.5)*2.196,.009,.069+(.5-uv.y)*2.196);
    gl_Position=intensity<=.001?vec4(3.,3.,0.,1.):uVertex.ViewProj*vec4(position,1.);
}
