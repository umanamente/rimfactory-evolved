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
const vec4 surfaceRects[12]=vec4[12](vec4(342.0,748.0,114.0,178.0),vec4(691.0,748.0,114.0,178.0),vec4(526.0,625.0,108.0,64.0),vec4(614.0,212.0,128.0,81.0),vec4(865.0,182.0,110.0,50.0),vec4(347.0,232.0,60.0,43.0),vec4(130.0,596.0,52.0,88.0),vec4(164.0,862.0,31.0,68.0),vec4(622.0,1148.0,90.0,45.0),vec4(872.0,861.0,46.0,71.0),vec4(1065.0,370.0,90.0,42.0),vec4(704.0,466.0,77.0,41.0));
const vec2 surfaceCenters[12]=vec2[12](vec2(64.0,96.0),vec2(192.0,96.0),vec2(326.0,40.0),vec2(327.0,121.0),vec2(305.0,202.0),vec2(40.0,239.0),vec2(112.0,238.0),vec2(166.0,238.0),vec2(297.0,263.0),vec2(215.0,238.0),vec2(409.0,263.0),vec2(415.0,202.0));
const vec2 atlasSize=vec2(480.0,296.0);
const float texelScale=0.5;

const float stroke=.73;
const float accel=.12;
const float decel=.23;
#include "RFE_DrillSignal.glsl"
#include "RFE_DrillPlasma.glsl"

void main(){
    int idx=(gl_InstanceIndex/12)*3;
    vec4 base=data[idx];
    readSignal(idx);
    int surface=gl_InstanceIndex%12;
    intensity=luminanceAt(base.w,surface);
    v=inPosition.xy;
    vec4 rect=surfaceRects[surface];
    vec2 offset=v*rect.zw;
    vec2 uv=(rect.xy+offset)/1254.;
    atlasUV=(surfaceCenters[surface]+texelScale*offset)/atlasSize;
    // Waylith samples the image from the top row, matching the SVG canvas.
    // Reuse one debris triangle below the plasma and above the printed housing.
    vec3 position=base.xyz+vec3((uv.x-.5)*3.,.014,.080+(.5-uv.y)*3.12);
    gl_Position=intensity<=.001?vec4(3.,3.,0.,1.):uVertex.ViewProj*vec4(position,1.);
}
