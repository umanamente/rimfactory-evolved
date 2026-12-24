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
const vec4 surfaceRects[6]=vec4[6](vec4(236.0,296.0,98.0,96.0),vec4(1018.0,296.0,98.0,96.0),vec4(91.0,613.0,41.0,104.0),vec4(1163.0,613.0,41.0,104.0),vec4(627.0,1151.0,85.0,97.0),vec4(627.0,995.0,254.0,196.0));
const vec2 surfaceCenters[6]=vec2[6](vec2(48.0,51.0),vec2(138.0,51.0),vec2(208.0,51.0),vec2(258.0,51.0),vec2(324.0,51.0),vec2(115.0,174.0));
const vec2 atlasSize=vec2(384.0,256.0);
const float texelScale=0.375;

const float stroke=.73;
const float accel=.12;
const float decel=.23;
#include "RFE_DrillSignal.glsl"
#include "RFE_DrillPulseMkII.glsl"

void main(){
    int idx=(gl_InstanceIndex/6)*3;
    vec4 base=data[idx];
    readSignal(idx);
    int surface=gl_InstanceIndex%6;
    intensity=surface==5?wellPower(base.w):bankPower(base.w,surface);
    v=inPosition.xy;
    vec4 rect=surfaceRects[surface];
    vec2 offset=v*rect.zw;
    vec2 uv=(rect.xy+offset)/1254.;
    atlasUV=(surfaceCenters[surface]+texelScale*offset)/atlasSize;
    // Waylith samples the image from the top row, matching the SVG canvas.
    // Reuse one debris triangle behind the metal and above the printed housing.
    vec3 position=base.xyz+vec3((uv.x-.5)*3.,.014,.080+(.5-uv.y)*3.12);
    gl_Position=intensity<=.001?vec4(3.,3.,0.,1.):uVertex.ViewProj*vec4(position,1.);
}
